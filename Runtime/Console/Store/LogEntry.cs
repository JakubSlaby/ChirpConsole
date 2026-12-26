using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>What a stored line's <see cref="LogEntry.Flags"/> can say about it.</summary>
	[Flags]
	internal enum LogFlags : byte
	{
		None = 0,
		Markdown = 1,
		MessageCut = 2,
		TraceCut = 4,
	}

	/// <summary>
	/// The fixed-size record of one stored line. Its text is not here: it sits in the store's byte ring, the message first and the trace right after it.
	/// </summary>
	internal struct LogEntry
	{
		/// <summary>UTC ticks of the line, or of the first of its repeats.</summary>
		public long FirstTicks;

		/// <summary>UTC ticks of the last repeat; equal to <see cref="FirstTicks"/> for a line seen once.</summary>
		public long LastTicks;

		/// <summary>
		/// Where the text starts, counted in bytes written since the store was made. It only grows, so two positions compare as ages do; the
		/// place in the ring is this modulo the ring's size.
		/// </summary>
		public long TextPosition;

		public int MessageBytes;
		public int TraceBytes;

		/// <summary>How many times in a row the line arrived; 1 for a line seen once.</summary>
		public int RepeatCount;

		/// <summary>The line's number in the <see cref="ChannelTable"/>.</summary>
		public ushort Channel;

		/// <summary>The line's <see cref="LogLevel"/>.</summary>
		public byte Level;

		public LogFlags Flags;
	}
}
