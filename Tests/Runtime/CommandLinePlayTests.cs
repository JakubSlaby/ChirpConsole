using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// The command line in the console's window. Keys are sent to the element as a real press arrives: a key code, then a character, and for Tab, Enter
	/// and the arrows a navigation event.
	/// </summary>
	public class CommandLinePlayTests
	{
		private readonly List<GameObject> m_Objects = new List<GameObject>();
		private ConsoleWindow m_Window;
		private CommandLineField m_Line;
		private TextField m_Field;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			ChirpConsole.Uninstall();
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 256, TextCapacity = 1 << 16 });
			ChirpConsole.ScaleOverride = 1;
			ChirpConsole.Open();
			yield return null;
			yield return null;

			m_Window = Object.FindAnyObjectByType<ConsoleBehaviour>().Window;
			m_Line = m_Window.CommandLine;
			m_Field = m_Window.Q<TextField>("chirp-console-command");
			ChirpConsole.Store.Clear();
			ConsoleTargetCommands.PlayValue = 0;
		}

		[TearDown]
		public void TearDown()
		{
			ChirpConsole.ScaleOverride = 0;
			ChirpConsole.Uninstall();
			foreach (GameObject target in m_Objects)
				Object.DestroyImmediate(target);
			m_Objects.Clear();
		}

		[UnityTest]
		public IEnumerator TheFieldHasTheKeysWhenTheConsoleOpensAndAfterReopening()
		{
			AssertFocused(m_Field);

			ChirpConsole.Close();
			yield return null;
			ChirpConsole.Open();
			yield return null;
			yield return null;

			AssertFocused(m_Field);
		}

		[UnityTest]
		public IEnumerator ATypedLineAndItsResultAreInTheConsolesLogAndNotInUnitys()
		{
			var unity = new List<string>();
			Application.LogCallback collect = (message, _, __) => unity.Add(message);
			Application.logMessageReceived += collect;
			try
			{
				Run("/chirp-tests.play-value 41");
				yield return null;
			}
			finally
			{
				Application.logMessageReceived -= collect;
			}

			Assert.AreEqual(41, ConsoleTargetCommands.PlayValue);
			CollectionAssert.AreEqual(new[] { "> /chirp-tests.play-value 41", "  Play Value = 41" }, Lines());
			Assert.IsFalse(unity.Any(message => message.Contains("play-value") || message.Contains("Play Value")), string.Join("\n", unity));
			Assert.AreEqual("", m_Field.value);
		}

		[UnityTest]
		public IEnumerator OneEnterRunsOnceAndTheFieldKeepsTheKeys()
		{
			m_Field.value = "/chirp-tests.play-value 1";

			Press(KeyCode.Return);
			yield return null;

			AssertFocused(m_Field);
			Assert.AreEqual(2, Lines().Length, string.Join("\n", Lines()));
			Assert.AreEqual("", m_Field.value);
			Assert.IsTrue(ChirpConsole.IsOpen);
		}

		[UnityTest]
		public IEnumerator TheArrowsMarkAndTabTakesWithoutMovingTheFocus()
		{
			m_Field.value = "/chirp-tests.p";
			yield return null;
			CollectionAssert.AreEqual(new[] { "/chirp-tests.play-value", "/chirp-tests.poke" }, m_Line.ShownSuggestions.Take(2));

			Press(KeyCode.DownArrow);
			Assert.AreEqual(1, m_Line.Marked);
			Press(KeyCode.UpArrow);
			Press(KeyCode.UpArrow);
			Assert.AreEqual(0, m_Line.Marked);
			Press(KeyCode.DownArrow);
			Press(KeyCode.Tab);
			yield return null;

			AssertFocused(m_Field);
			Assert.AreEqual("/chirp-tests.poke ", m_Field.value);
			Assert.AreEqual("/chirp-tests.poke <target: ConsoleTestTarget>", m_Line.ShownHeader);
			Press(KeyCode.Tab);
			yield return null;
			AssertFocused(m_Field);
			Assert.IsEmpty(Lines(), "Tab runs nothing");
		}

		[UnityTest]
		public IEnumerator EnterTakesAMarkTheArrowsMovedAndOtherwiseRunsTheLine()
		{
			m_Field.value = "/chirp-tests.p";
			Press(KeyCode.Return);
			yield return null;
			StringAssert.Contains("There is no command 'chirp-tests.p'", Lines()[1]);

			m_Field.value = "/chirp-tests.p";
			Press(KeyCode.DownArrow);
			Press(KeyCode.Return);
			yield return null;
			Assert.AreEqual("/chirp-tests.poke ", m_Field.value);
			Assert.AreEqual(2, Lines().Length, "nothing more ran");
		}

		[UnityTest]
		public IEnumerator ALineSetByTheConsoleHasTheCaretAtItsEnd()
		{
			Run("/chirp-tests.play-value 12345");
			yield return null;

			Press(KeyCode.UpArrow);
			AssertCaretAtEnd();
			m_Line.Text = "";
			m_Line.Text = "/chirp-tests.p";
			AssertCaretAtEnd();
			Press(KeyCode.Tab);
			yield return null;
			AssertCaretAtEnd();
		}

		[UnityTest]
		public IEnumerator APlaceholderIsDimmerThanTypedText()
		{
			VisualElement input = m_Field.Q(className: "unity-base-text-field__input");
			float placeholder = input.resolvedStyle.color.grayscale;

			m_Field.value = "typed";
			yield return null;

			Assert.Less(placeholder, input.resolvedStyle.color.grayscale - 0.2f);
		}

		[UnityTest]
		public IEnumerator TheCaretShowsOnTheDarkField()
		{
			yield return null;
#pragma warning disable CS0618 // Only the style sheet sets it, and there is no other way to read what it got.
			Assert.Greater(m_Field.textSelection.cursorColor.grayscale, 0.5f);
#pragma warning restore CS0618
		}

		[UnityTest]
		public IEnumerator UpAndDownGoThroughWhatWasTyped()
		{
			Run("/chirp-tests.play-value 1");
			Run("/chirp-tests.play-value 2");
			Run("/chirp-tests.play-value 2");
			yield return null;

			m_Field.value = "unfinished";
			Press(KeyCode.UpArrow);
			Assert.AreEqual("/chirp-tests.play-value 2", m_Field.value);
			Assert.IsFalse(m_Line.ShowsSuggestions, "or the arrows would stay in them");
			Press(KeyCode.UpArrow);
			Assert.AreEqual("/chirp-tests.play-value 1", m_Field.value, "the same line twice in a row is kept once");
			Press(KeyCode.UpArrow);
			Assert.AreEqual("/chirp-tests.play-value 1", m_Field.value);
			Press(KeyCode.DownArrow);
			Press(KeyCode.DownArrow);
			Assert.AreEqual("unfinished", m_Field.value);

			// The history lasts as long as the Play session, past closing the console.
			ChirpConsole.Close();
			ChirpConsole.Open();
			yield return null;
			yield return null;
			m_Field.value = "";
			Press(KeyCode.UpArrow);
			Assert.AreEqual("/chirp-tests.play-value 2", m_Field.value);
		}

		[UnityTest]
		public IEnumerator TheHistoryKeeps32Lines()
		{
			for (int i = 0; i < CommandLineField.c_HistoryLength + 5; i++)
				Run("line" + i);
			yield return null;

			for (int i = 0; i < CommandLineField.c_HistoryLength + 5; i++)
				Press(KeyCode.UpArrow);

			Assert.AreEqual("line5", m_Field.value);
		}

		[UnityTest]
		public IEnumerator EscapeClosesTheSuggestionsThenTheMenuThenTheSearchThenTheConsole()
		{
			m_Window.Q<TextField>("chirp-console-search").value = "~";
			m_Field.value = "/chirp-tests.p";
			m_Window.Logs.Channels.Toggle(m_Window.Logs.Toolbar.ChannelsButton);
			yield return null;
			Assert.IsTrue(m_Line.ShowsSuggestions);

			Press(KeyCode.Escape);
			Assert.IsFalse(m_Line.ShowsSuggestions);
			Assert.IsTrue(m_Window.Logs.Channels.IsOpen);
			Press(KeyCode.Escape);
			Assert.IsFalse(m_Window.Logs.Channels.IsOpen);
			Assert.AreEqual("~", m_Window.Q<TextField>("chirp-console-search").value);
			Press(KeyCode.Escape);
			Assert.AreEqual("", m_Window.Q<TextField>("chirp-console-search").value);
			Assert.AreEqual("/chirp-tests.p", m_Field.value, "Escape does not take the line");
			Assert.IsTrue(ChirpConsole.IsOpen);
			Press(KeyCode.Escape);
			Assert.IsFalse(ChirpConsole.IsOpen);
		}

		[UnityTest]
		public IEnumerator TheSearchTakesTheKeysAndTheSuggestionsGo()
		{
			m_Field.value = "/chirp-tests.p";
			yield return null;

			Send(KeyDownEvent.GetPooled('\0', KeyCode.F, EventModifiers.Control));
			yield return null;

			AssertFocused(m_Window.Q<TextField>("chirp-console-search"));
			Assert.IsFalse(m_Line.ShowsSuggestions);
		}

		[UnityTest]
		public IEnumerator TheOpeningKeyIsNotTyped()
		{
			ChirpConsole.ToggleCharacter = '`';

			Send(KeyDownEvent.GetPooled('`', KeyCode.None, EventModifiers.None));
			yield return null;

			Assert.AreEqual("", m_Field.value);
		}

		[UnityTest]
		public IEnumerator ATargetIsFoundByNameAndByPathInactiveOrNot()
		{
			GameObject parent = Make("Chirp Enemies", null, 0);
			Make("Chirp Grunt (3)", parent, 3);
			Make("Chirp Sleeper", parent, 4).SetActive(false);

			Run("/chirp-tests.poke \"Chirp Grunt (3)\"");
			Run("/chirp-tests.poke \"chirp enemies/chirp grunt (3)\"");
			Run("/chirp-tests.poke \"Chirp Sleeper\"");
			Run("/chirp-tests.poke \"Chirp Nobody\"");
			yield return null;

			string[] lines = Lines();
			Assert.AreEqual("  poked 3", lines[1]);
			Assert.AreEqual("  poked 3", lines[3]);
			Assert.AreEqual("  poked 4", lines[5]);
			StringAssert.Contains("nothing is called 'Chirp Nobody'", lines[7]);
		}

		[UnityTest]
		public IEnumerator TwoOfTheSameNameAreAnErrorThatListsThemAndAPathTellsThemApart()
		{
			Make("Chirp Twin", Make("Chirp A", null, 0), 1);
			Make("Chirp Twin", Make("Chirp B", null, 0), 2);

			Run("/chirp-tests.poke \"Chirp Twin\"");
			Run("/chirp-tests.poke \"Chirp B/Chirp Twin\"");
			yield return null;

			string[] lines = Lines();
			Assert.AreEqual("  'target': 2 objects are called 'Chirp Twin': Chirp A/Chirp Twin, Chirp B/Chirp Twin.", lines[1]);
			Assert.AreEqual("  poked 2", lines[3]);
		}

		[UnityTest]
		public IEnumerator TypedWithNoTargetTheListOffersTheFittingObjectsAndPickingOneRuns()
		{
			// The same path twice: only the picked object itself tells them apart.
			Make("Chirp Twin", null, 1);
			Make("Chirp Twin", null, 2);
			Make("Chirp Zed", null, 3);

			Run("/chirp-tests.poke");
			yield return null;
			Assert.AreEqual("/chirp-tests.poke ", m_Field.value);
			CollectionAssert.AreEqual(new[] { "Chirp Twin", "Chirp Twin", "Chirp Zed" }, m_Line.ShownSuggestions);
			AssertFocused(m_Field);

			Press(KeyCode.DownArrow);
			Press(KeyCode.Return);
			yield return null;
			string first = Lines().Last();
			Assert.AreEqual("> /chirp-tests.poke \"Chirp Twin\"", Lines()[Lines().Length - 2]);
			Assert.AreEqual("", m_Field.value);

			Run("/chirp-tests.poke");
			Press(KeyCode.Return);
			yield return null;
			string second = Lines().Last();

			CollectionAssert.AreEquivalent(new[] { "  poked 1", "  poked 2" }, new[] { first, second });
		}

		[UnityTest]
		public IEnumerator TypingFiltersTheTargetsAndEnterOrAClickTakesOne()
		{
			Make("Chirp Alpha", null, 1);
			Make("Chirp Beta", null, 2);

			m_Field.value = "/chirp-tests.poke bet";
			CollectionAssert.IsEmpty(m_Line.ShownSuggestions, "the scene is looked through on Tab");
			Assert.AreEqual("Tab: search the scene for ConsoleTestTarget matching 'bet'", m_Line.ShownHint);
			Press(KeyCode.Tab);
			Assert.AreEqual("/chirp-tests.poke bet", m_Field.value);
			CollectionAssert.AreEqual(new[] { "Chirp Beta" }, m_Line.ShownSuggestions);
			Press(KeyCode.Return);
			yield return null;
			Assert.AreEqual("  poked 2", Lines().Last());

			m_Field.value = "/chirp-tests.poke ";
			Press(KeyCode.Tab);
			yield return null;
			Click(m_Window.Query<VisualElement>(className: "chirp-suggestion").ToList()[0]);
			yield return null;
			Assert.AreEqual("  poked 1", Lines().Last());
			AssertFocused(m_Field);
		}

		[UnityTest]
		public IEnumerator ASearchStartsWithTabNarrowsAsItIsTypedAndEndsWithItsArgument()
		{
			Make("Chirp Alpha", null, 1);
			GameObject beta = Make("Chirp Beta", null, 2);

			m_Field.value = "/chirp-tests.give ";
			Assert.AreEqual("Tab: search the scene for ConsoleTestTarget", m_Line.ShownHint);
			CollectionAssert.IsEmpty(m_Line.ShownSuggestions);
			Press(KeyCode.Tab);
			CollectionAssert.AreEqual(new[] { "Chirp Alpha", "Chirp Beta" }, m_Line.ShownSuggestions);

			m_Field.value = "/chirp-tests.give b";
			CollectionAssert.AreEqual(new[] { "Chirp Beta" }, m_Line.ShownSuggestions);
			Object.DestroyImmediate(beta);
			m_Field.value = "/chirp-tests.give be";
			CollectionAssert.IsEmpty(m_Line.ShownSuggestions, "destroyed since the search");
			Assert.AreEqual("No ConsoleTestTarget matches 'be'", m_Line.ShownHint);

			m_Field.value = "/chirp-tests.give ";
			Press(KeyCode.Tab);
			yield return null;
			Assert.AreEqual("/chirp-tests.give \"Chirp Alpha\" ", m_Field.value, "a second Tab takes the marked one");
			CollectionAssert.IsEmpty(m_Line.ShownSuggestions);

			// Escape ends a search, and Tab starts another.
			m_Field.value = "/chirp-tests.give al";
			Press(KeyCode.Tab);
			Press(KeyCode.Escape);
			Assert.IsFalse(m_Line.ShowsSuggestions);
			Press(KeyCode.Tab);
			CollectionAssert.AreEqual(new[] { "Chirp Alpha" }, m_Line.ShownSuggestions);
		}

		[UnityTest]
		public IEnumerator ASlashListsEveryCommandAndTheRowsFollowTheMark()
		{
			m_Field.value = "/";
			yield return null;
			yield return null;

			var entries = new List<ConsoleEntry>();
			ConsoleRegistry.GetEntries(entries);
			CollectionAssert.AreEquivalent(entries.Select(entry => "/" + entry.TypedName), m_Line.ShownSuggestions);
			Assert.Greater(entries.Count, CommandLineField.c_Rows + 2);

			List<string> all = m_Line.ShownSuggestions.ToList();
			CollectionAssert.AreEqual(all.Take(CommandLineField.c_Rows), RowTexts());
			for (int i = 0; i < CommandLineField.c_Rows + 1; i++)
				Press(KeyCode.DownArrow);
			CollectionAssert.AreEqual(all.Skip(2).Take(CommandLineField.c_Rows), RowTexts());
			StringAssert.EndsWith($"({CommandLineField.c_Rows + 2}/{all.Count})", m_Line.ShownHint);

			Press(KeyCode.Tab);
			Assert.AreEqual(all[CommandLineField.c_Rows + 1] + " ", m_Field.value);
		}

		[UnityTest]
		public IEnumerator TheWheelMovesTheRowsAndLeavesTheMarkAndTheLine()
		{
			m_Field.value = "/";
			yield return null;
			yield return null;
			string[] all = m_Line.ShownSuggestions.ToArray();

			Wheel(3);
			CollectionAssert.AreEqual(all.Skip(1).Take(CommandLineField.c_Rows), RowTexts());
			Wheel(-3);
			Wheel(-3);
			CollectionAssert.AreEqual(all.Take(CommandLineField.c_Rows), RowTexts());
			for (int i = 0; i < all.Length; i++)
				Wheel(3);
			CollectionAssert.AreEqual(all.Skip(all.Length - CommandLineField.c_Rows), RowTexts());

			Assert.AreEqual(0, m_Line.Marked);
			Assert.AreEqual("/", m_Field.value);
			AssertFocused(m_Field);
		}

		[UnityTest]
		public IEnumerator WithNoSlashNothingIsSuggestedAndTheLineStillRuns()
		{
			m_Field.value = "chirp-tests.p";
			Assert.IsFalse(m_Line.ShowsSuggestions);

			Run("chirp-tests.play-value 7");
			yield return null;
			Assert.AreEqual(7, ConsoleTargetCommands.PlayValue);
		}

		[UnityTest]
		public IEnumerator TheTipSitsRightOverTheFieldUnderTheList()
		{
			Make("Chirp Alpha", null, 1);
			m_Field.value = "/chirp-tests.poke ";
			Press(KeyCode.Tab);
			yield return null;
			yield return null;

			Rect tip = m_Window.Q("chirp-console-tip").worldBound;
			Rect list = m_Window.Q("chirp-console-suggestions").worldBound;
			Assert.Greater(tip.height, 0);
			Assert.LessOrEqual(tip.yMax, m_Field.worldBound.yMin + 1);
			Assert.LessOrEqual(list.yMax, tip.yMin + 1);
			Assert.Less(tip.width, list.width);
		}

		[UnityTest]
		public IEnumerator APickBeforeARequiredValueGoesIntoTheLine()
		{
			Make("Chirp Alpha", null, 1);

			Run("/chirp-tests.give");
			Press(KeyCode.Return);
			yield return null;
			Assert.AreEqual("/chirp-tests.give \"Chirp Alpha\" ", m_Field.value);

			m_Field.value += "5";
			Press(KeyCode.Return);
			yield return null;
			Assert.AreEqual("  1 got 5", Lines().Last());
		}

		[UnityTest]
		public IEnumerator WithNoFittingObjectItSaysSo()
		{
			Run("/chirp-tests.poke");
			yield return null;

			Assert.AreEqual("  'chirp-tests.poke' needs a ConsoleTestTarget, and there is none in the loaded scenes.", Lines().Last());
			Assert.AreEqual("", m_Field.value);
		}

		[UnityTest]
		public IEnumerator HelpListsTheCommandsAndDescribesOneAndClearForgetsTheLog()
		{
			Run("/help");
			yield return null;
			string[] lines = Lines();
			CollectionAssert.Contains(lines, "  /clear  Forgets every line of the log.");
			CollectionAssert.Contains(lines, "  /chirp-tests.poke <target: ConsoleTestTarget>  Says which target it was given.");
			CollectionAssert.Contains(lines, "  /help <name: string = null>  Lists the commands and options, or describes one.");

			ChirpConsole.Store.Clear();
			Run("/help chirp-tests.give");
			Run("/help chirp-tests.play-value");
			Run("/help chirp-tests.gvie");
			yield return null;
			lines = Lines();
			CollectionAssert.Contains(lines, "  amount: an int");
			CollectionAssert.Contains(lines, "  takes an int");
			CollectionAssert.Contains(lines, "  is 0");
			StringAssert.Contains("Did you mean 'chirp-tests.give'?", lines.Last());

			Run("/clear");
			yield return null;
			Assert.IsEmpty(Lines());
		}

		private void Wheel(float delta)
		{
			VisualElement row = m_Window.Q(className: "chirp-suggestion");
			using (WheelEvent evt = WheelEvent.GetPooled(new Event { type = EventType.ScrollWheel, delta = new Vector2(0, delta), mousePosition = row.worldBound.center }))
			{
				evt.target = row;
				row.SendEvent(evt);
			}
		}

		private string[] RowTexts() =>
			m_Window
				.Query<VisualElement>(className: "chirp-suggestion")
				.Where(row => row.resolvedStyle.display == DisplayStyle.Flex)
				.ToList()
				.Select(row => row.Q<Label>(className: "chirp-suggestion__text").text)
				.ToArray();

		private GameObject Make(string name, GameObject parent, int id)
		{
			var target = new GameObject(name);
			if (parent != null)
				target.transform.SetParent(parent.transform);
			if (id > 0)
				target.AddComponent<ConsoleTestTarget>().Id = id;
			m_Objects.Add(target);
			return target;
		}

		// Types the line and presses Enter, with the suggestions out of the way.
		private void Run(string line)
		{
			m_Field.value = line;
			m_Line.CloseSuggestions();
			Press(KeyCode.Return);
		}

		private void Press(KeyCode key)
		{
			char character =
				key == KeyCode.Return ? '\n'
				: key == KeyCode.Tab ? '\t'
				: '\0';
			Send(KeyDownEvent.GetPooled('\0', key, EventModifiers.None));
			if (character != '\0')
				Send(KeyDownEvent.GetPooled(character, KeyCode.None, EventModifiers.None));
			if (key == KeyCode.Return)
				Send(NavigationSubmitEvent.GetPooled());
			else if (key == KeyCode.Tab)
				Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Next));
			else if (key == KeyCode.UpArrow || key == KeyCode.DownArrow)
				Send(NavigationMoveEvent.GetPooled(key == KeyCode.UpArrow ? NavigationMoveEvent.Direction.Up : NavigationMoveEvent.Direction.Down));
		}

		// To whatever has the keys, or to the field's text when the field has them.
		private void Send(EventBase evt)
		{
			using (evt)
			{
				var target = m_Window.panel?.focusController.focusedElement as VisualElement;
				if (target == null)
					return;
				if (target == m_Field)
					target = m_Field.Q<TextElement>();
				evt.target = target;
				target.SendEvent(evt);
			}
		}

		private static void Click(VisualElement element)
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

		private void AssertCaretAtEnd()
		{
			Assert.Greater(m_Field.value.Length, 0);
			Assert.AreEqual(m_Field.value.Length, m_Field.textSelection.cursorIndex, m_Field.value);
			Assert.AreEqual(m_Field.value.Length, m_Field.textSelection.selectIndex, m_Field.value);
		}

		private static void AssertFocused(VisualElement expected)
		{
			var focused = expected.focusController.focusedElement as VisualElement;
			Assert.IsTrue(expected == focused || expected.Contains(focused), $"focus is on {focused?.name}: {focused}");
		}

		// The console's own lines, oldest first.
		private static string[] Lines()
		{
			LogStore store = ChirpConsole.Store;
			store.GetRange(out long first, out int count);
			var lines = new List<string>();
			var text = new byte[4096];
			for (long sequence = first; sequence < first + count; sequence++)
			{
				if (!store.TryGetEntry(sequence, out LogEntry entry) || store.Channels.GetName(entry.Channel) != "Console")
					continue;

				int length = store.CopyMessage(sequence, text);
				for (int i = 0; i < entry.RepeatCount; i++)
					lines.Add(Encoding.UTF8.GetString(text, 0, length));
			}

			return lines.ToArray();
		}
	}
}
