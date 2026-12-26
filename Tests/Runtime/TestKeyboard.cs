#if CHIRP_CONSOLE_INPUT_SYSTEM
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// A keyboard for tests, whose keys reach the game whether or not the Editor is the focused application. Make it in <c>SetUp</c> and dispose of
	/// it in <c>TearDown</c>.
	/// </summary>
	/// <remarks>
	/// By default the Input System turns a keyboard off while the game has no focus, and gives its events to the Editor instead. Two settings
	/// together stop that; they are changed in memory only and put back by <see cref="Dispose"/>, or when Play mode ends in the middle of a test.
	/// </remarks>
	internal sealed class TestKeyboard : IDisposable
	{
		private readonly InputSettings m_Settings;
		private readonly InputSettings.BackgroundBehavior m_BackgroundBehavior;
#if UNITY_EDITOR
		private readonly InputSettings.EditorInputBehaviorInPlayMode m_EditorBehavior;
#endif
		private readonly Keyboard m_Keyboard;
		private bool m_Disposed;

		public TestKeyboard()
		{
			m_Settings = InputSystem.settings;
			m_BackgroundBehavior = m_Settings.backgroundBehavior;
			m_Settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
			m_EditorBehavior = m_Settings.editorInputBehaviorInPlayMode;
			m_Settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
			Application.quitting += Dispose;

			// After the settings: a keyboard added without focus is turned off as it is added.
			m_Keyboard = InputSystem.AddDevice<Keyboard>("ConsoleTestKeyboard");
			m_Keyboard.MakeCurrent();
		}

		/// <summary>Holds <paramref name="keys"/> down together for two frames, then lets go of them for two.</summary>
		public IEnumerator Press(params Key[] keys)
		{
			InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState(keys));
			yield return null;
			yield return null;
			InputSystem.QueueStateEvent(m_Keyboard, new KeyboardState());
			yield return null;
			yield return null;
		}

		public void Dispose()
		{
			if (m_Disposed)
				return;

			m_Disposed = true;
			Application.quitting -= Dispose;
			InputSystem.RemoveDevice(m_Keyboard);
			m_Settings.backgroundBehavior = m_BackgroundBehavior;
#if UNITY_EDITOR
			m_Settings.editorInputBehaviorInPlayMode = m_EditorBehavior;
#endif
		}
	}
}
#endif
