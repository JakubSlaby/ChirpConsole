using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Every kept line, in memory that is allocated once: a ring of <see cref="LogEntry"/> records over a ring of UTF-8 text. When either is full
	/// the oldest lines go first. Any thread may append; one lock guards everything.
	/// </summary>
	/// <remarks>
	/// A line has a <b>sequence number</b> that only grows, across <see cref="Clear"/> too. Readers hold sequence numbers, never ring indices, and
	/// copy text out: no method hands out a span of the ring, which another thread may overwrite.
	/// </remarks>
	internal sealed class LogStore
	{
		public const int c_DefaultEntryCapacity = 4096;
		public const int c_DefaultTextCapacity = 1024 * 1024;
		public const int c_DefaultMaxTextBytes = 16 * 1024;

		private const int c_LevelCount = (int)LogLevel.Exception + 1;

		private readonly object m_Lock = new object();
		private readonly LogEntry[] m_Entries;
		private readonly byte[] m_Text;
		private readonly int m_MaxTextBytes;
		private readonly int[] m_LevelCounts = new int[c_LevelCount];

		private int m_Head;
		private int m_Count;
		private long m_FirstSequence;
		private long m_WritePosition;
		private long m_Dropped;
		private int m_Version;
		private int m_Generation;

		/// <param name="entryCapacity">The most lines kept.</param>
		/// <param name="textCapacity">The bytes of text kept. At least twice <paramref name="maxTextBytes"/>, so that any one line fits.</param>
		/// <param name="maxTextBytes">The most bytes one message, and one trace, may take.</param>
		public LogStore(int entryCapacity = c_DefaultEntryCapacity, int textCapacity = c_DefaultTextCapacity, int maxTextBytes = c_DefaultMaxTextBytes)
		{
			if (entryCapacity < 1)
				throw new ArgumentOutOfRangeException(nameof(entryCapacity));
			if (maxTextBytes < 0)
				throw new ArgumentOutOfRangeException(nameof(maxTextBytes));
			if (textCapacity < 1 || textCapacity < 2L * maxTextBytes)
				throw new ArgumentOutOfRangeException(nameof(textCapacity), "The text ring must hold one full message and one full trace.");

			m_Entries = new LogEntry[entryCapacity];
			m_Text = new byte[textCapacity];
			m_MaxTextBytes = maxTextBytes;
		}

		/// <summary>The channels of the lines in this store.</summary>
		public ChannelTable Channels { get; } = new ChannelTable();

		/// <summary>Called at the start of every append, before anything is touched. Tests use it to make an append throw.</summary>
		internal Action BeforeAppend { get; set; }

		public int EntryCapacity => m_Entries.Length;
		public int TextCapacity => m_Text.Length;
		public int MaxTextBytes => m_MaxTextBytes;

		/// <summary>The sequence number of the oldest kept line. Use <see cref="GetRange"/> to read it together with <see cref="Count"/>.</summary>
		public long FirstSequence
		{
			get
			{
				lock (m_Lock)
					return m_FirstSequence;
			}
		}

		/// <summary>The number of kept lines. A repeated line counts once.</summary>
		public int Count
		{
			get
			{
				lock (m_Lock)
					return m_Count;
			}
		}

		/// <summary>The bytes of the text ring that hold kept lines, the gap before its end that one skipped included.</summary>
		public int TextBytesInUse
		{
			get
			{
				lock (m_Lock)
					return m_Count == 0 ? 0 : (int)Math.Min(m_Text.Length, m_WritePosition - m_Entries[m_Head].TextPosition);
			}
		}

		/// <summary>Goes up with every change, a repeat included.</summary>
		public int Version
		{
			get
			{
				lock (m_Lock)
					return m_Version;
			}
		}

		/// <summary>Kept lines pushed out to make room since the last <see cref="Clear"/>.</summary>
		public long Dropped
		{
			get
			{
				lock (m_Lock)
					return m_Dropped;
			}
		}

		/// <summary>Goes up on <see cref="Clear"/>, so a view knows to start again.</summary>
		public int Generation
		{
			get
			{
				lock (m_Lock)
					return m_Generation;
			}
		}

		/// <summary>The oldest kept sequence number and the number of kept lines, read together.</summary>
		public void GetRange(out long firstSequence, out int count)
		{
			lock (m_Lock)
			{
				firstSequence = m_FirstSequence;
				count = m_Count;
			}
		}

		/// <summary>Lines added at this level since the last <see cref="Clear"/>, repeats and dropped lines included.</summary>
		public int GetLevelCount(LogLevel level)
		{
			lock (m_Lock)
				return m_LevelCounts[LevelIndex(level)];
		}

		/// <summary>
		/// Stores a line, or counts it on the newest one when the two are equal in level, channel, flags, message and trace. Text over the limit is
		/// cut and flagged; the cut flags are set here, whatever the caller passed. Allocates nothing.
		/// </summary>
		public void Append(LogLevel level, ushort channel, long ticks, ReadOnlySpan<char> message, ReadOnlySpan<char> trace, LogFlags flags = LogFlags.None)
		{
			BeforeAppend?.Invoke();

			// Measured first, because making room needs the size before the text is written.
			int messageBytes = Utf8Text.Measure(message, m_MaxTextBytes, out bool messageCut);
			int traceBytes = Utf8Text.Measure(trace, m_MaxTextBytes, out bool traceCut);
			flags &= LogFlags.Markdown;
			if (messageCut)
				flags |= LogFlags.MessageCut;
			if (traceCut)
				flags |= LogFlags.TraceCut;

			int levelIndex = LevelIndex(level);
			int size = messageBytes + traceBytes;

			lock (m_Lock)
			{
				// A line is written in one piece. One that does not fit before the end of the ring starts again at 0, and the gap is skipped.
				long start = m_WritePosition;
				int offset = (int)(start % m_Text.Length);
				if (size > m_Text.Length - offset)
				{
					start += m_Text.Length - offset;
					offset = 0;
				}

				// Anything that starts before this position would be overwritten, or sits in the skipped gap behind what would be.
				long oldestKept = start + size - m_Text.Length;
				bool compare = m_Count > 0 && m_Entries[Index(m_Count - 1)].TextPosition >= oldestKept;
				while (m_Count > 0 && m_Entries[m_Head].TextPosition < oldestKept)
					DropOldest();

				Span<byte> target = m_Text.AsSpan(offset, size);
				Utf8Text.Write(message, target.Slice(0, messageBytes), out _);
				Utf8Text.Write(trace, target.Slice(messageBytes, traceBytes), out _);

				m_LevelCounts[levelIndex]++;
				m_Version++;

				if (compare)
				{
					ref LogEntry newest = ref m_Entries[Index(m_Count - 1)];
					if (
						newest.Level == (byte)levelIndex
						&& newest.Channel == channel
						&& newest.Flags == flags
						&& newest.MessageBytes == messageBytes
						&& newest.TraceBytes == traceBytes
						&& m_Text.AsSpan(Offset(newest), size).SequenceEqual(target)
					)
					{
						// The bytes just written stay unclaimed: the write position does not move.
						newest.RepeatCount++;
						newest.LastTicks = ticks;
						return;
					}
				}

				if (m_Count == m_Entries.Length)
					DropOldest();

				m_Entries[Index(m_Count)] = new LogEntry
				{
					FirstTicks = ticks,
					LastTicks = ticks,
					TextPosition = start,
					MessageBytes = messageBytes,
					TraceBytes = traceBytes,
					RepeatCount = 1,
					Channel = channel,
					Level = (byte)levelIndex,
					Flags = flags,
				};
				m_Count++;
				m_WritePosition = start + size;
			}
		}

		/// <summary>The line's record. False when it has been dropped or cleared, or not written yet.</summary>
		public bool TryGetEntry(long sequence, out LogEntry entry)
		{
			lock (m_Lock)
			{
				if (!Contains(sequence))
				{
					entry = default;
					return false;
				}

				entry = m_Entries[Index((int)(sequence - m_FirstSequence))];
				return true;
			}
		}

		/// <summary>
		/// Copies the line's message as UTF-8 and returns the bytes copied, or -1 when the line is gone. A target smaller than the message gets its
		/// first bytes, which may end inside a character.
		/// </summary>
		public int CopyMessage(long sequence, Span<byte> target)
		{
			lock (m_Lock)
			{
				if (!Contains(sequence))
					return -1;

				ref LogEntry entry = ref m_Entries[Index((int)(sequence - m_FirstSequence))];
				return Copy(Offset(entry), entry.MessageBytes, target);
			}
		}

		/// <summary>As <see cref="CopyMessage"/>, for the stack trace. 0 for a line without one.</summary>
		public int CopyTrace(long sequence, Span<byte> target)
		{
			lock (m_Lock)
			{
				if (!Contains(sequence))
					return -1;

				ref LogEntry entry = ref m_Entries[Index((int)(sequence - m_FirstSequence))];
				return Copy(Offset(entry) + entry.MessageBytes, entry.TraceBytes, target);
			}
		}

		/// <summary>
		/// Whether the line passes a filter: its level's bit is set in <paramref name="levels"/>, its channel is not hidden, and the search text is
		/// empty, in the channel's name (<paramref name="nameMatches"/>) or in the message. Tested where the text lies, with no copy. False when the
		/// line is gone.
		/// </summary>
		public bool Matches(long sequence, int levels, bool[] hiddenChannels, ReadOnlySpan<byte> needle, bool[] nameMatches)
		{
			lock (m_Lock)
			{
				if (!Contains(sequence))
					return false;

				ref LogEntry entry = ref m_Entries[Index((int)(sequence - m_FirstSequence))];
				if ((levels & (1 << entry.Level)) == 0 || hiddenChannels[entry.Channel])
					return false;

				if (needle.IsEmpty || nameMatches[entry.Channel])
					return true;

				return Utf8Search.IndexOf(m_Text.AsSpan(Offset(entry), entry.MessageBytes), needle) >= 0;
			}
		}

		/// <summary>Forgets every line and resets the level counts and <see cref="Dropped"/>. Channels and sequence numbers carry on.</summary>
		public void Clear()
		{
			lock (m_Lock)
			{
				m_FirstSequence += m_Count;
				m_Head = 0;
				m_Count = 0;
				m_Dropped = 0;
				Array.Clear(m_LevelCounts, 0, m_LevelCounts.Length);
				m_Generation++;
				m_Version++;
			}
		}

		private static int LevelIndex(LogLevel level) => Math.Min(Math.Max((int)level, 0), c_LevelCount - 1);

		private bool Contains(long sequence) => sequence >= m_FirstSequence && sequence - m_FirstSequence < m_Count;

		private int Index(int fromOldest) => (m_Head + fromOldest) % m_Entries.Length;

		private int Offset(in LogEntry entry) => (int)(entry.TextPosition % m_Text.Length);

		private int Copy(int offset, int length, Span<byte> target)
		{
			int copied = Math.Min(length, target.Length);
			m_Text.AsSpan(offset, copied).CopyTo(target);
			return copied;
		}

		private void DropOldest()
		{
			m_Head = (m_Head + 1) % m_Entries.Length;
			m_Count--;
			m_FirstSequence++;
			m_Dropped++;
		}
	}
}
