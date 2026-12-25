using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>The list on a panel of its own, over a store of its own: no Chirp, and nothing another part of the project logs.</summary>
	public class LogListViewPlayTests
	{
		private const int c_Height = 200;

		private GameObject m_Object;
		private PanelSettings m_Settings;
		private VisualElement m_Host;
		private LogStore m_Store;
		private LogListView m_List;

		[TearDown]
		public void TearDown()
		{
			Object.Destroy(m_Object);
			Object.Destroy(m_Settings);
		}

		[UnityTest]
		public IEnumerator FollowingLinesAllocateNothing()
		{
			const int perFrame = 10;
			const int frames = 100;

			yield return Build(new LogStore(256, 1 << 16, 1024));
			m_Host.style.height = 400;
			yield return null;

			ushort[] channels = { ChannelTable.c_Default, m_Store.Channels.GetOrAdd(new Core.ChirpLogger("Hits")), m_Store.Channels.GetOrAdd(new Core.ChirpLogger("Pickups")) };
			string[] messages = Enumerable.Range(0, perFrame * frames).Select(i => $"<b>Sword</b> **landed** on Grunt ({i}) żółć" + new string('x', i % 60)).ToArray();
			long launch = DateTime.UtcNow.Ticks;

			using (var allocations = new FrameAllocations())
			{
				Action<int> append = frame =>
				{
					for (int i = 0; i < perFrame; i++)
					{
						int number = frame % frames * perFrame + i;
						LogFlags flags = number % 5 == 0 ? LogFlags.Markdown : LogFlags.None;
						m_Store.Append((LogLevel)(number % 7), channels[number % 3], launch + number, messages[number].AsSpan(), default, flags);
						// Every seventh line repeats.
						if (number % 7 == 0)
							m_Store.Append((LogLevel)(number % 7), channels[number % 3], launch + number, messages[number].AsSpan(), default, flags);
					}
				};

				allocations.OnFrame = append;
				int bindsBefore = m_List.BindCount;
				yield return allocations.MeasureUntilSettled(frames, 30);
				int withLines = allocations.Count;
				int binds = m_List.BindCount - bindsBefore;

				allocations.OnFrame = null;
				yield return allocations.Measure(frames);

				TestContext.WriteLine($"Allocations per {perFrame * frames} lines over {frames} frames: {allocations.Rounds}; {allocations.Count} with no lines.");
				Assert.IsTrue(m_List.Following);
				Assert.Greater(m_Store.Dropped, 0, "the store must be full");
				Assert.GreaterOrEqual(binds, perFrame * frames, "the lines must have reached the rows");
				Assert.AreEqual(0, withLines, allocations.Rounds);
			}
		}

		[UnityTest]
		public IEnumerator OneNewLineInAFullStoreBindsOneRow()
		{
			yield return Build(new LogStore(64, 4096, 256));
			Fill(200);
			yield return null;
			Assert.AreEqual(64, m_Store.Count);
			int before = m_List.BindCount;

			m_Store.Append(LogLevel.Log, 0, 0, "new", default);
			yield return null;

			Assert.AreEqual(before + 1, m_List.BindCount);
			Assert.AreEqual("new", Shown().Last());
		}

		[UnityTest]
		public IEnumerator ARepeatBindsOneRow()
		{
			yield return Build(new LogStore(64, 4096, 256));
			Fill(200);
			yield return null;
			int before = m_List.BindCount;

			m_Store.Append(LogLevel.Log, 0, 0, "line 199", default);
			yield return null;

			Assert.AreEqual(before + 1, m_List.BindCount);
			Assert.AreEqual("x2", VisibleRows().Last().CountText);
		}

		[UnityTest]
		public IEnumerator NothingNewBindsNothing()
		{
			yield return Build(new LogStore(64, 4096, 256));
			Fill(200);
			yield return null;
			int before = m_List.BindCount;

			yield return null;
			yield return null;

			Assert.AreEqual(before, m_List.BindCount);
		}

		[UnityTest]
		public IEnumerator ScrolledUpItStaysOnTheSameLinesUntilTheyAreGone()
		{
			yield return Build(new LogStore(1000, 1 << 16, 256));
			Fill(1000);
			yield return null;

			m_List.ScrollBy(-200 * LogListView.c_RowHeight);
			yield return null;
			Assert.IsFalse(m_List.Following);
			string[] lines = Shown();
			Assert.AreEqual(c_Height / LogListView.c_RowHeight + 1, lines.Length);

			// 500 lines dropped: the view was 200 lines from the end of 1,000, so its lines are still kept.
			Fill(500, 1000);
			yield return null;
			CollectionAssert.AreEqual(lines, Shown());

			Fill(1000, 1500);
			yield return null;
			Assert.AreEqual("line 1500", Shown().First(), "the oldest kept line");
			Assert.IsFalse(m_List.Following);
		}

		[UnityTest]
		public IEnumerator ScrollingBackToTheEndFollowsAgain()
		{
			yield return Build(new LogStore(1000, 1 << 16, 256));
			Fill(500);
			yield return null;
			m_List.ScrollBy(-320);
			yield return null;
			Assert.IsFalse(m_List.Following);

			m_List.ScrollBy(10000);
			yield return null;
			Assert.IsTrue(m_List.Following);

			m_Store.Append(LogLevel.Log, 0, 0, "new", default);
			yield return null;
			Assert.AreEqual("new", Shown().Last());
		}

		[UnityTest]
		public IEnumerator WheelKeysAndScrollerScroll()
		{
			yield return Build(new LogStore(1000, 1 << 16, 256));
			Fill(500);
			yield return null;
			m_List.Focus();

			Key(KeyCode.Home);
			yield return null;
			Assert.AreEqual("line 0", Shown().First());
			Key(KeyCode.DownArrow);
			yield return null;
			Assert.AreEqual("line 1", Shown().First());
			Key(KeyCode.PageDown);
			yield return null;
			Assert.AreEqual("line 12", Shown().First());
			Key(KeyCode.PageUp);
			yield return null;
			Assert.AreEqual("line 1", Shown().First());
			Key(KeyCode.UpArrow);
			yield return null;
			Assert.AreEqual("line 0", Shown().First());

			using (WheelEvent wheel = WheelEvent.GetPooled(new Event { type = EventType.ScrollWheel, delta = new Vector2(0, 3) }))
			{
				wheel.target = m_List;
				m_List.SendEvent(wheel);
			}
			yield return null;
			Assert.AreEqual("line 3", Shown().First());

			m_List.Q<Scroller>().value = 100 * LogListView.c_RowHeight;
			yield return null;
			Assert.AreEqual("line 100", Shown().First());

			Key(KeyCode.End);
			yield return null;
			Assert.AreEqual("line 499", Shown().Last());
			Assert.IsTrue(m_List.Following);
		}

		[UnityTest]
		public IEnumerator ResizingGivesTheRightRowsAndNoneIsEmpty()
		{
			yield return Build(new LogStore(1000, 1 << 16, 256));
			Fill(500);

			foreach (int height in new[] { 200, 333, 1, 48, 400, 160 })
			{
				m_Host.style.height = height;
				yield return null;
				yield return null;

				Assert.AreEqual(Mathf.CeilToInt(height / (float)LogListView.c_RowHeight) + 1, m_List.Rows.Length, $"rows at {height} px");
				Assert.AreEqual(Mathf.CeilToInt(height / (float)LogListView.c_RowHeight), VisibleRows().Count(row => Bottom(row) > 0), $"lines in view at {height} px");
				Assert.AreEqual("line 499", Shown().Last(), $"following at {height} px");
			}
		}

		[UnityTest]
		public IEnumerator FewLinesStartAtTheTopAndTheRestIsHidden()
		{
			yield return Build(new LogStore(1000, 1 << 16, 256));
			Fill(3);
			yield return null;

			CollectionAssert.AreEqual(new[] { "line 0", "line 1", "line 2" }, Shown());
			Assert.AreEqual(0, VisibleRows().First().resolvedStyle.translate.y);
		}

		[UnityTest]
		public IEnumerator ClearingEmptiesTheListAndTheSelection()
		{
			yield return Build(new LogStore(1000, 1 << 16, 256));
			Fill(500);
			yield return null;
			m_List.Select(490);
			m_List.ScrollBy(-1000);
			yield return null;

			m_Store.Clear();
			yield return null;

			Assert.IsEmpty(Shown());
			Assert.AreEqual(-1, m_List.Selected);
			Assert.IsTrue(m_List.Following);
		}

		[UnityTest]
		public IEnumerator ClickingARowSelectsItsLineAndOnlyThat()
		{
			yield return Build(new LogStore(1000, 1 << 16, 256));
			Fill(500);
			yield return null;
			long selected = -2;
			m_List.SelectionChanged += sequence => selected = sequence;

			LogRow row = VisibleRows().ElementAt(5);
			long expected = row.Sequence;
			Vector2 position = row.worldBound.center;
			using (
				PointerDownEvent down = PointerDownEvent.GetPooled(
					new Event
					{
						type = EventType.MouseDown,
						mousePosition = position,
						button = 0,
					}
				)
			)
				m_List.panel.visualTree.SendEvent(down);

			Assert.AreEqual(expected, selected);
			Assert.AreEqual(1, m_List.Rows.ToArray().Count(r => r.ClassListContains("chirp-log-row--selected")));
			Assert.IsTrue(row.ClassListContains("chirp-log-row--selected"));

			// The mark goes with the line, not with the row that is reused.
			Fill(100, 500);
			yield return null;
			Assert.AreEqual(0, m_List.Rows.ToArray().Count(r => r.ClassListContains("chirp-log-row--selected")));
		}

		[UnityTest]
		public IEnumerator TheTimeColumnFollowsItsMode()
		{
			yield return Build(new LogStore(1000, 1 << 16, 256));
			long ticks = new DateTime(2026, 12, 25, 12, 0, 1, 250, DateTimeKind.Utc).Ticks;
			m_Store.Append(LogLevel.Log, 0, ticks, "line", default);
			yield return null;
			Assert.AreEqual(new DateTime(ticks, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm:ss.fff"), VisibleRows().Single().TimeLabelText);

			m_List.TimeMode = LogTimeMode.SinceLaunch;
			yield return null;
			StringAssert.IsMatch(@"^[+-]\d+\.\d{3}$", VisibleRows().Single().TimeLabelText);

			m_List.TimeMode = LogTimeMode.Off;
			yield return null;
			Assert.AreEqual(DisplayStyle.None, VisibleRows().Single().Q<Label>(className: "chirp-log-row__time").resolvedStyle.display);
		}

		private IEnumerator Build(LogStore store)
		{
			m_Store = store;
			m_Settings = Object.Instantiate(Resources.Load<PanelSettings>("ChirpConsole/ChirpConsolePanel"));
			m_Object = new GameObject("LogListView");
			m_Object.SetActive(false);
			UIDocument document = m_Object.AddComponent<UIDocument>();
			document.panelSettings = m_Settings;
			m_Object.SetActive(true);

			m_Host = new VisualElement();
			m_Host.AddToClassList("chirp-console");
			m_Host.style.height = c_Height;
			m_Host.style.borderBottomWidth = 0;
			m_List = new LogListView(store);
			m_List.style.minHeight = 0;
			m_Host.Add(m_List);
			document.rootVisualElement.Add(m_Host);
			m_Object.AddComponent<Ticker>().Tick = m_List.Tick;
			yield return null;
			yield return null;
		}

		private void Fill(int count, int from = 0)
		{
			for (int i = from; i < from + count; i++)
				m_Store.Append(LogLevel.Log, 0, i, $"line {i}", default);
		}

		private IEnumerable<LogRow> VisibleRows() => m_List.Rows.ToArray().Where(row => row.Sequence >= 0).OrderBy(row => row.Sequence);

		private string[] Shown() => VisibleRows().Where(row => Bottom(row) > 0 && row.style.translate.value.y.value < m_List.resolvedStyle.height).Select(row => row.MessageText).ToArray();

		private static float Bottom(LogRow row) => row.style.translate.value.y.value + LogListView.c_RowHeight;

		private void Key(KeyCode key)
		{
			using (KeyDownEvent down = KeyDownEvent.GetPooled('\0', key, EventModifiers.None))
			{
				down.target = m_List;
				m_List.SendEvent(down);
			}
		}

		private sealed class Ticker : MonoBehaviour
		{
			public Action Tick;

			private void LateUpdate() => Tick();
		}
	}
}
