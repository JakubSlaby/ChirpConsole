using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Runs commands and flips <c>bool</c> options by their hotkeys, with the console open or closed, except while a text field of the console has the
	/// keys. It is on <see cref="ConsoleKeyTrigger"/>'s object.
	/// </summary>
	[AddComponentMenu("")]
	internal sealed class HotkeyTrigger : MonoBehaviour
	{
		private readonly List<ConsoleEntry> m_Entries = new List<ConsoleEntry>();
		private readonly Dictionary<Hotkey, ConsoleEntry> m_Map = new Dictionary<Hotkey, ConsoleEntry>();
		private readonly List<(Key Key, HotkeyModifiers Modifiers, ConsoleEntry Entry)> m_Keys = new List<(Key, HotkeyModifiers, ConsoleEntry)>();
		// Each warning once, although the map is made again whenever the registry changes.
		private readonly HashSet<string> m_Warned = new HashSet<string>();
		private int m_Version = -1;

		private void Update()
		{
			if (!ChirpConsole.IsInstalled)
				return;

			if (m_Version != ConsoleRegistry.Version)
				Rebuild();

			Keyboard keyboard = Keyboard.current;
			if (keyboard == null)
				return;

			for (int i = 0; i < m_Keys.Count; i++)
			{
				(Key key, HotkeyModifiers modifiers, ConsoleEntry entry) = m_Keys[i];
				if (key == ConsoleKeyTrigger.Key || !keyboard[key].wasPressedThisFrame || Held(keyboard) != modifiers || ChirpConsole.IsTyping)
					continue;

				Run(entry);
			}
		}

		private void Rebuild()
		{
			m_Version = ConsoleRegistry.Version;
			ConsoleRegistry.GetEntries(m_Entries);
			HotkeyMap.Build(m_Entries, ConsoleKeyTrigger.Key.ToString(), m_Map, Warn);
			m_Keys.Clear();
			foreach (KeyValuePair<Hotkey, ConsoleEntry> pair in m_Map)
			{
				if (Enum.TryParse(pair.Key.Key, out Key key))
					m_Keys.Add((key, pair.Key.Modifiers, pair.Value));
			}
		}

		private void Warn(string message)
		{
			if (m_Warned.Add(message))
				Debug.LogWarning(message);
		}

		// Exactly these: Ctrl+K is not also run by Ctrl+Shift+K.
		private static HotkeyModifiers Held(Keyboard keyboard)
		{
			HotkeyModifiers held = HotkeyModifiers.None;
			if (keyboard.ctrlKey.isPressed)
				held |= HotkeyModifiers.Control;
			if (keyboard.shiftKey.isPressed)
				held |= HotkeyModifiers.Shift;
			if (keyboard.altKey.isPressed)
				held |= HotkeyModifiers.Alt;
			if (IsPressed(keyboard.leftMetaKey) || IsPressed(keyboard.rightMetaKey))
				held |= HotkeyModifiers.Command;
			return held;
		}

		private static bool IsPressed(KeyControl key) => key != null && key.isPressed;

		private static void Run(ConsoleEntry entry)
		{
			if (!entry.IsOption)
			{
				ChirpConsole.Run(entry);
				return;
			}

			bool value;
			try
			{
				value = entry.Get().AsBool;
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				return;
			}

			ChirpConsole.Run(entry, ConsoleValue.From(!value));
		}
	}
}
