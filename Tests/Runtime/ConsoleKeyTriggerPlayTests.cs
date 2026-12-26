#if CHIRP_CONSOLE_INPUT_SYSTEM
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>The trigger that startup made, pressed on a keyboard of the test's own.</summary>
	public class ConsoleKeyTriggerPlayTests
	{
		private Keyboard m_Keyboard;

		[SetUp]
		public void SetUp()
		{
			ChirpConsole.Uninstall();
			ChirpConsole.Install();
			m_Keyboard = InputSystem.AddDevice<Keyboard>("ConsoleTestKeyboard");
			m_Keyboard.MakeCurrent();
		}

		[TearDown]
		public void TearDown()
		{
			ConsoleKeyTrigger.Key = Key.Backquote;
			InputSystem.RemoveDevice(m_Keyboard);
			ChirpConsole.Uninstall();
		}

		[UnityTest]
		public IEnumerator BackquoteOpensAndCloses()
		{
			Assert.AreEqual(1, Object.FindObjectsByType<ConsoleKeyTrigger>(FindObjectsInactive.Include).Length, "startup makes one trigger");

			yield return Press(Key.Backquote);
			Assert.IsTrue(ChirpConsole.IsOpen);

			yield return Press(Key.Backquote);
			Assert.IsFalse(ChirpConsole.IsOpen);
		}

		[UnityTest]
		public IEnumerator AnotherKeyTakesItsPlace()
		{
			ConsoleKeyTrigger.Key = Key.F1;

			yield return Press(Key.Backquote);
			Assert.IsFalse(ChirpConsole.IsOpen);

			yield return Press(Key.F1);
			Assert.IsTrue(ChirpConsole.IsOpen);
		}

		[UnityTest]
		public IEnumerator NoKeyOpensNothing()
		{
			ConsoleKeyTrigger.Key = Key.None;

			yield return Press(Key.Backquote);

			Assert.IsFalse(ChirpConsole.IsOpen);
		}

		[UnityTest]
		public IEnumerator InATextFieldTheKeyClosesAndIsNotTyped()
		{
			ChirpConsole.Open();
			var field = new TextField();
			ConsoleWindow window = Object.FindAnyObjectByType<ConsoleBehaviour>().Window;
			window.Add(field);
			yield return null;
			yield return null;
			field.Focus();
			yield return null;

			Type(field, 'a');
			Type(field, ChirpConsole.ToggleCharacter);
			Assert.AreNotEqual('\0', ChirpConsole.ToggleCharacter);
			Assert.AreEqual("a", field.text);

			yield return Press(Key.Backquote);
			Assert.IsFalse(ChirpConsole.IsOpen);
			Assert.AreEqual("a", field.text);
			field.RemoveFromHierarchy();
		}

		private IEnumerator Press(Key key)
		{
			InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(key));
			yield return null;
			yield return null;
			InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
			yield return null;
			yield return null;
		}

		private static void Type(TextField field, char character)
		{
			using (KeyDownEvent down = KeyDownEvent.GetPooled(character, KeyCode.None, EventModifiers.None))
			{
				VisualElement target = field.Q<TextElement>();
				down.target = target;
				target.SendEvent(down);
			}
		}
	}
}
#endif
