using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>The Options tab of the console's window.</summary>
	public class OptionsTabPlayTests
	{
		private const float c_HalfSecond = 0.5f;

		private readonly List<object> m_Registered = new List<object>();
		private ConsoleWindow m_Window;
		private OptionsTab m_Tab;
		private PanelTestOptions m_Options;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			ChirpConsole.Uninstall();
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 256, TextCapacity = 1 << 16 });
			ChirpConsole.ScaleOverride = 1;
			m_Options = Register(new PanelTestOptions());
			yield return Open();
			ChirpConsole.Store.Clear();
		}

		[TearDown]
		public void TearDown()
		{
			foreach (object options in m_Registered)
				ConsoleRegistry.Unregister(options);
			m_Registered.Clear();
			ChirpConsole.ScaleOverride = 0;
			ChirpConsole.Uninstall();
		}

		[UnityTest]
		public IEnumerator ThereIsARowForEachKindAndChangingItsControlChangesTheMember()
		{
			Control<Toggle>("draw").value = true;
			Control<SliderInt>("damage").value = 40;
			Assert.AreEqual(40, m_Options.Damage);
			Assert.AreEqual("40", Control<TextField>("damage").value);
			Control<TextField>("damage").value = "7";
			Control<Slider>("speed").value = 0.5f;
			Assert.AreEqual(0.5f, m_Options.Speed);
			Control<TextField>("speed").value = "1.5";
			Control<TextField>("free").value = "-12";
			Control<TextField>("title").value = "new title";
			Control<DropdownField>("mode").value = "Slow";
			yield return null;

			Assert.IsTrue(m_Options.Draw);
			Assert.AreEqual(7, m_Options.Damage);
			Assert.AreEqual(7, Control<SliderInt>("damage").value);
			Assert.AreEqual(1.5f, m_Options.Speed);
			Assert.AreEqual(-12, m_Options.Free);
			Assert.IsNull(Row("free").Q<Slider>(), "no range, no slider");
			Assert.IsNull(Row("free").Q<SliderInt>(), "no range, no slider");
			Assert.AreEqual("new title", m_Options.Title);
			Assert.AreEqual(PanelTestMode.Slow, m_Options.Mode);
			Assert.AreEqual("23", ((OptionRow)Row("alive")).ReadOut);
			Assert.IsNotNull(Row("press").Q<Button>(className: "chirp-option__run"));
			Assert.IsTrue(m_Tab.Q<Foldout>().Q<Toggle>().value, "a toggle's event does not fold its group");
			CollectionAssert.Contains(Lines(), "> /chirp-panel.draw true");
			CollectionAssert.Contains(Lines(), "  Draw = true");
			CollectionAssert.DoesNotContain(Lines(), "> /chirp-panel.damage 40", "a drag writes when it is let go");
		}

		[UnityTest]
		public IEnumerator TextThatIsNoValueOrOutOfTheRangeChangesNothingAndSaysWhy()
		{
			Control<TextField>("damage").value = "500";
			yield return null;

			Assert.AreEqual(5, m_Options.Damage);
			Assert.AreEqual("5", Control<TextField>("damage").value);
			StringAssert.Contains("damage", Row("damage").ResultText.ToLowerInvariant());

			yield return new WaitForSecondsRealtime(2.5f);
			Assert.IsNull(Row("damage").ResultText, "gone after two seconds");
		}

		[UnityTest]
		public IEnumerator AChangedMemberIsShownWithinHalfASecondButNotWhileTheFieldHasTheKeys()
		{
			m_Options.Damage = 61;
			m_Options.Draw = true;
			m_Options.Mode = PanelTestMode.Slow;
			yield return new WaitForSecondsRealtime(c_HalfSecond);

			Assert.AreEqual("61", Control<TextField>("damage").value);
			Assert.AreEqual(61, Control<SliderInt>("damage").value);
			Assert.IsTrue(Control<Toggle>("draw").value);
			Assert.AreEqual("Slow", Control<DropdownField>("mode").value);

			TextField field = Control<TextField>("title");
			field.Focus();
			yield return null;
			m_Options.Title = "from the game";
			yield return new WaitForSecondsRealtime(c_HalfSecond);
			Assert.AreEqual("start", field.value);

			m_Tab.Focus();
			yield return new WaitForSecondsRealtime(c_HalfSecond);
			Assert.AreEqual("from the game", field.value);
		}

		[UnityTest]
		public IEnumerator RegisteringAddsItsGroupAndUnregisteringRemovesItWithTheTabOpenAndClosed()
		{
			CollectionAssert.DoesNotContain(m_Tab.GroupNames.ToList(), "Chirp Keys");

			HotkeyTestOptions keys = Register(new HotkeyTestOptions());
			yield return null;
			CollectionAssert.Contains(m_Tab.GroupNames.ToList(), "Chirp Keys");
			AssertInOrder();
			ConsoleRegistry.Unregister(keys);
			yield return null;
			CollectionAssert.DoesNotContain(m_Tab.GroupNames.ToList(), "Chirp Keys");
			Assert.IsNull(m_Tab.Row("chirp-keys.fire"));

			ChirpConsole.Close();
			ConsoleRegistry.Register(keys);
			ConsoleRegistry.Unregister(m_Options);
			yield return Open();

			CollectionAssert.Contains(m_Tab.GroupNames.ToList(), "Chirp Keys");
			CollectionAssert.DoesNotContain(m_Tab.GroupNames.ToList(), "Chirp Panel");
			Assert.IsNull(m_Tab.Row("chirp-panel.draw"));
			AssertInOrder();
		}

		[UnityTest]
		public IEnumerator ARowThatStaysKeepsItsKeysWhenOthersComeAndGo()
		{
			TextField field = Control<TextField>("title");
			field.Focus();
			yield return null;

			Register(new HotkeyTestOptions());
			Register(new PanelTestOptions(), "Aaa First");
			yield return null;

			var focused = field.focusController.focusedElement as VisualElement;
			Assert.IsTrue(focused == field || field.Contains(focused), $"focus is on {focused}");
		}

		[UnityTest]
		public IEnumerator ACommandRunsWithTheValuesInItsFieldsWhichStay()
		{
			ConsoleTestTarget grunt = Target("Chirp Grunt");
			try
			{
				var row = (CommandRow)Row("heal");
				Assert.AreEqual(10, row.Fields[1].Value.AsInt, "filled with the default");
				row.Fields[0].Choose(grunt);
				row.Fields[1].Q<TextField>().value = "25";
				// The object's name made its button wider, which moves Run.
				yield return null;
				Click(row.Q<Button>(className: "chirp-option__run"));
				yield return null;

				Assert.AreSame(grunt, m_Options.HealedTarget);
				Assert.AreEqual(25, m_Options.Healed);
				CollectionAssert.Contains(Lines(), "> /chirp-panel.heal \"Chirp Grunt\" 25");

				m_Window.Show(m_Window.Logs);
				ChirpConsole.Close();
				yield return Open();
				row = (CommandRow)Row("heal");
				Assert.AreEqual("25", row.Fields[1].Q<TextField>().value);
				Assert.AreEqual("Chirp Grunt", row.Fields[0].Q<Button>().text);

				ConsoleTestTarget picked = (ConsoleTestTarget)row.Fields[0].Value.AsObject;
				row.Fields[0].Choose(null);
				row.Fields[1].Q<TextField>().value = "nope";
				row.Run();
				Assert.IsFalse(m_Window.Picker.IsOpen, "what is typed wrong is said before an object is asked for");
				row.Fields[0].Choose(picked);

				row.Fields[1].Q<TextField>().value = "51";
				row.Run();
				Assert.AreEqual(25, m_Options.Healed, "outside the range");
				StringAssert.Contains("amount", row.ResultText);

				row.Fields[1].Q<TextField>().value = "lots";
				row.Run();
				Assert.AreEqual(25, m_Options.Healed);
				StringAssert.Contains("'lots'", row.ResultText);
			}
			finally
			{
				Object.DestroyImmediate(grunt.gameObject);
			}
		}

		[UnityTest]
		public IEnumerator ACommandWithNoParametersIsAButton()
		{
			Click(Row("press").Q<Button>(className: "chirp-option__run"));
			yield return null;

			Assert.AreEqual(1, m_Options.Pressed);
			CollectionAssert.AreEqual(new[] { "> /chirp-panel.press" }, Lines());
		}

		[UnityTest]
		public IEnumerator AThrowingGetterMarksItsRowLogsOnceAndLeavesTheOthersWorking()
		{
			LogAssert.Expect(LogType.Exception, new Regex("the getter broke"));
			var broken = Register(new BrokenTestOptions());
			yield return new WaitForSecondsRealtime(1);

			EntryRow bad = m_Tab.Row("chirp-broken.bad");
			Assert.IsTrue(bad.ShowsError);
			StringAssert.Contains("the getter broke", bad.tooltip);
			Assert.AreEqual(1, broken.Gets, "not read four times a second");
			LogAssert.NoUnexpectedReceived();

			broken.Good = 8;
			m_Options.Damage = 9;
			yield return new WaitForSecondsRealtime(c_HalfSecond);
			Assert.AreEqual("8", m_Tab.Row("chirp-broken.good").Q<TextField>().value);
			Assert.AreEqual("9", Control<TextField>("damage").value);
			Assert.IsFalse(m_Tab.Row("chirp-broken.good").ShowsError);

			// Read again when the tab comes back, and not logged again.
			m_Window.Show(m_Window.Logs);
			m_Window.Show(m_Tab);
			yield return new WaitForSecondsRealtime(c_HalfSecond);
			Assert.AreEqual(2, broken.Gets);
			Assert.IsTrue(bad.ShowsError);
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator AThrowingSetterMarksItsRow()
		{
			LogAssert.Expect(LogType.Exception, new Regex("the getter broke"));
			Register(new BrokenTestOptions());
			yield return null;
			yield return null;

			LogAssert.Expect(LogType.Exception, new Regex("the setter broke"));
			EntryRow row = m_Tab.Row("chirp-broken.stubborn");
			row.Q<TextField>().value = "5";

			Assert.IsTrue(row.ShowsError);
			StringAssert.Contains("the setter broke", row.tooltip);
			Assert.AreEqual("1", row.Q<TextField>().value);
		}

		[UnityTest]
		public IEnumerator NoTextFieldHasTheKeysOnOpenAndCtrlFThenEscapeGoThroughTheSearchToTheClose()
		{
			Assert.AreSame(m_Tab, m_Tab.focusController.focusedElement);
			Assert.IsFalse(ChirpConsole.IsTyping);

			ChirpConsole.Close();
			yield return null;
			yield return Open();
			Assert.AreSame(m_Tab, m_Window.Current, "the open tab is kept");
			Assert.AreSame(m_Tab, m_Tab.focusController.focusedElement);

			Send(KeyDownEvent.GetPooled('\0', KeyCode.F, EventModifiers.Control));
			yield return null;
			Assert.IsTrue(ChirpConsole.IsTyping);
			var search = m_Tab.Q<TextField>("chirp-console-options-search");
			search.value = "dam";
			Assert.AreEqual(DisplayStyle.Flex, Row("damage").style.display.value);
			Assert.AreEqual(DisplayStyle.None, Row("draw").style.display.value);

			Send(KeyDownEvent.GetPooled('\0', KeyCode.Escape, EventModifiers.None));
			Assert.AreEqual("", search.value);
			Assert.AreEqual(DisplayStyle.Flex, Row("draw").style.display.value);
			Assert.IsTrue(ChirpConsole.IsOpen);
			yield return null;
			Send(KeyDownEvent.GetPooled('\0', KeyCode.Escape, EventModifiers.None));
			Assert.IsFalse(ChirpConsole.IsOpen);
		}

		[UnityTest]
		public IEnumerator AFoldedGroupStaysFoldedAndASearchOpensItForAsLongAsItLasts()
		{
			Foldout group = m_Tab.Query<Foldout>().ToList().First(found => found.text == "Chirp Panel");
			group.value = false;
			m_Options.Damage = 70;
			yield return new WaitForSecondsRealtime(c_HalfSecond);
			Assert.AreEqual("5", Control<TextField>("damage").value, "a folded group is not read");

			var search = m_Tab.Q<TextField>("chirp-console-options-search");
			search.value = "damage";
			Assert.IsTrue(group.value);
			search.value = "";
			Assert.IsFalse(group.value);

			Register(new HotkeyTestOptions());
			ChirpConsole.Close();
			yield return Open();
			Assert.IsFalse(group.value);
			group.value = true;
			yield return null;
			Assert.AreEqual("70", Control<TextField>("damage").value);
		}

		[UnityTest]
		public IEnumerator TheLogKeepsItsPlaceBehindTheTab()
		{
			for (int i = 0; i < 100; i++)
				ChirpConsole.Write(LogLevel.Log, "line " + i);
			m_Window.Show(m_Window.Logs);
			yield return null;
			yield return null;
			var list = m_Window.Logs.List;
			Assert.IsTrue(list.Following);

			m_Window.Show(m_Tab);
			yield return null;
			ChirpConsole.Write(LogLevel.Log, "while away");
			m_Window.Show(m_Window.Logs);
			yield return null;
			yield return null;
			Assert.IsTrue(list.Following);
			Assert.IsTrue(Shown(list).Contains("while away"), string.Join("|", Shown(list)));
			Assert.IsTrue(ChirpConsole.IsTyping, "the command line has the keys again");

			list.ScrollBy(-400);
			yield return null;
			string[] before = Shown(list).OrderBy(text => text).ToArray();
			m_Window.Show(m_Tab);
			yield return null;
			yield return null;
			m_Window.Show(m_Window.Logs);
			yield return null;
			yield return null;
			Assert.IsFalse(list.Following);
			CollectionAssert.AreEqual(before, Shown(list).OrderBy(text => text).ToArray());
		}

		[UnityTest]
		public IEnumerator NothingOfTheTabOutlivesThePlaySession()
		{
			ConsoleTestTarget grunt = Target("Chirp Grunt");
			((CommandRow)Row("heal")).Fields[0].Choose(grunt);
			((CommandRow)Row("heal")).Fields[1].Q<TextField>().value = "25";
			m_Tab.Query<Foldout>().First().value = false;
			Object.DestroyImmediate(grunt.gameObject);
			ConsoleWindow old = m_Window;

			ChirpConsole.EndSession();
			yield return null;
			ChirpConsole.BeginSession();
			ChirpConsole.Open();
			yield return null;
			yield return null;
			m_Window = Object.FindAnyObjectByType<ConsoleBehaviour>().Window;

			Assert.AreNotSame(old, m_Window);
			Assert.AreSame(m_Window.Logs, m_Window.Current);
			Assert.IsEmpty(m_Window.Options.Rows, "made when first shown");
			m_Window.Show(m_Window.Options);
			m_Tab = m_Window.Options;
			yield return null;
			Assert.AreEqual("10", ((CommandRow)Row("heal")).Fields[1].Q<TextField>().value);
			Assert.IsTrue(m_Tab.Query<Foldout>().First().value);
		}

		[UnityTest]
		public IEnumerator ReadingTwoHundredEntriesThatDoNotChangeAllocatesNothing()
		{
			RegisterMany();
			yield return null;
			foreach (Foldout group in m_Tab.Query<Foldout>().ToList())
				group.value = true;
			yield return null;
			Assert.GreaterOrEqual(m_Tab.Rows.Count, 200);

			using (var allocations = new FrameAllocations())
			{
				// A read in every frame, and not four a second.
				allocations.OnFrame = _ => m_Tab.ReadNow();
				int reads = m_Tab.Reads;
				yield return allocations.MeasureUntilSettled(100, 40, 3);

				TestContext.WriteLine($"Allocations per 100 reads of {m_Tab.Rows.Count} rows: {allocations.Rounds}");
				Assert.GreaterOrEqual(m_Tab.Reads - reads, 300);
				Assert.IsTrue(allocations.Settled, allocations.Rounds);
			}
		}

		[UnityTest]
		public IEnumerator TheTabWithTwoHundredEntriesMakesOnlyTheRowsThatFitAndAGroupsOnUnfoldingIt()
		{
			const int c_Limit = 50;
			m_Window.Show(m_Window.Logs);
			RegisterMany();
			// A window that has not listed anything yet.
			ChirpConsole.EndSession();
			yield return null;
			ChirpConsole.BeginSession();
			ChirpConsole.Open();
			yield return null;
			yield return null;
			m_Window = Object.FindAnyObjectByType<ConsoleBehaviour>().Window;
			m_Tab = m_Window.Options;

			var watch = Stopwatch.StartNew();
			m_Window.Show(m_Tab);
			double build = watch.Elapsed.TotalMilliseconds;
			// The styles and the layout of the new rows, as the panel does them in this frame.
			yield return null;
			double frame = watch.Elapsed.TotalMilliseconds;

			int made = m_Tab.Rows.Count;
			Assert.LessOrEqual(made, OptionsTab.c_RowsUnfoldedAtFirst);
			Assert.GreaterOrEqual(m_Tab.GroupNames.Count(), 10);
			Foldout many = m_Tab.Query<Foldout>().ToList().First(group => group.text == "Chirp Many 9");
			Assert.IsFalse(many.value);
			watch.Restart();
			many.value = true;
			yield return null;
			double unfold = watch.Elapsed.TotalMilliseconds;

			TestContext.WriteLine(
				$"Showing the tab: {build:F1} ms of building, {frame:F1} ms with its frame, {made} rows made. Unfolding 20 rows: {unfold:F1} ms with its frame."
			);
			Assert.AreEqual(made + 20, m_Tab.Rows.Count);
			Assert.Less(build, c_Limit);
		}

		private void RegisterMany()
		{
			for (int i = 0; i < 10; i++)
				Register(new ManyTestOptions(), "Chirp Many " + i);
		}

		private T Register<T>(T options, string group = null)
		{
			ConsoleRegistry.Register(options, group);
			m_Registered.Add(options);
			return options;
		}

		private IEnumerator Open()
		{
			ChirpConsole.Open();
			yield return null;
			m_Window = Object.FindAnyObjectByType<ConsoleBehaviour>().Window;
			m_Tab = m_Window.Options;
			if (m_Window.Current != m_Tab)
				m_Window.Show(m_Tab);
			yield return null;
			yield return null;
		}

		private static ConsoleTestTarget Target(string name) => new GameObject(name).AddComponent<ConsoleTestTarget>();

		private EntryRow Row(string label) => m_Tab.Row("chirp-panel." + label);

		private T Control<T>(string label)
			where T : VisualElement => Row(label).Q<T>();

		private void AssertInOrder()
		{
			string[] groups = m_Tab.GroupNames.ToArray();
			CollectionAssert.AreEqual(groups.OrderBy(name => name, System.StringComparer.OrdinalIgnoreCase).ToArray(), groups);
			foreach (Foldout group in m_Tab.Query<Foldout>().ToList())
			{
				string[] labels = group.Query<Label>(className: "chirp-option__label").ToList().Select(label => label.text).ToArray();
				CollectionAssert.AreEqual(labels.OrderBy(text => text, System.StringComparer.OrdinalIgnoreCase).ToArray(), labels, group.text);
			}
		}

		private static string[] Shown(LogListView list)
		{
			var shown = new List<string>();
			foreach (LogRow row in list.Rows)
			{
				if (row.Sequence >= 0)
					shown.Add(Message(row.Sequence));
			}

			return shown.ToArray();
		}

		private static string Message(long sequence)
		{
			var text = new byte[4096];
			return Encoding.UTF8.GetString(text, 0, System.Math.Max(0, ChirpConsole.Store.CopyMessage(sequence, text)));
		}

		private void Send(EventBase evt)
		{
			using (evt)
			{
				var target = (VisualElement)m_Window.panel.focusController.focusedElement;
				if (target is TextField field)
					target = field.Q<TextElement>();
				evt.target = target;
				target.SendEvent(evt);
			}
		}

		internal static void Click(VisualElement element)
		{
			var down = new Event
			{
				type = EventType.MouseDown,
				mousePosition = element.worldBound.center,
				clickCount = 1,
			};
			var up = new Event(down) { type = EventType.MouseUp };
			using (PointerDownEvent evt = PointerDownEvent.GetPooled(down))
				element.panel.visualTree.SendEvent(evt);
			using (PointerUpEvent evt = PointerUpEvent.GetPooled(up))
				element.panel.visualTree.SendEvent(evt);
		}

		internal static string[] Lines()
		{
			LogStore store = ChirpConsole.Store;
			store.GetRange(out long first, out int count);
			var lines = new List<string>();
			for (long sequence = first; sequence < first + count; sequence++)
			{
				if (store.TryGetEntry(sequence, out LogEntry entry) && store.Channels.GetName(entry.Channel) == "Console")
					lines.Add(Message(sequence));
			}

			return lines.ToArray();
		}
	}
}
