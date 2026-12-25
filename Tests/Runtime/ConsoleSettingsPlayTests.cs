using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>The console's own options, the gear that leads to them, and resetting and storing from the window.</summary>
	public class ConsoleSettingsPlayTests
	{
		private const string c_TimeKey = "chirp.console/console.time";
		private const string c_ScaleKey = "chirp.console/console.scale";

		private ConsoleWindow m_Window;

		private MemoryOptionStorage Storage => TestStorageSetUp.Storage;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			ChirpConsole.Uninstall();
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 256, TextCapacity = 1 << 16 });
			ChirpConsole.ScaleOverride = 1;
			Storage.Values.Clear();
			ChirpConsole.Open();
			yield return null;
			m_Window = Object.FindAnyObjectByType<ConsoleBehaviour>().Window;
		}

		[TearDown]
		public void TearDown()
		{
			ConsoleSettings.Time = LogTimeMode.Clock;
			ConsoleSettings.Scale = 0;
			ChirpConsole.ScaleOverride = 0;
			ChirpConsole.Uninstall();
			Storage.Values.Clear();
		}

		private static ConsoleEntry Entry(string name)
		{
			Assert.IsTrue(ConsoleRegistry.TryGet(name, out ConsoleEntry entry), name);
			return entry;
		}

		private IEnumerator Frames(int count = 3)
		{
			for (int i = 0; i < count; i++)
				yield return null;
		}

		private IEnumerator OpenSettings()
		{
			Click(m_Window.Q<Button>("chirp-console-settings"));
			yield return Frames(6);
		}

		private static void Click(Button button)
		{
			using NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled();
			submit.target = button;
			button.SendEvent(submit);
		}

		private EntryRow Row(string name)
		{
			EntryRow row = m_Window.Options.Row(name);
			Assert.IsNotNull(row, name);
			return row;
		}

		[UnityTest]
		public IEnumerator TheTimeSettingChangesTheRowsOnScreenAndOffGivesTheColumnToTheMessage()
		{
			ChirpConsole.Write(LogLevel.Info, "a line");
			yield return Frames();
			LogRow row = m_Window.Q<LogRow>();
			Label message = row.Q<Label>(className: "chirp-log-row__message");
			Label time = row.Q<Label>(className: "chirp-log-row__time");
			StringAssert.IsMatch(@"^\d\d:\d\d:\d\d\.\d{3}$", row.TimeLabelText);
			float narrow = message.layout.width;

			ChirpConsole.Run(Entry("console.time"), ConsoleValue.FromEnum((long)LogTimeMode.SinceLaunch));
			yield return Frames();
			row = m_Window.Q<LogRow>();
			StringAssert.IsMatch(@"^[+-]\d+\.\d{3}$", row.TimeLabelText);

			ChirpConsole.Run(Entry("console.time"), ConsoleValue.FromEnum((long)LogTimeMode.Off));
			yield return Frames();
			Assert.AreEqual(DisplayStyle.None, time.resolvedStyle.display);
			Assert.Greater(message.layout.width, narrow + 20);
			Assert.AreEqual("Off", Storage.Values[c_TimeKey].AsString);

			ChirpConsole.Run(Entry("console.time"), ConsoleValue.FromEnum((long)LogTimeMode.Clock));
			yield return Frames();
			Assert.AreEqual(DisplayStyle.Flex, time.resolvedStyle.display);
		}

		[UnityTest]
		public IEnumerator TheScaleSettingSizesThePanelUnderWhatATestSets()
		{
			PanelSettings panel = Object.FindAnyObjectByType<ConsoleBehaviour>().GetComponent<UIDocument>().panelSettings;
			ConsoleSettings.Scale = 2;
			yield return Frames();
			Assert.AreEqual(1, panel.scale, "what a test sets comes first");

			ChirpConsole.ScaleOverride = 0;
			yield return Frames();
			Assert.AreEqual(ConsoleBehaviour.LimitScale(2, Screen.height), panel.scale);

			ConsoleSettings.Scale = 3;
			yield return Frames();
			Assert.AreEqual(ConsoleBehaviour.LimitScale(3, Screen.height), panel.scale, "no larger than the screen has room for");
			Assert.AreEqual(3, ConsoleSettings.Scale, "the setting stays as set");

			ConsoleSettings.Scale = 1;
			yield return Frames();
			Assert.AreEqual(1, panel.scale);

			ConsoleSettings.Scale = 0;
			yield return Frames();
			Assert.AreEqual(ConsoleBehaviour.ScaleFor(Screen.dpi, Screen.height), panel.scale, "0 follows the screen");
		}

		[TestCase(3, 720, 2)]
		[TestCase(3, 1080, 3)]
		[TestCase(2.5f, 800, 2)]
		[TestCase(1.5f, 720, 1.5f)]
		[TestCase(3, 200, 1)]
		public void AScaleWithoutRoomIsAppliedAtTheLargestThatFits(float setting, int height, float expected) =>
			Assert.AreEqual(expected, ConsoleBehaviour.LimitScale(setting, height));

		[Test]
		public void TheScaleGoesInQuarterStepsFromOne()
		{
			ConsoleSettings.Scale = 0.1f;
			Assert.AreEqual(1, ConsoleSettings.Scale);
			ConsoleSettings.Scale = 1.6f;
			Assert.AreEqual(1.5f, ConsoleSettings.Scale);
			ConsoleSettings.Scale = 0;
			Assert.AreEqual(0, ConsoleSettings.Scale);
		}

		[UnityTest]
		public IEnumerator TheGearOpensTheOptionsWithTheConsoleGroupUnfoldedAndInView()
		{
			m_Window.Show(m_Window.Options);
			yield return Frames();
			Foldout group = m_Window.Options.Query<Foldout>(className: "chirp-options__group").ToList().Single(each => each.text == "Console");
			group.value = false;
			m_Window.Options.Q<TextField>("chirp-console-options-search").value = "nothing is called this";
			m_Window.Show(m_Window.Logs);
			yield return Frames();

			yield return OpenSettings();

			Assert.AreSame(m_Window.Options, m_Window.Current);
			Assert.AreEqual("", m_Window.Options.Q<TextField>("chirp-console-options-search").value);
			Assert.IsTrue(group.value);
			Rect view = m_Window.Options.Q<ScrollView>().contentViewport.worldBound;
			foreach (string name in new[] { "console.time", "console.scale" })
			{
				Rect row = Row(name).worldBound;
				Assert.GreaterOrEqual(row.yMin, view.yMin - 1, name);
				Assert.LessOrEqual(row.yMax, view.yMax + 1, name);
			}
		}

		[UnityTest]
		public IEnumerator ResetIsOnStoredRowsOnlyAndSetsTheDefaultAndForgets()
		{
			ChirpConsole.Run(Entry("console.time"), ConsoleValue.FromEnum((long)LogTimeMode.Off));
			yield return OpenSettings();
			Assert.IsTrue(Storage.Values.ContainsKey(c_TimeKey));

			Click(Row("console.time").Q<Button>(className: "chirp-option__reset"));
			yield return Frames();

			Assert.AreEqual(LogTimeMode.Clock, ConsoleSettings.Time);
			Assert.AreEqual("Clock", Row("console.time").Q<DropdownField>().value);
			Assert.IsFalse(Storage.Values.ContainsKey(c_TimeKey));
			foreach (EntryRow row in m_Window.Options.Rows)
				Assert.AreEqual(OptionPersistence.IsStored(row.Entry), row.Q<Button>(className: "chirp-option__reset") != null, row.Entry.TypedName);
		}

		[Test]
		public void TheResetCommandSetsTheDefaultAndForgets()
		{
			ChirpConsole.Run(Entry("console.time"), ConsoleValue.FromEnum((long)LogTimeMode.Off));

			Assert.AreEqual(CommandStatus.Done, CommandRunner.Run("reset console.time").Status);

			Assert.AreEqual(LogTimeMode.Clock, ConsoleSettings.Time);
			Assert.IsFalse(Storage.Values.ContainsKey(c_TimeKey));
		}

		[UnityTest]
		public IEnumerator ADragOfASliderIsStoredOnceAndAlsoWhenTheConsoleClosesUnderIt()
		{
			yield return OpenSettings();
			Slider slider = Row("console.scale").Q<Slider>();
			int writes = Storage.Writes;
			int flushes = Storage.Flushes;

			slider.value = 1.5f;
			slider.value = 2.1f;
			slider.value = 2.4f;
			Assert.AreEqual(2.5f, ConsoleSettings.Scale);
			Assert.AreEqual(writes, Storage.Writes, "no write on a step");

			ChirpConsole.Close();

			Assert.AreEqual(writes + 1, Storage.Writes);
			Assert.AreEqual(2.5f, Storage.Values[c_ScaleKey].AsFloat);
			Assert.AreEqual(flushes + 1, Storage.Flushes, "when the console closes");
		}
	}
}
