using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Unity.Collections.LowLevel.Unsafe;
using WhiteSparrow.Shared.Logging.Core;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class LogStoreTests
	{
		[Test]
		public void KeepsWhatGoesIn()
		{
			var store = new LogStore();

			store.Add("message ż", "trace €", LogLevel.Error, 7, 1234, LogFlags.Markdown);

			LogEntry entry = store.Entry(0);
			Assert.AreEqual("message ż", store.Message(0));
			Assert.AreEqual("trace €", store.Trace(0));
			Assert.AreEqual((byte)LogLevel.Error, entry.Level);
			Assert.AreEqual(7, entry.Channel);
			Assert.AreEqual(1234, entry.FirstTicks);
			Assert.AreEqual(1234, entry.LastTicks);
			Assert.AreEqual(1, entry.RepeatCount);
			Assert.AreEqual(LogFlags.Markdown, entry.Flags);
			Assert.AreEqual(1, store.Count);
			Assert.AreEqual(1, store.Version);
		}

		[Test]
		public void FullEntryRingDropsTheOldestAndSequenceNumbersKeepGrowing()
		{
			var store = new LogStore(4, 1024, 64);
			for (int i = 0; i < 10; i++)
				store.Add("line " + i);

			Assert.AreEqual(4, store.Count);
			Assert.AreEqual(6, store.FirstSequence);
			Assert.AreEqual(6, store.Dropped);
			CollectionAssert.AreEqual(new[] { "line 6", "line 7", "line 8", "line 9" }, store.Messages());
			Assert.IsFalse(store.TryGetEntry(5, out _));
			Assert.IsFalse(store.TryGetEntry(10, out _));
			Assert.AreEqual(-1, store.CopyMessage(5, new byte[16]));
			Assert.AreEqual(-1, store.CopyTrace(5, new byte[16]));
			Assert.AreEqual(0, store.CopyTrace(6, new byte[16]), "a line without a trace is not a line that is gone");
		}

		[Test]
		public void FullByteRingDropsTheOldest()
		{
			var store = new LogStore(16, 32, 16);
			store.Add("aaaaaaaaaaaaaaaa");
			store.Add("bbbbbbbbbbbbbbbb");
			store.Add("cccccccccccccccc");

			CollectionAssert.AreEqual(new[] { "bbbbbbbbbbbbbbbb", "cccccccccccccccc" }, store.Messages());
			Assert.AreEqual(1, store.FirstSequence);
		}

		[Test]
		public void APieceThatDoesNotFitBeforeTheEndStartsAgainAtZero()
		{
			var store = new LogStore(16, 32, 16);
			store.Add("aaaaaaaaaaaa");
			store.Add("bbbbbbbbbbbb");
			// 8 bytes are left at the end, so this one skips them and overwrites the first line only.
			store.Add("cccccc", "dddddd");

			CollectionAssert.AreEqual(new[] { "bbbbbbbbbbbb", "cccccc" }, store.Messages());
			Assert.AreEqual("dddddd", store.Trace(2));
		}

		[Test]
		public void ALineInTheSkippedGapGoesEvenThoughItIsNotOverwritten()
		{
			var store = new LogStore(16, 32, 16);
			foreach (string line in new[] { "aaaaaaaa", "bbbbbbbb", "cccccccc", "dddd", "eeeeeeee", "ffffffff", "gggggggg" })
				store.Add(line);
			CollectionAssert.AreEqual(new[] { "dddd", "eeeeeeee", "ffffffff", "gggggggg" }, store.Messages());

			// "dddd" sits at 24, which is where the next line would go. It does not fit there, skips to 0 and lands on "eeee" and "ffff".
			// "dddd" is not overwritten, but it is older than both, so it goes too.
			store.Add("hhhhhhhhhhhh");

			CollectionAssert.AreEqual(new[] { "gggggggg", "hhhhhhhhhhhh" }, store.Messages());
		}

		[Test]
		public void OneLargePieceDropsSeveralOldLines()
		{
			var store = new LogStore(16, 32, 16);
			for (int i = 0; i < 8; i++)
				store.Add("abc" + i);

			store.Add("0123456789abcdef");

			CollectionAssert.AreEqual(new[] { "abc4", "abc5", "abc6", "abc7", "0123456789abcdef" }, store.Messages());
		}

		[Test]
		public void ALineOverTheLimitIsCutAtACharacterAndFlagged()
		{
			var store = new LogStore(8, 64, 8);
			store.Add("1234567€", "abcdefghi");
			store.Add("short", "short", flags: LogFlags.MessageCut | LogFlags.TraceCut);

			Assert.AreEqual("1234567", store.Message(0));
			Assert.AreEqual("abcdefgh", store.Trace(0));
			Assert.AreEqual(LogFlags.MessageCut | LogFlags.TraceCut, store.Entry(0).Flags);
			Assert.AreEqual(LogFlags.None, store.Entry(1).Flags, "the cut flags are the store's to set");
		}

		[Test]
		public void ARepeatCountsOnTheNewestLine()
		{
			var store = new LogStore();
			store.Add("same", "trace", ticks: 10);
			int version = store.Version;
			store.Add("same", "trace", ticks: 20);
			store.Add("same", "trace", ticks: 30);

			Assert.AreEqual(1, store.Count);
			Assert.AreEqual(3, store.Entry(0).RepeatCount);
			Assert.AreEqual(10, store.Entry(0).FirstTicks);
			Assert.AreEqual(30, store.Entry(0).LastTicks);
			Assert.AreEqual(version + 2, store.Version);
			Assert.AreEqual(3, store.GetLevelCount(LogLevel.Log));
		}

		[Test]
		public void AnyDifferenceMakesANewLine()
		{
			var store = new LogStore();
			store.Add("same", "trace");
			store.Add("same", "other");
			store.Add("same", "other", LogLevel.Warning);
			store.Add("same", "other", LogLevel.Warning, 1);
			store.Add("same", "other", LogLevel.Warning, 1, flags: LogFlags.Markdown);
			store.Add("samf", "other", LogLevel.Warning, 1, flags: LogFlags.Markdown);
			// The same bytes, split differently between message and trace.
			store.Add("samfo", "ther", LogLevel.Warning, 1, flags: LogFlags.Markdown);

			Assert.AreEqual(7, store.Count);
		}

		[Test]
		public void AlternatingLinesStaySeparate()
		{
			var store = new LogStore();
			store.Add("A");
			store.Add("B");
			store.Add("A");
			store.Add("B");

			Assert.AreEqual(4, store.Count);
		}

		[Test]
		public void ARepeatInAFullEntryRingDropsNothing()
		{
			var store = new LogStore(2, 1024, 64);
			store.Add("A");
			store.Add("B");
			store.Add("B");

			CollectionAssert.AreEqual(new[] { "A", "B" }, store.Messages());
			Assert.AreEqual(0, store.Dropped);
		}

		[Test]
		public void CountsSurviveDroppingAndClearResetsThem()
		{
			var store = new LogStore(2, 1024, 64);
			for (int i = 0; i < 5; i++)
				store.Add("line " + i, level: LogLevel.Warning);

			Assert.AreEqual(5, store.GetLevelCount(LogLevel.Warning));
			Assert.AreEqual(3, store.Dropped);
			int version = store.Version;

			store.Clear();

			Assert.AreEqual(0, store.Count);
			Assert.AreEqual(0, store.Dropped);
			Assert.AreEqual(0, store.GetLevelCount(LogLevel.Warning));
			Assert.AreEqual(1, store.Generation);
			Assert.AreEqual(version + 1, store.Version);
			Assert.AreEqual(5, store.FirstSequence);
			Assert.IsFalse(store.TryGetEntry(4, out _));

			store.Add("line 4", level: LogLevel.Warning);
			Assert.AreEqual(1, store.Entry(5).RepeatCount, "a line before the clear is not repeated by one after it");
		}

		[Test]
		public void MemoryStaysWithinItsBudget()
		{
			var store = new LogStore();

			long bytes = (long)store.EntryCapacity * UnsafeUtility.SizeOf<LogEntry>() + store.TextCapacity;

			Assert.LessOrEqual(UnsafeUtility.SizeOf<LogEntry>(), 48);
			Assert.AreEqual(4096, store.EntryCapacity);
			Assert.AreEqual(1024 * 1024, store.TextCapacity);
			Assert.LessOrEqual(bytes, 1_300_000);
		}

		[Test]
		public void ATextRingTooSmallForOneLineIsRefused()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new LogStore(4, 31, 16));
		}

		private sealed class ModelLine
		{
			public LogLevel Level;
			public ushort Channel;
			public LogFlags Flags;
			public byte[] Message;
			public byte[] Trace;
			public long FirstTicks;
			public long LastTicks;
			public int RepeatCount;

			public bool Matches(ModelLine other) =>
				Level == other.Level && Channel == other.Channel && Flags == other.Flags && Message.AsSpan().SequenceEqual(other.Message) && Trace.AsSpan().SequenceEqual(other.Trace);
		}

		// The main case, then a ring so tight that the newest line often cannot be compared.
		[TestCase(190_000, 64, 4096, 200, 1)]
		[TestCase(10_000, 8, 128, 64, 2)]
		public void RandomAppendsMatchAListOfTheLastLines(int appends, int entryCapacity, int textCapacity, int maxTextBytes, int seed)
		{
			var random = new Random(seed);
			var store = new LogStore(entryCapacity, textCapacity, maxTextBytes);
			var lines = new List<ModelLine>();
			var buffer = new byte[maxTextBytes];
			var messages = new string[64];
			for (int i = 0; i < messages.Length; i++)
				messages[i] = RandomText(random, i < 8 ? 0 : random.Next(1, i < 56 ? maxTextBytes / 4 : maxTextBytes * 2));

			string message = "";
			string trace = "";
			LogLevel level = LogLevel.Log;
			ushort channel = 0;
			for (int append = 0; append < appends; append++)
			{
				if (append == 0 || random.Next(4) != 0)
				{
					message = messages[random.Next(messages.Length)];
					trace = random.Next(5) == 0 ? messages[random.Next(messages.Length)] : "";
					level = (LogLevel)random.Next(3);
					channel = (ushort)random.Next(2);
				}

				var line = new ModelLine
				{
					Level = level,
					Channel = channel,
					Message = CutUtf8(message, maxTextBytes, out bool messageCut),
					Trace = CutUtf8(trace, maxTextBytes, out bool traceCut),
					FirstTicks = append,
					LastTicks = append,
					RepeatCount = 1,
				};
				line.Flags = (messageCut ? LogFlags.MessageCut : 0) | (traceCut ? LogFlags.TraceCut : 0);

				store.Append(level, channel, append, message.AsSpan(), trace.AsSpan());

				store.GetRange(out long first, out int count);
				ModelLine last = lines.Count > 0 ? lines[lines.Count - 1] : null;
				bool merged = first + count == lines.Count;
				if (merged)
				{
					Assert.IsTrue(last.Matches(line), $"append {append} was counted on a different line");
					last.RepeatCount++;
					last.LastTicks = append;
				}
				else
				{
					// An equal line may stay apart only when the two cannot both be in the ring.
					int size = line.Message.Length + line.Trace.Length;
					if (last != null && last.Matches(line))
						Assert.Greater(3 * size, textCapacity, $"append {append} should have been a repeat");
					lines.Add(line);
				}

				Assert.AreEqual(lines.Count, first + count, $"append {append}");
				Assert.That(count, Is.InRange(1, entryCapacity));
				Assert.AreEqual(first, store.Dropped);
				Check(store, first, lines, buffer);
				Check(store, first + count - 1, lines, buffer);

				if (append % 17 != 0)
					continue;

				long keptBytes = 0;
				for (long sequence = first; sequence < first + count; sequence++)
				{
					Check(store, sequence, lines, buffer);
					keptBytes += lines[(int)sequence].Message.Length + lines[(int)sequence].Trace.Length;
				}

				// Nothing is thrown away early: with lines dropped, one of the two rings is close to full.
				if (textCapacity >= 8 * maxTextBytes && first > 0 && count < entryCapacity)
					Assert.GreaterOrEqual(keptBytes, textCapacity - 6 * maxTextBytes, $"append {append}");
			}
		}

		private static void Check(LogStore store, long sequence, List<ModelLine> lines, byte[] buffer)
		{
			ModelLine expected = lines[(int)sequence];
			LogEntry entry = store.Entry(sequence);
			if (
				entry.Level != (byte)expected.Level
				|| entry.Channel != expected.Channel
				|| entry.Flags != expected.Flags
				|| entry.RepeatCount != expected.RepeatCount
				|| entry.FirstTicks != expected.FirstTicks
				|| entry.LastTicks != expected.LastTicks
			)
				Assert.Fail($"record of line {sequence} differs");

			int messageBytes = store.CopyMessage(sequence, buffer);
			if (!buffer.AsSpan(0, messageBytes).SequenceEqual(expected.Message))
				Assert.Fail($"message of line {sequence} differs");

			int traceBytes = store.CopyTrace(sequence, buffer);
			if (!buffer.AsSpan(0, traceBytes).SequenceEqual(expected.Trace))
				Assert.Fail($"trace of line {sequence} differs");
		}

		private static string RandomText(Random random, int length)
		{
			string[] characters = { "a", "b", "c", " ", "ż", "€", "\uD83D\uDE00" };
			var text = new StringBuilder();
			for (int i = 0; i < length; i++)
				text.Append(characters[random.Next(random.Next(3) == 0 ? characters.Length : 4)]);
			return text.ToString();
		}

		private static byte[] CutUtf8(string text, int limit, out bool cut)
		{
			int length = 0;
			int bytes = 0;
			while (length < text.Length)
			{
				int step = char.IsSurrogatePair(text, length) ? 2 : 1;
				int size = Encoding.UTF8.GetByteCount(text.Substring(length, step));
				if (bytes + size > limit)
					break;

				bytes += size;
				length += step;
			}

			cut = length < text.Length;
			return Encoding.UTF8.GetBytes(text.Substring(0, length));
		}

		[Test]
		public void FourThreadsAppendWhileOneReads()
		{
			const int threadCount = 4;
			const int linesPerThread = 20_000;
			var store = new LogStore(256, 16 * 1024, 256);
			var threads = new Thread[threadCount];
			var failures = new Exception[threadCount];

			for (int t = 0; t < threadCount; t++)
			{
				int thread = t;
				threads[t] = new Thread(() =>
				{
					try
					{
						// Two names between four loggers.
						var logger = new ChirpLogger("Thread " + (thread % 2));
						for (int i = 0; i < linesPerThread; i++)
						{
							string line = ThreadLine(thread, i);
							store.Append(LogLevel.Log, store.Channels.GetOrAdd(logger), i, line.AsSpan(), line.AsSpan());
						}
					}
					catch (Exception e)
					{
						failures[thread] = e;
					}
				})
				{
					IsBackground = true,
				};
			}

			foreach (Thread thread in threads)
				thread.Start();

			var message = new byte[256];
			var trace = new byte[256];
			int linesRead = 0;
			var deadline = DateTime.UtcNow.AddSeconds(30);
			bool running = true;
			while (running && DateTime.UtcNow < deadline)
			{
				running = Array.Exists(threads, thread => thread.IsAlive);
				store.GetRange(out long first, out int count);
				for (long sequence = first; sequence < first + count; sequence += 7)
				{
					if (!store.TryGetEntry(sequence, out LogEntry entry))
						continue;

					int messageBytes = store.CopyMessage(sequence, message);
					int traceBytes = store.CopyTrace(sequence, trace);
					if (messageBytes < 0 || traceBytes < 0)
						continue;

					Assert.AreEqual(entry.MessageBytes, messageBytes);
					Assert.AreEqual(entry.TraceBytes, traceBytes);
					string text = Encoding.UTF8.GetString(message, 0, messageBytes);
					int owner = text[0] - '0';
					Assert.AreEqual(ThreadLine(owner, (int)entry.FirstTicks), text, "a torn line");
					Assert.AreEqual(text, Encoding.UTF8.GetString(trace, 0, traceBytes), "a torn trace");
					Assert.AreEqual("Thread " + (owner % 2), store.Channels.GetName(entry.Channel));
					linesRead++;
				}
			}

			foreach (Thread thread in threads)
				Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(5)), "a writer did not finish");
			CollectionAssert.AreEqual(new Exception[threadCount], failures);
			Assert.Greater(linesRead, 0);
			store.GetRange(out long firstKept, out int kept);
			Assert.AreEqual(threadCount * linesPerThread, firstKept + kept);
			Assert.AreEqual(threadCount * linesPerThread, store.GetLevelCount(LogLevel.Log));
			Assert.AreEqual(3, store.Channels.Count);
		}

		private static string ThreadLine(int thread, int index) => thread + ":" + index + ":" + new string((char)('a' + thread), index % 40);
	}
}
