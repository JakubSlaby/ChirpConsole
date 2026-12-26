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
	/// <summary>The list of scene objects, from a row of the Options tab and from the command line.</summary>
	public class ObjectPickerPlayTests
	{
		private readonly List<GameObject> m_Objects = new List<GameObject>();
		private ConsoleWindow m_Window;
		private ObjectPicker m_Picker;
		private PanelTestOptions m_Options;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			ChirpConsole.Uninstall();
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 256, TextCapacity = 1 << 16 });
			ChirpConsole.ScaleOverride = 1;
			m_Options = new PanelTestOptions();
			ConsoleRegistry.Register(m_Options);
			ChirpConsole.Open();
			yield return null;
			m_Window = Object.FindAnyObjectByType<ConsoleBehaviour>().Window;
			m_Picker = m_Window.Picker;
			m_Window.Show(m_Window.Options);
			yield return null;
			yield return null;
			ChirpConsole.Store.Clear();
		}

		[TearDown]
		public void TearDown()
		{
			ConsoleRegistry.Unregister(m_Options);
			ChirpConsole.ScaleOverride = 0;
			ChirpConsole.Uninstall();
			foreach (GameObject target in m_Objects)
				Object.DestroyImmediate(target);
			m_Objects.Clear();
		}

		[UnityTest]
		public IEnumerator RunningWithNonePickedListsTheFittingObjectsAndPickingOneRunsTheCommandOnIt()
		{
			GameObject parent = Make("Chirp Enemies", null, false);
			Make("Chirp Grunt", parent, true);
			ConsoleTestTarget scout = Make("Chirp Scout", parent, true).GetComponent<ConsoleTestTarget>();
			Make("Chirp Rock", null, false);

			Heal.Run();
			yield return null;
			yield return null;

			Assert.IsTrue(m_Picker.IsOpen);
			CollectionAssert.AreEqual(new[] { "Chirp Grunt", "Chirp Scout" }, Names());
			Assert.AreEqual("Chirp Enemies/Chirp Grunt", m_Picker.Shown[0].Path);
			Assert.IsTrue(ChirpConsole.IsTyping, "the search has the keys");
			Assert.AreEqual(0, m_Options.Healed);

			Click(m_Picker.Query<VisualElement>(className: "chirp-picker__item").ToList()[1]);
			yield return null;

			Assert.IsFalse(m_Picker.IsOpen);
			Assert.AreSame(scout, m_Options.HealedTarget);
			Assert.AreEqual(10, m_Options.Healed);
			Assert.AreEqual("Chirp Scout", Heal.Fields[0].Q<Button>().text);
			Assert.IsFalse(ChirpConsole.IsTyping, "the tab has the keys again");
		}

		[UnityTest]
		public IEnumerator SearchNarrowsByNameAndPathAndEnterTakesTheMarkedOne()
		{
			GameObject parent = Make("Chirp Enemies", null, false);
			Make("Chirp Grunt", parent, true);
			Make("Chirp Scout", parent, true);
			Make("Chirp Friend", null, true);

			Heal.Run();
			var search = m_Picker.Q<TextField>("chirp-console-picker-search");
			search.value = "enemies/";
			CollectionAssert.AreEqual(new[] { "Chirp Grunt", "Chirp Scout" }, Names());
			search.value = "friend";
			CollectionAssert.AreEqual(new[] { "Chirp Friend" }, Names());
			search.value = "nothing like it";
			Assert.AreEqual("No object matches", m_Picker.EmptyText);
			search.value = "enemies";
			yield return null;

			Press(KeyCode.DownArrow);
			Press(KeyCode.Return);
			yield return null;

			Assert.AreEqual("Chirp Scout", m_Options.HealedTarget.name);
		}

		[UnityTest]
		public IEnumerator InactiveOnesAreListedOnlyWithTheSwitchOn()
		{
			Make("Chirp Sleeper", null, true).SetActive(false);

			Heal.Run();
			yield return null;
			Assert.IsEmpty(m_Picker.Shown);
			Assert.AreEqual("Only inactive ones fit: turn on Inactive", m_Picker.EmptyText);

			m_Picker.Q<Toggle>().value = true;
			CollectionAssert.AreEqual(new[] { "Chirp Sleeper" }, Names());
			Assert.IsNull(m_Picker.EmptyText);
		}

		[UnityTest]
		public IEnumerator ADestroyedObjectGoesBackToPick()
		{
			GameObject grunt = Make("Chirp Grunt", null, true);
			Heal.Fields[0].Choose(grunt.GetComponent<ConsoleTestTarget>());
			Assert.AreEqual("Chirp Grunt", Heal.Fields[0].Q<Button>().text);

			Object.DestroyImmediate(grunt);
			yield return new WaitForSecondsRealtime(0.5f);
			Assert.AreEqual("Pick…", Heal.Fields[0].Q<Button>().text);

			Heal.Run();
			Assert.IsTrue(m_Picker.IsOpen);
			Assert.AreEqual("No ConsoleTestTarget in the loaded scenes", m_Picker.EmptyText);
			Assert.AreEqual(0, m_Options.Healed);
		}

		[UnityTest]
		public IEnumerator ClickingTheFieldPicksWithoutRunningAndEscapeClosesThePickerFirst()
		{
			Make("Chirp Grunt", null, true);

			Click(Heal.Fields[0].Q<Button>());
			yield return null;
			yield return null;
			Assert.IsTrue(m_Picker.IsOpen);
			Press(KeyCode.Return);
			yield return null;
			Assert.AreEqual("Chirp Grunt", Heal.Fields[0].Q<Button>().text);
			Assert.AreEqual(0, m_Options.Healed);

			Click(Heal.Fields[0].Q<Button>());
			yield return null;
			Press(KeyCode.Escape);
			Assert.IsFalse(m_Picker.IsOpen);
			Assert.IsTrue(ChirpConsole.IsOpen);
			Assert.IsEmpty(m_Picker.Shown, "nothing of the scene is kept");
		}

		[UnityTest]
		public IEnumerator TheCommandLineOpensItWithF1OrTheRowUnderItsSuggestions()
		{
			for (int i = 0; i < 12; i++)
				Make("Chirp Target " + i.ToString("00"), null, true);
			m_Window.Show(m_Window.Logs);
			yield return null;
			yield return null;
			var field = m_Window.Q<TextField>("chirp-console-command");

			m_Window.CommandLine.Text = "chirp-tests.poke ";
			Press(KeyCode.F1);
			yield return null;
			Assert.IsTrue(m_Picker.IsOpen);
			Assert.AreEqual(12, m_Picker.Shown.Count, "the short list stops at eight");
			Assert.IsFalse(m_Window.CommandLine.ShowsSuggestions);
			m_Picker.Pick(11);
			yield return null;
			CollectionAssert.Contains(OptionsTabPlayTests.Lines(), "> chirp-tests.poke \"Chirp Target 11\"");
			Assert.AreEqual("", field.value);

			m_Window.CommandLine.Text = "chirp-tests.give ";
			yield return null;
			Click(m_Window.Q<Label>(className: "chirp-suggestions__all"));
			yield return null;
			Assert.IsTrue(m_Picker.IsOpen);
			m_Picker.Pick(10);
			yield return null;
			Assert.AreEqual("chirp-tests.give \"Chirp Target 10\" ", field.value, "a value is still to be typed");
			Assert.AreEqual(field.value.Length, field.textSelection.cursorIndex);
			Assert.AreEqual(field.value.Length, field.textSelection.selectIndex);
		}

		private CommandRow Heal => (CommandRow)m_Window.Options.Row("chirp-panel.heal");

		private string[] Names() => m_Picker.Shown.Select(found => found.Name).ToArray();

		private GameObject Make(string name, GameObject parent, bool fits)
		{
			var target = new GameObject(name);
			if (parent != null)
				target.transform.SetParent(parent.transform);
			if (fits)
				target.AddComponent<ConsoleTestTarget>();
			m_Objects.Add(target);
			return target;
		}

		private static void Click(VisualElement element) => OptionsTabPlayTests.Click(element);

		// To whatever has the keys, as a press arrives: a key code, then a character and a navigation event for Enter.
		private void Press(KeyCode key)
		{
			Send(KeyDownEvent.GetPooled('\0', key, EventModifiers.None));
			if (key != KeyCode.Return)
				return;

			Send(KeyDownEvent.GetPooled('\n', KeyCode.None, EventModifiers.None));
			Send(NavigationSubmitEvent.GetPooled());
		}

		private void Send(EventBase evt)
		{
			using (evt)
			{
				var target = m_Window.panel.focusController.focusedElement as VisualElement;
				if (target == null)
					return;
				if (target is TextField field)
					target = field.Q<TextElement>();
				evt.target = target;
				target.SendEvent(evt);
			}
		}
	}
}
