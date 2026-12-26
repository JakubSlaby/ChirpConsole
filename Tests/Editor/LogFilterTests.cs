using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using WhiteSparrow.Shared.Logging.Core;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class LogFilterTests
	{
		private static readonly string[] s_Messages = { "Sword landed on Grunt", "cast **missed**", "żółć picked up", "", "<b>Coin</b> has no visual" };

		private LogStore m_Store;
		private LogFilter m_Filter;
		private ushort[] m_Channels;

		// What the filter is told, kept here to check it against.
		private int m_Levels;
		private string m_Search;
		private readonly HashSet<ushort> m_Hidden = new HashSet<ushort>();
		private int m_Added;

		[SetUp]
		public void SetUp()
		{
			Build(new LogStore(64, 2048, 256));
		}

		[TestCase(LogFilter.c_AllLevels, "", false)]
		[TestCase(1 << (int)LogLevel.Warning | 1 << (int)LogLevel.Error, "", false)]
		[TestCase(LogFilter.c_AllLevels, "", true)]
		[TestCase(LogFilter.c_AllLevels, "GRUNT", false)]
		[TestCase(LogFilter.c_AllLevels, "hit", false)]
		[TestCase(1 << (int)LogLevel.Debug | 1 << (int)LogLevel.Log | 1 << (int)LogLevel.Error, "i", true)]
		[TestCase(0, "", false)]
		public void MatchesAPlainCheckWhileTheStoreFillsAndDrops(int levels, string search, bool hideAChannel)
		{
			SetLevels(levels);
			SetSearch(search);
			if (hideAChannel)
				Hide(m_Channels[1]);

			// Rounds of less than the store holds, of more, and of long lines that empty it by their bytes.
			foreach (int count in new[] { 10, 50, 1, 200, 30, 0, 7 })
			{
				Add(count);
				Check();
				Add(3, new string('x', 200) + " Grunt");
				Check();
			}

			Assert.Greater(m_Store.Dropped, 64);
		}

		[Test]
		public void AChangeOfTheFilterStartsAgainFromTheOldestLine()
		{
			Add(100);
			SetSearch("grunt");
			Check();
			int revision = m_Filter.Revision;

			SetSearch("coin");
			Assert.Greater(m_Filter.Revision, revision);
			Check();
			SetLevels(1 << (int)LogLevel.Log);
			Check();
			Hide(m_Channels[2]);
			Add(20);
			Check();
			m_Filter.ShowAllChannels();
			m_Hidden.Clear();
			Check();
		}

		[Test]
		public void ClearingTheStoreEmptiesTheListAndNewLinesFollow()
		{
			SetSearch("grunt");
			Add(40);
			Check();

			m_Store.Clear();
			Check();
			Assert.AreEqual(0, m_Filter.Count);

			Add(40);
			Check();
			Assert.Greater(m_Filter.Count, 0);
		}

		[Test]
		public void NumbersGrowByOneAndALineKeepsItsOwn()
		{
			SetSearch("grunt");
			Add(30);
			m_Filter.Update();
			long sequence = m_Filter.SequenceAt(m_Filter.Count - 1);
			long number = m_Filter.NumberAt(m_Filter.Count - 1);

			Add(100);
			m_Filter.Update();
			Add(2, "Grunt");
			m_Filter.Update();

			int index = m_Filter.IndexAtOrAfter(sequence);
			if (index < m_Filter.Count && m_Filter.SequenceAt(index) == sequence)
				Assert.AreEqual(number, m_Filter.NumberAt(index));
			Assert.Greater(m_Filter.NumberAt(0), 0, "lines were forgotten");
			for (int i = 1; i < m_Filter.Count; i++)
				Assert.AreEqual(m_Filter.NumberAt(i - 1) + 1, m_Filter.NumberAt(i));
		}

		[Test]
		public void ResetLetsEveryLinePass()
		{
			SetSearch("grunt");
			SetLevels(1);
			Hide(m_Channels[1]);
			Assert.IsTrue(m_Filter.IsActive);

			m_Filter.Reset();

			Assert.IsFalse(m_Filter.IsActive);
			Assert.AreEqual("", m_Filter.Search);
			Assert.AreEqual(LogFilter.c_AllLevels, m_Filter.LevelMask);
			Assert.IsTrue(m_Filter.ShowsAllChannels);
		}

		[Test]
		public void HidingEveryChannelLeavesOneFirstSeenLaterOn()
		{
			Add(20);
			m_Filter.HideAllChannels();
			m_Filter.Update();
			Assert.AreEqual(0, m_Filter.Count);

			ushort late = m_Store.Channels.GetOrAdd(new ChirpLogger("Late"));
			m_Store.Append(LogLevel.Log, late, 0, "late", default);
			m_Filter.Update();

			Assert.AreEqual(1, m_Filter.Count);
		}

		[Test]
		public void TheChannelNameIsSearchedTooAlsoOneFirstSeenAfterTheSearchWasSet()
		{
			SetSearch("navig");
			Add(10);
			m_Filter.Update();
			Assert.AreEqual(0, m_Filter.Count);

			ushort navigation = m_Store.Channels.GetOrAdd(new ChirpLogger("Navigation"));
			m_Store.Append(LogLevel.Log, navigation, 0, "path rebuilt", default);
			m_Filter.Update();

			Assert.AreEqual(1, m_Filter.Count);
		}

		[Test]
		public void TheTraceIsNotSearched()
		{
			m_Store.Append(LogLevel.Error, 0, 0, "failed", "at Grunt.Update");
			SetSearch("grunt");
			m_Filter.Update();

			Assert.AreEqual(0, m_Filter.Count);
		}

		[Test]
		public void UpdateAfterOneNewLineTestsOneLine()
		{
			SetSearch("grunt");
			Add(100);
			m_Filter.Update();
			long tested = m_Filter.TestedCount;

			m_Store.Append(LogLevel.Log, 0, 0, "one more", default);
			m_Filter.Update();
			m_Filter.Update();

			Assert.AreEqual(tested + 1, m_Filter.TestedCount);
		}

		[Test]
		public void UpdateDoesNotAllocate()
		{
			Add(100);
			m_Filter.Search = "grunt";
			// Two messages in turn: the same one again would only be counted on its line, and there would be nothing new to test.
			string[] messages = { "Grunt one", "Grunt two" };
			int next = 0;
			Action step = () =>
			{
				m_Store.Append(LogLevel.Log, m_Channels[1], 1, messages[next++ % 2].AsSpan(), default);
				m_Filter.Update();
			};
			step();
			TestDelegate repeated = () =>
			{
				for (int i = 0; i < 200; i++)
					step();
			};

			long tested = m_Filter.TestedCount;
			Assert.That(repeated, Is.Not.AllocatingGCMemory());
			Assert.GreaterOrEqual(m_Filter.TestedCount - tested, 200, "every step must have tested a line");
		}

		[Test]
		public void AFullPassDoesNotAllocateAndItsTimeIsRecorded()
		{
			// The default store, full both of lines and of bytes: lines of 256 bytes, the whole of which a search without a match reads.
			Build(new LogStore());
			var builder = new StringBuilder("Sword landed on Grunt, cast 3 of 5, radius 0.4 ");
			while (builder.Length < 256)
				builder.Append("spread soft targets ");
			char[] line = builder.ToString(0, 256).ToCharArray();
			for (int i = 0; i < 5000; i++)
			{
				// No two the same, or they would be counted as one.
				i.TryFormat(line.AsSpan(250), out _);
				m_Store.Append(LogLevel.Log, m_Channels[i % 3], i, line, default);
			}

			// Each pass needs a change to the filter, so each search has two spellings that find the same, which is nothing. The first letter of one is
			// rare in the lines and of the other common, and a search costs more the more places look like its start. The strings are made here and
			// not while measuring.
			TimePasses("no such text", "NO SUCH TEXT");
			string[] searches = { "s spread q", "S SPREAD Q" };
			TimePasses(searches[0], searches[1]);

			int next = 0;
			Assert.That(
				() =>
				{
					m_Filter.Search = searches[next++ % 2];
					m_Filter.Update();
				},
				Is.Not.AllocatingGCMemory()
			);
		}

		private void TimePasses(string search, string otherSpelling)
		{
			string[] searches = { search, otherSpelling };
			foreach (string warmUp in searches)
			{
				m_Filter.Search = warmUp;
				m_Filter.Update();
			}

			long tested = m_Filter.TestedCount;
			var watch = new Stopwatch();
			double slowest = 0;
			double total = 0;
			const int c_Passes = 20;
			for (int i = 0; i < c_Passes; i++)
			{
				m_Filter.Search = searches[i % 2];
				watch.Restart();
				m_Filter.Update();
				watch.Stop();
				total += watch.Elapsed.TotalMilliseconds;
				slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds);
			}

			Assert.AreEqual(tested + (long)c_Passes * m_Store.Count, m_Filter.TestedCount, "every pass must be a full one");
			TestContext.WriteLine(
				$"Full pass over {m_Store.Count} lines, {m_Store.Count * 256} bytes of text, searching \"{search}\": {total / c_Passes:F2} ms on average, {slowest:F2} ms at most."
			);
		}

		private void Build(LogStore store)
		{
			m_Store = store;
			m_Filter = new LogFilter(store);
			m_Channels = new[] { ChannelTable.c_Default, store.Channels.GetOrAdd(new ChirpLogger("Hits")), store.Channels.GetOrAdd(new ChirpLogger("Pickups")) };
			m_Levels = LogFilter.c_AllLevels;
			m_Search = "";
			m_Hidden.Clear();
			m_Added = 0;
		}

		private void SetLevels(int levels) => m_Filter.LevelMask = m_Levels = levels;

		private void SetSearch(string search) => m_Filter.Search = m_Search = search;

		private void Hide(ushort channel)
		{
			m_Hidden.Add(channel);
			m_Filter.SetChannelShown(channel, false);
		}

		private void Add(int count, string message = null)
		{
			for (int i = 0; i < count; i++, m_Added++)
				m_Store.Add($"{message ?? s_Messages[m_Added % s_Messages.Length]} {m_Added}", level: (LogLevel)(m_Added % 7), channel: m_Channels[m_Added / 2 % 3]);
		}

		private void Check()
		{
			m_Filter.Update();

			var expected = new List<long>();
			m_Store.GetRange(out long first, out int count);
			for (long sequence = first; sequence < first + count; sequence++)
			{
				LogEntry entry = m_Store.Entry(sequence);
				if ((m_Levels & (1 << entry.Level)) == 0 || m_Hidden.Contains(entry.Channel))
					continue;

				string name = m_Store.Channels.GetName(entry.Channel) ?? "";
				if (m_Search.Length == 0 || Contains(m_Store.Message(sequence), m_Search) || Contains(name, m_Search))
					expected.Add(sequence);
			}

			var listed = new List<long>();
			for (int i = 0; i < m_Filter.Count; i++)
				listed.Add(m_Filter.SequenceAt(i));
			CollectionAssert.AreEqual(expected, listed);
		}

		// The search texts here are ASCII, so the culture-free comparison is the same rule.
		private static bool Contains(string text, string search) => text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
	}
}
