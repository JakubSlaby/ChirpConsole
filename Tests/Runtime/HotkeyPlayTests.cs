#if CHIRP_CONSOLE_INPUT_SYSTEM
using System;
using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>Hotkeys, pressed on a keyboard of the Input System.</summary>
	public class HotkeyPlayTests
	{
		private TestKeyboard m_Keyboard;
		private HotkeyTestOptions m_Options;
		private HotkeyTestOptions m_Second;
		private Key m_Key;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			ChirpConsole.Uninstall();
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 256, TextCapacity = 1 << 16 });
			ChirpConsole.ScaleOverride = 1;
			m_Key = ConsoleKeyTrigger.Key;
			m_Keyboard = new TestKeyboard();
			m_Options = new HotkeyTestOptions();
			ConsoleRegistry.Register(m_Options);
			yield return null;
			yield return null;
		}

		[TearDown]
		public void TearDown()
		{
			ConsoleKeyTrigger.Key = m_Key;
			ConsoleRegistry.Unregister(m_Options);
			ConsoleRegistry.Unregister(m_Second);
			m_Second = null;
			m_Keyboard.Dispose();
			ChirpConsole.ScaleOverride = 0;
			ChirpConsole.Uninstall();
		}

		[UnityTest]
		public IEnumerator WithTheConsoleClosedACommandRunsAndABoolFlipsOncePerPress()
		{
			yield return m_Keyboard.Press(Key.LeftCtrl, Key.F7);
			Assert.AreEqual(1, m_Options.Fired);
			Assert.AreEqual(0, m_Options.Toggled);

			yield return m_Keyboard.Press(Key.RightCtrl, Key.LeftShift, Key.F7);
			Assert.IsTrue(m_Options.Flag);
			Assert.AreEqual(1, m_Options.Toggled);
			yield return m_Keyboard.Press(Key.LeftCtrl, Key.LeftShift, Key.F7);
			Assert.IsFalse(m_Options.Flag);
			Assert.AreEqual(1, m_Options.Fired, "Ctrl+F7 is not run by Ctrl+Shift+F7");

			yield return m_Keyboard.Press(Key.F7);
			Assert.AreEqual(1, m_Options.Fired);
			CollectionAssert.Contains(OptionsTabPlayTests.Lines(), "> /chirp-keys.fire");
			CollectionAssert.Contains(OptionsTabPlayTests.Lines(), "  Flag = true");
		}

		[UnityTest]
		public IEnumerator NothingRunsWhileATextFieldOfTheConsoleHasTheKeys()
		{
			ChirpConsole.Open();
			yield return null;
			yield return null;
			Assert.IsTrue(ChirpConsole.IsTyping, "the command line has the keys");

			yield return m_Keyboard.Press(Key.LeftCtrl, Key.F7);
			Assert.AreEqual(0, m_Options.Fired);

			ConsoleWindow window = Object.FindAnyObjectByType<ConsoleBehaviour>().Window;
			window.Show(window.Options);
			yield return null;
			yield return null;
			Assert.IsFalse(ChirpConsole.IsTyping);
			yield return m_Keyboard.Press(Key.LeftCtrl, Key.F7);
			Assert.AreEqual(1, m_Options.Fired, "with the Options tab open and no field focused");

			EntryRow row = window.Options.Row("chirp-keys.fire");
			Assert.AreEqual("Ctrl+F7", row.HotkeyText);
			window.Options.FocusSearch();
			yield return null;
			yield return m_Keyboard.Press(Key.LeftCtrl, Key.F7);
			Assert.AreEqual(1, m_Options.Fired);

			ChirpConsole.Close();
			yield return null;
			yield return m_Keyboard.Press(Key.LeftCtrl, Key.F7);
			Assert.AreEqual(2, m_Options.Fired);
		}

		[UnityTest]
		public IEnumerator TheSecondWithAHotkeyIsLeftOutWithAWarningThatNamesBoth()
		{
			LogAssert.Expect(LogType.Warning, new Regex("'chirp-second\\.fire' is left out: 'chirp-keys\\.fire' has it"));
			LogAssert.Expect(LogType.Warning, new Regex("'chirp-second\\.flag' is left out"));
			LogAssert.Expect(LogType.Warning, new Regex("'chirp-second\\.on-opening-key' is left out"));
			m_Second = new HotkeyTestOptions();
			ConsoleRegistry.Register(m_Second, "Chirp Second");
			yield return null;

			yield return m_Keyboard.Press(Key.LeftCtrl, Key.F7);

			Assert.AreEqual(1, m_Options.Fired);
			Assert.AreEqual(0, m_Second.Fired);
		}

		[UnityTest]
		public IEnumerator TheOpeningKeyIsNoHotkey()
		{
			ConsoleKeyTrigger.Key = Key.F8;
			yield return null;

			yield return m_Keyboard.Press(Key.F8);

			Assert.IsTrue(ChirpConsole.IsOpen);
			Assert.AreEqual(0, m_Options.Opened);
		}

		[Test]
		public void EveryKeyAHotkeyCanNameIsOneOfTheInputSystem()
		{
			foreach (string name in Hotkey.KeyNames)
				Assert.IsTrue(Enum.TryParse(name, out Key _), name);
		}
	}
}
#endif
