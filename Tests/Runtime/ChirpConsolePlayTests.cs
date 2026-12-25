using System;
using System.Collections;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using WhiteSparrow.Shared.Logging.Core;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// The console as a game uses it, through Chirp. Each test starts without one and leaves none behind, a console the project installed at startup
	/// included; that one is back with the next Play session.
	/// </summary>
	public class ChirpConsolePlayTests
	{
		private string m_Token;

		[SetUp]
		public void SetUp()
		{
			m_Token = Guid.NewGuid().ToString("N");
			ChirpConsole.Uninstall();
		}

		[TearDown]
		public void TearDown() => ChirpConsole.Uninstall();

		[Test]
		public void WithoutInstallNothingOpens()
		{
			ChirpConsole.Open();
			ChirpConsole.Toggle();

			Assert.IsFalse(ChirpConsole.IsInstalled);
			Assert.IsFalse(ChirpConsole.IsOpen);
		}

		[Test]
		public void InstallingTwiceKeepsOneOutput()
		{
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 100 });
			LogStore store = ChirpConsole.Store;
			ChirpConsole.Install();
			Chirp.Logger.Log(m_Token);

			Assert.AreSame(store, ChirpConsole.Store);
			Assert.AreEqual(100, store.EntryCapacity);
			Assert.AreEqual(1, Times(m_Token));
		}

		[Test]
		public void ASecondSessionStartsEmptyAndKeepsEachLineOnce()
		{
			ChirpConsole.Install();
			Chirp.Logger.Log(m_Token + " first");
			ChirpConsole.EndSession();
			Chirp.Logger.Log(m_Token + " between");
			ChirpConsole.BeginSession();
			ChirpConsole.Install();
			Assert.AreEqual(0, Times(m_Token));

			Chirp.Logger.Log(m_Token + " second");

			Assert.AreEqual(1, Times(m_Token));
		}

		[UnityTest]
		public IEnumerator OpeningClosingAndOpeningAgainKeepsTheWindow()
		{
			ChirpConsole.Install();
			string changes = "";
			ChirpConsole.OpenChanged += open => changes += open ? "+" : "-";

			ChirpConsole.Open();
			ChirpConsole.Open();
			Assert.IsTrue(ChirpConsole.IsOpen);
			ChirpConsole.Store.Add(m_Token);
			yield return null;
			yield return null;
			ConsoleWindow window = Window();
			Assert.IsNotNull(window.panel);
			CollectionAssert.Contains(Messages(window), m_Token);
			long line = window.Logs.List.Rows.ToArray().Max(row => row.Sequence);
			window.Logs.List.Select(line);

			ChirpConsole.Close();
			ChirpConsole.Close();
			Assert.IsFalse(ChirpConsole.IsOpen);
			Assert.IsNull(window.panel);
			ChirpConsole.Store.Add(m_Token + " while closed");
			yield return null;

			ChirpConsole.Toggle();
			yield return null;
			yield return null;
			yield return null;
			Assert.AreSame(window, Window());
			Assert.IsNotNull(window.panel);
			CollectionAssert.IsSubsetOf(new[] { m_Token, m_Token + " while closed" }, Messages(window));
			Assert.AreEqual(line, window.Logs.List.Selected);
			var focused = (VisualElement)window.panel.focusController.focusedElement;
			TextField command = window.Q<TextField>("chirp-console-command");
			Assert.IsTrue(command == focused || command.Contains(focused), $"the command line has the keys, not {focused}");
			Assert.AreEqual("+-+", changes);
		}

		[UnityTest]
		public IEnumerator EndingTheSessionClosesTheConsoleAndTellsItsListeners()
		{
			ChirpConsole.Install();
			int closed = 0;
			ChirpConsole.OpenChanged += open => closed += open ? 0 : 1;
			ChirpConsole.Open();
			yield return null;

			ChirpConsole.EndSession();
			yield return null;

			Assert.AreEqual(1, closed);
			Assert.IsFalse(ChirpConsole.IsOpen);
			Assert.IsEmpty(UnityEngine.Object.FindObjectsByType<ConsoleBehaviour>(FindObjectsInactive.Include));
			ChirpConsole.Open();
			Assert.IsFalse(ChirpConsole.IsOpen, "no console between two sessions");
		}

		[UnityTest]
		public IEnumerator ALineFromAWorkerThreadAppears()
		{
			ChirpConsole.Install();
			ChirpConsole.Open();
			yield return null;

			var channel = new ChirpLogger("Worker");
			var thread = new Thread(() => channel.Info(m_Token));
			thread.Start();
			thread.Join();
			yield return null;

			LogRow row = Window().Logs.List.Rows.ToArray().Single(r => r.Sequence >= 0 && r.MessageText == m_Token);
			Assert.AreEqual("Worker", row.ChannelText);
		}

		[UnityTest]
		public IEnumerator TheDetailShowsAllOfTheLine()
		{
			LogAssert.Expect(LogType.Error, new Regex(m_Token));
			ChirpConsole.Install();
			ChirpConsole.Open();
			new ChirpLogger("Detail").Error("<b>" + m_Token + "</b>\nsecond line");
			yield return null;
			LogsTab tab = Window().Logs;

			tab.List.Select(Find(m_Token));

			StringAssert.Contains("Error", tab.Detail.HeaderText);
			StringAssert.Contains("Detail", tab.Detail.HeaderText);
			Assert.AreEqual("<b>" + m_Token + "</b>\nsecond line", tab.Detail.MessageText);
			Assert.IsNotEmpty(tab.Detail.TraceText);
			Assert.AreEqual("", tab.Detail.NotesText);
			StringAssert.StartsWith(m_Token + "\nsecond line\n", tab.Detail.PlainText);
			StringAssert.EndsWith(tab.Detail.TraceText, tab.Detail.PlainText);
		}

		[UnityTest]
		public IEnumerator TheDetailOfAMarkdownLineAndWhatIsMissing()
		{
			ChirpConsole.Install();
			ChirpConsole.Open();
			ChirpConsole.Store.Add("**" + m_Token + "**", flags: LogFlags.Markdown);
			ChirpConsole.Store.Add(new string('ą', 20000));
			yield return null;
			LogDetail detail = Window().Logs.Detail;

			Window().Logs.List.Select(Find(m_Token));
			Assert.AreEqual("<b>" + m_Token + "</b>", detail.MessageText);
			Assert.AreEqual(m_Token, detail.PlainText);
			Assert.AreEqual(LogDetail.c_NoTrace, detail.NotesText);

			Window().Logs.List.Select(Find("ąą"));
			yield return null;
			StringAssert.StartsWith("Message cut at 16 KiB", detail.NotesText);
			Assert.AreEqual(8192, detail.PlainText.Length);
		}

		[UnityTest]
		public IEnumerator TheLongestLineCanBeShown()
		{
			ChirpConsole.Install();
			ChirpConsole.Open();
			string words = string.Concat(Enumerable.Repeat("0123456789abcde ", 1024));
			ChirpConsole.Store.Add(m_Token, words, LogLevel.Error);
			ChirpConsole.Store.Add(words, words, LogLevel.Error);
			yield return null;
			Window().Logs.List.Select(Find("0123"));
			yield return null;
			yield return null;

			// An error from the renderer would fail the test.
			Assert.AreEqual(words.Length, Window().Logs.Detail.MessageText.Length);
			Assert.AreEqual(words.Length, Window().Logs.Detail.TraceText.Length);
		}

		[UnityTest]
		public IEnumerator TheDetailCountsRepeatsAndOutlivesItsLine()
		{
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 4 });
			ChirpConsole.Open();
			ChirpConsole.Store.Add(m_Token);
			yield return null;
			LogDetail detail = Window().Logs.Detail;
			Window().Logs.List.Select(Find(m_Token));
			StringAssert.DoesNotContain("times", detail.HeaderText);

			ChirpConsole.Store.Add(m_Token);
			yield return null;
			StringAssert.Contains("2 times", detail.HeaderText);

			for (int i = 0; i < 10; i++)
				ChirpConsole.Store.Add("other " + i);
			yield return null;
			Assert.AreEqual(m_Token, detail.MessageText);
		}

		[TestCase(0, 1080, 1)]
		[TestCase(96, 1080, 1)]
		[TestCase(130, 1080, 1.25f)]
		[TestCase(220, 1440, 2.25f)]
		[TestCase(600, 2400, 3)]
		[TestCase(303, 478, 1.25f)]
		[TestCase(303, 200, 1)]
		public void TheScaleFollowsTheScreen(float dpi, int height, float expected) => Assert.AreEqual(expected, ConsoleBehaviour.ScaleFor(dpi, height));

		[Test]
		public void DarkChannelColoursAreLiftedAndOthersKept()
		{
			Assert.AreEqual(Color.yellow, LogRow.Readable(Color.yellow));
			Color blue = LogRow.Readable(new Color(0, 0, 0.7f));
			Assert.Greater(blue.g, 0.3f);
			Assert.Greater(blue.b, blue.g, "still blue");
		}

		private static ConsoleWindow Window() => UnityEngine.Object.FindAnyObjectByType<ConsoleBehaviour>(FindObjectsInactive.Include).Window;

		private static string[] Messages(ConsoleWindow window) => window.Logs.List.Rows.ToArray().Where(row => row.Sequence >= 0).Select(row => row.MessageText).ToArray();

		private static long Find(string text)
		{
			ChirpConsole.Store.GetRange(out long first, out int count);
			for (long sequence = first + count - 1; sequence >= first; sequence--)
			{
				if (ChirpConsole.Store.Message(sequence).Contains(text))
					return sequence;
			}

			Assert.Fail($"'{text}' is not stored");
			return -1;
		}

		private static int Times(string text)
		{
			ChirpConsole.Store.GetRange(out long first, out int count);
			int times = 0;
			for (long sequence = first; sequence < first + count; sequence++)
			{
				if (ChirpConsole.Store.Message(sequence).Contains(text))
					times += ChirpConsole.Store.Entry(sequence).RepeatCount;
			}

			return times;
		}
	}

	internal static class StoreReading
	{
		public static void Add(this LogStore store, string message, string trace = null, LogLevel level = LogLevel.Log, LogFlags flags = LogFlags.None) =>
			store.Append(level, ChannelTable.c_Default, DateTime.UtcNow.Ticks, message.AsSpan(), trace.AsSpan(), flags);

		public static LogEntry Entry(this LogStore store, long sequence)
		{
			Assert.IsTrue(store.TryGetEntry(sequence, out LogEntry entry), $"line {sequence} is gone");
			return entry;
		}

		public static string Message(this LogStore store, long sequence)
		{
			var buffer = new byte[store.Entry(sequence).MessageBytes];
			store.CopyMessage(sequence, buffer);
			return Encoding.UTF8.GetString(buffer);
		}
	}
}
