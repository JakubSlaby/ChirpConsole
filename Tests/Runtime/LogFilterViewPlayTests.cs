using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using WhiteSparrow.Shared.Logging.Core;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// The log tab with its toolbar, in the console's window. The lines go straight to the store, and every search text here starts with "~", which
	/// nothing else in the project logs.
	/// </summary>
	public class LogFilterViewPlayTests
	{
		private LogStore m_Store;
		private ConsoleWindow m_Window;
		private LogListView m_List;
		private ushort m_Hits;
		private ushort m_Pickups;
		private int m_Added;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			ChirpConsole.Uninstall();
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 256, TextCapacity = 1 << 16 });
			ChirpConsole.ScaleOverride = 1;
			ChirpConsole.Open();
			yield return null;
			yield return null;

			m_Store = ChirpConsole.Store;
			m_Store.Clear();
			m_Hits = m_Store.Channels.GetOrAdd(new ChirpLogger("Hits"));
			m_Pickups = m_Store.Channels.GetOrAdd(new ChirpLogger("Pickups"));
			m_Window = Object.FindAnyObjectByType<ConsoleBehaviour>().Window;
			m_List = m_Window.Logs.List;
			m_Added = 0;
		}

		[TearDown]
		public void TearDown()
		{
			ChirpConsole.ScaleOverride = 0;
			ChirpConsole.Uninstall();
		}

		[UnityTest]
		public IEnumerator FollowingStillWorksWithAFilterOn()
		{
			Fill(400);
			m_List.Filter.SetChannelShown(m_Pickups, false);
			m_List.Filter.Search = "~";
			yield return null;
			Assert.IsTrue(m_List.Following);
			Assert.IsTrue(Shown().All(line => line.Contains("Hits")));
			Assert.AreEqual($"~Hits {m_Added - 2}", Shown().Last());

			// A line that passes binds one row, one that does not binds none.
			int before = m_List.BindCount;
			Add(m_Hits);
			yield return null;
			Assert.AreEqual(before + 1, m_List.BindCount);
			Assert.AreEqual($"~Hits {m_Added - 1}", Shown().Last());

			Add(m_Pickups);
			yield return null;
			Assert.AreEqual(before + 1, m_List.BindCount);
			Assert.IsTrue(m_List.Following);
		}

		[UnityTest]
		public IEnumerator ScrolledUpItStaysOnTheSameFilteredLines()
		{
			Fill(200);
			m_List.Filter.SetChannelShown(m_Pickups, false);
			yield return null;
			m_List.ScrollBy(-20 * LogListView.c_RowHeight);
			yield return null;
			string[] lines = Shown();

			// Some of the old lines are dropped, but not these.
			Fill(150);
			yield return null;

			Assert.IsFalse(m_List.Following);
			CollectionAssert.AreEqual(lines, Shown());
		}

		[UnityTest]
		public IEnumerator TurningTheFilterOffKeepsTheSelectedLineSelectedAndInView()
		{
			Fill(200);
			m_List.Filter.SetChannelShown(m_Pickups, false);
			yield return null;
			m_List.ScrollBy(-30 * LogListView.c_RowHeight);
			yield return null;
			LogRow row = Visible().ElementAt(3);
			long selected = row.Sequence;
			float y = row.style.translate.value.y.value;
			m_List.Select(selected);
			yield return null;

			m_List.Filter.Reset();
			yield return null;

			Assert.AreEqual(selected, m_List.Selected);
			LogRow after = Visible().Single(r => r.Sequence == selected);
			Assert.AreEqual(y, after.style.translate.value.y.value, 0.5f);
			Assert.IsTrue(after.ClassListContains("chirp-log-row--selected"));
		}

		[UnityTest]
		public IEnumerator ASelectedLineAtTheEndStaysInViewWhenTheFilterIsTurnedOffWhileFollowing()
		{
			m_List.Filter.SetChannelShown(m_Pickups, false);
			Fill(100);
			// Many lines that are hidden come after the selected one.
			for (int i = 0; i < 60; i++)
				Add(m_Pickups);
			yield return null;
			long selected = Visible().Last().Sequence;
			m_List.Select(selected);
			yield return null;
			Assert.IsTrue(m_List.Following);

			m_List.Filter.Reset();
			yield return null;

			Assert.IsTrue(Visible().Any(row => row.Sequence == selected));
			Assert.IsFalse(m_List.Following);
		}

		[UnityTest]
		public IEnumerator ASelectedLineThatASearchHidComesBackIntoView()
		{
			Fill(200);
			yield return null;
			m_List.ScrollBy(-50 * LogListView.c_RowHeight);
			yield return null;
			long selected = Visible().ElementAt(3).Sequence;
			m_List.Select(selected);
			yield return null;

			m_List.Filter.Search = "~nothing";
			yield return null;
			Assert.IsEmpty(Shown());
			m_List.Filter.Search = "";
			yield return null;

			Assert.AreEqual(selected, m_List.Selected);
			Assert.IsTrue(Visible().Any(row => row.Sequence == selected));
		}

		[UnityTest]
		public IEnumerator WhenNothingPassesTheListSaysSoAndResets()
		{
			Fill(20);
			m_List.Filter.Search = "~nothing";
			yield return null;
			yield return null;
			Assert.IsTrue(m_List.ShowsNoMatch);
			Assert.IsEmpty(Shown());

			Click(m_Window.Q<Button>("chirp-console-reset-filters"));
			yield return null;
			yield return null;

			Assert.IsFalse(m_List.ShowsNoMatch);
			Assert.IsFalse(m_List.Filter.IsActive);
			Assert.AreEqual("", m_Window.Q<TextField>("chirp-console-search").value);
			Assert.IsNotEmpty(Shown());
		}

		[UnityTest]
		public IEnumerator ALevelButtonSwitchesItsLevelAndAltLeavesOnlyThatOne()
		{
			yield return null;
			Button warning = m_Window.Q<Button>("chirp-console-level-warning");
			int all = LogFilter.c_AllLevels;

			Click(warning);
			Assert.AreEqual(all & ~(1 << (int)LogLevel.Warning), m_List.Filter.LevelMask);
			Click(warning);
			Assert.AreEqual(all, m_List.Filter.LevelMask);

			Click(m_Window.Q<Button>("chirp-console-level-error"), EventModifiers.Alt);
			Assert.AreEqual(1 << (int)LogLevel.Assert | 1 << (int)LogLevel.Error | 1 << (int)LogLevel.Exception, m_List.Filter.LevelMask);
		}

		[UnityTest]
		public IEnumerator TheLevelButtonsShowTheStoresCounts()
		{
			foreach (LogLevel level in new[] { LogLevel.Warning, LogLevel.Assert, LogLevel.Error, LogLevel.Exception })
				m_Store.Append(level, 0, 0, "~counted", default);
			yield return null;
			yield return null;

			Assert.AreEqual(m_Store.GetLevelCount(LogLevel.Warning).ToString(), Count("chirp-console-level-warning"));
			int errors = m_Store.GetLevelCount(LogLevel.Assert) + m_Store.GetLevelCount(LogLevel.Error) + m_Store.GetLevelCount(LogLevel.Exception);
			Assert.AreEqual(errors.ToString(), Count("chirp-console-level-error"));
		}

		[UnityTest]
		public IEnumerator TheChannelMenuShowsAndHidesChannelsAndStaysOpen()
		{
			Fill(10);
			Click(m_Window.Q<Button>("chirp-console-channels"));
			yield return null;
			yield return null;
			Assert.IsTrue(m_Window.Logs.Channels.IsOpen);
			Button pickups = ChannelItem("Pickups");

			Click(pickups);
			yield return null;
			Assert.IsTrue(m_Window.Logs.Channels.IsOpen);
			Assert.IsFalse(m_List.Filter.IsChannelShown(m_Pickups));
			Assert.IsFalse(pickups.ClassListContains("chirp-channel-menu__item--on"));

			Click(m_Window.Q<Button>("chirp-console-channels-none"));
			Assert.IsFalse(m_List.Filter.IsChannelShown(m_Hits));
			Click(m_Window.Q<Button>("chirp-console-channels-all"));
			Assert.IsTrue(m_List.Filter.ShowsAllChannels);

			// A channel first seen while the menu is open is added to it.
			m_Store.Channels.GetOrAdd(new ChirpLogger("Arrived"));
			yield return null;
			Assert.IsNotNull(ChannelItem("Arrived"));

			Click(m_Window.Q<Button>("chirp-console-channels"));
			Assert.IsFalse(m_Window.Logs.Channels.IsOpen);
		}

		[UnityTest]
		public IEnumerator ControlAndFFocusTheSearchAndEscapeEmptiesItAndThenCloses()
		{
			Fill(10);
			yield return null;
			TextField search = m_Window.Q<TextField>("chirp-console-search");

			Press(KeyCode.F, EventModifiers.Control);
			yield return null;
			var focused = search.focusController.focusedElement as VisualElement;
			Assert.IsTrue(search == focused || search.Contains(focused), $"focus is on {focused}");

			search.value = "~hits";
			yield return null;
			Assert.AreEqual("~hits", m_List.Filter.Search);

			Press(KeyCode.Escape);
			yield return null;
			Assert.IsTrue(ChirpConsole.IsOpen);
			Assert.AreEqual("", search.value);
			Assert.AreEqual("", m_List.Filter.Search);

			Press(KeyCode.Escape);
			Assert.IsFalse(ChirpConsole.IsOpen);

			// The window is put on a new root each time, and the keys work there too.
			ChirpConsole.Open();
			yield return null;
			yield return null;
			Press(KeyCode.F, EventModifiers.Command);
			yield return null;
			focused = search.focusController.focusedElement as VisualElement;
			Assert.IsTrue(search == focused || search.Contains(focused), $"focus after reopening is on {focused}");
		}

		[UnityTest]
		public IEnumerator ClearForgetsTheLines()
		{
			Fill(10);
			yield return null;

			// A button's own click does not fire with Alt held, which is why the level buttons listen for the event.
			Click(m_Window.Q<Button>("chirp-console-clear"), EventModifiers.Alt);
			yield return null;
			Assert.AreEqual(10, m_Store.Count);

			Click(m_Window.Q<Button>("chirp-console-clear"));
			yield return null;

			Assert.AreEqual(0, m_Store.Count);
			Assert.IsEmpty(Shown());
		}

		private void Add(ushort channel)
		{
			m_Store.Append(LogLevel.Log, channel, 0, $"~{m_Store.Channels.GetName(channel)} {m_Added}".AsSpan(), default);
			m_Added++;
		}

		private void Fill(int count)
		{
			for (int i = 0; i < count; i++)
				Add(i % 2 == 0 ? m_Hits : m_Pickups);
		}

		private LogRow[] Visible()
		{
			float height = m_List.resolvedStyle.height;
			return m_List
				.Rows.ToArray()
				.Where(row => row.Sequence >= 0)
				.Where(row => row.style.translate.value.y.value > -LogListView.c_RowHeight && row.style.translate.value.y.value < height)
				.OrderBy(row => row.Sequence)
				.ToArray();
		}

		private string[] Shown() => Visible().Select(row => row.MessageText).ToArray();

		private string Count(string button) => m_Window.Q<Button>(button).Q<Label>(className: "chirp-log-toolbar__count").text;

		private Button ChannelItem(string channel) => m_Window.Logs.Channels.Query<Button>(className: "chirp-channel-menu__item").ToList().Single(item => item.Q<Label>().text == channel);

		private static void Click(VisualElement element, EventModifiers modifiers = EventModifiers.None)
		{
			Assert.IsNotNull(element);
			Vector2 position = element.worldBound.center;
			var down = new Event
			{
				type = EventType.MouseDown,
				mousePosition = position,
				modifiers = modifiers,
				clickCount = 1,
			};
			var up = new Event(down) { type = EventType.MouseUp };
			using (PointerDownEvent evt = PointerDownEvent.GetPooled(down))
				element.panel.visualTree.SendEvent(evt);
			using (PointerUpEvent evt = PointerUpEvent.GetPooled(up))
				element.panel.visualTree.SendEvent(evt);
		}

		private void Press(KeyCode key, EventModifiers modifiers = EventModifiers.None)
		{
			var target = (VisualElement)m_Window.panel.focusController.focusedElement ?? m_List;
			using (KeyDownEvent down = KeyDownEvent.GetPooled('\0', key, modifiers))
			{
				down.target = target;
				target.SendEvent(down);
			}
		}
	}
}
