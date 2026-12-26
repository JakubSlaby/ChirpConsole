using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Which lines of a <see cref="LogStore"/> pass a set of levels, a set of channels and a search text, as a list of their sequence numbers that
	/// is brought up to date by <see cref="Update"/>. Main thread only. Nothing here allocates after the constructor.
	/// </summary>
	/// <remarks>
	/// Besides its place in the list, a passing line has a <b>number</b> (<see cref="NumberAt"/>) that does not change while the filter stays as it
	/// is, and that goes up by one from each passing line to the next. A view places its rows by it.
	/// </remarks>
	internal sealed class LogFilter
	{
		/// <summary>The most characters of a search text that are used.</summary>
		public const int c_MaxSearchLength = 128;

		/// <summary>Every <see cref="LogLevel"/>, one bit each.</summary>
		public const int c_AllLevels = (1 << ((int)LogLevel.Exception + 1)) - 1;

		// A character takes at most 3 bytes of UTF-8 for each of its UTF-16 units.
		private const int c_MaxSearchBytes = 3 * c_MaxSearchLength;

		private readonly LogStore m_Store;

		// The passing lines, oldest first: number n is at n % length, and the numbers from m_Begin to m_End are kept.
		private readonly long[] m_Lines;
		private readonly byte[] m_Needle = new byte[c_MaxSearchBytes];
		private readonly byte[] m_Name = new byte[c_MaxSearchBytes * 2];
		private readonly bool[] m_Hidden = new bool[ChannelTable.c_MaxChannels + 1];
		private readonly bool[] m_NameMatches = new bool[ChannelTable.c_MaxChannels + 1];

		private long m_Begin;
		private long m_End;
		private long m_Next;
		private int m_Generation;
		private bool m_Restart = true;
		private int m_LevelMask = c_AllLevels;
		private string m_Search = "";
		private int m_NeedleLength;
		private int m_HiddenCount;
		private int m_NamedCount;
		private bool m_OtherNamed;

		public LogFilter(LogStore store)
		{
			m_Store = store;
			m_Lines = new long[store.EntryCapacity];
		}

		/// <summary>Goes up each time the filter is changed.</summary>
		public int Revision { get; private set; }

		/// <summary>Whether any line could be hidden. While it could not, there is no need to <see cref="Update"/>.</summary>
		public bool IsActive => m_LevelMask != c_AllLevels || m_HiddenCount > 0 || m_NeedleLength > 0;

		/// <summary>The levels that pass, one bit for each <see cref="LogLevel"/>.</summary>
		public int LevelMask
		{
			get => m_LevelMask;
			set
			{
				value &= c_AllLevels;
				if (value == m_LevelMask)
					return;

				m_LevelMask = value;
				Changed();
			}
		}

		/// <summary>The text a line's message or channel name has to contain; empty for no search.</summary>
		public string Search
		{
			get => m_Search;
			set
			{
				value ??= "";
				if (value == m_Search)
					return;

				m_Search = value;
				m_NeedleLength = Utf8Text.Write(value.AsSpan(0, Math.Min(value.Length, c_MaxSearchLength)), m_Needle, out _);
				Changed();
			}
		}

		/// <summary>Whether no channel is hidden.</summary>
		public bool ShowsAllChannels => m_HiddenCount == 0;

		public bool IsChannelShown(ushort channel) => !m_Hidden[channel];

		public void SetChannelShown(ushort channel, bool shown)
		{
			if (m_Hidden[channel] == !shown)
				return;

			m_Hidden[channel] = !shown;
			m_HiddenCount += shown ? -1 : 1;
			Changed();
		}

		public void ShowAllChannels()
		{
			if (m_HiddenCount == 0)
				return;

			Array.Clear(m_Hidden, 0, m_Hidden.Length);
			m_HiddenCount = 0;
			Changed();
		}

		/// <summary>Hides every channel seen so far. One that is first seen later is shown.</summary>
		public void HideAllChannels()
		{
			ChannelTable channels = m_Store.Channels;
			int count = channels.Count;
			for (int i = 0; i < count; i++)
				SetChannelShown((ushort)i, false);
			if (channels.HasOther)
				SetChannelShown(ChannelTable.c_Other, false);
		}

		/// <summary>Lets every line pass again.</summary>
		public void Reset()
		{
			LevelMask = c_AllLevels;
			Search = "";
			ShowAllChannels();
		}

		/// <summary>The passing lines as of the last <see cref="Update"/>.</summary>
		public int Count => (int)(m_End - m_Begin);

		/// <summary>The sequence number of a passing line, 0 being the oldest.</summary>
		public long SequenceAt(int index) => m_Lines[(int)((m_Begin + index) % m_Lines.Length)];

		/// <summary>The number of the line at <paramref name="index"/>. It may lie past the last line.</summary>
		public long NumberAt(int index) => m_Begin + index;

		/// <summary>The index of the first passing line at or after <paramref name="sequence"/>; <see cref="Count"/> when there is none.</summary>
		public int IndexAtOrAfter(long sequence)
		{
			int low = 0;
			int high = Count;
			while (low < high)
			{
				int middle = (low + high) / 2;
				if (SequenceAt(middle) < sequence)
					low = middle + 1;
				else
					high = middle;
			}

			return low;
		}

		/// <summary>How many lines have been tested, over the filter's life. For tests.</summary>
		internal long TestedCount { get; private set; }

		/// <summary>
		/// Tests the lines added since the last call and forgets those the store has dropped. After a change to the filter, or after the store was
		/// cleared, it starts again from the oldest line kept.
		/// </summary>
		public void Update()
		{
			int generation = m_Store.Generation;
			if (m_Restart || generation != m_Generation)
			{
				m_Restart = false;
				m_Generation = generation;
				m_Begin = m_End;
				m_Next = 0;
			}

			// Read before the channel names: a line's channel has its name before the line is added.
			m_Store.GetRange(out long first, out int count);
			MatchNames();

			while (m_Begin < m_End && SequenceAt(0) < first)
				m_Begin++;

			ReadOnlySpan<byte> needle = m_Needle.AsSpan(0, m_NeedleLength);
			long end = first + count;
			for (m_Next = Math.Max(m_Next, first); m_Next < end; m_Next++)
			{
				TestedCount++;
				if (m_Store.Matches(m_Next, m_LevelMask, m_Hidden, needle, m_NameMatches))
					m_Lines[(int)(m_End++ % m_Lines.Length)] = m_Next;
			}
		}

		private void Changed()
		{
			m_Restart = true;
			m_NamedCount = 0;
			m_OtherNamed = false;
			Array.Clear(m_NameMatches, 0, m_NameMatches.Length);
			Revision++;
		}

		// Which channel names hold the search text, worked out once for each channel.
		private void MatchNames()
		{
			if (m_NeedleLength == 0)
				return;

			ChannelTable channels = m_Store.Channels;
			int count = channels.Count;
			for (; m_NamedCount < count; m_NamedCount++)
				m_NameMatches[m_NamedCount] = NameMatches((ushort)m_NamedCount);

			if (!m_OtherNamed && channels.HasOther)
			{
				m_OtherNamed = true;
				m_NameMatches[ChannelTable.c_Other] = NameMatches(ChannelTable.c_Other);
			}
		}

		private bool NameMatches(ushort channel)
		{
			string name = m_Store.Channels.GetName(channel);
			if (name == null)
				return false;

			int length = Utf8Text.Write(name.AsSpan(), m_Name, out _);
			return Utf8Search.IndexOf(m_Name.AsSpan(0, length), m_Needle.AsSpan(0, m_NeedleLength)) >= 0;
		}
	}
}
