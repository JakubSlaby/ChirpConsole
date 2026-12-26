using System;
using System.Text;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>Reading a store back as strings, for the tests.</summary>
	internal static class StoreReading
	{
		public static void Add(this LogStore store, string message, string trace = null, LogLevel level = LogLevel.Log, ushort channel = 0, long ticks = 0, LogFlags flags = LogFlags.None) =>
			store.Append(level, channel, ticks, message.AsSpan(), trace.AsSpan(), flags);

		public static LogEntry Entry(this LogStore store, long sequence)
		{
			Assert.IsTrue(store.TryGetEntry(sequence, out LogEntry entry), $"line {sequence} is gone");
			return entry;
		}

		public static string Message(this LogStore store, long sequence)
		{
			var buffer = new byte[store.Entry(sequence).MessageBytes];
			Assert.AreEqual(buffer.Length, store.CopyMessage(sequence, buffer));
			return Encoding.UTF8.GetString(buffer);
		}

		public static string Trace(this LogStore store, long sequence)
		{
			var buffer = new byte[store.Entry(sequence).TraceBytes];
			Assert.AreEqual(buffer.Length, store.CopyTrace(sequence, buffer));
			return Encoding.UTF8.GetString(buffer);
		}

		public static string[] Messages(this LogStore store)
		{
			store.GetRange(out long first, out int count);
			var messages = new string[count];
			for (int i = 0; i < count; i++)
				messages[i] = store.Message(first + i);
			return messages;
		}
	}
}
