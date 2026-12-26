using System;
using System.Collections.Generic;
using System.Text;
using Unity.Scripting.LifecycleManagement;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The keys held together with a hotkey's own.</summary>
	[Flags]
	internal enum HotkeyModifiers : byte
	{
		None = 0,
		Control = 1,
		Shift = 2,
		Alt = 4,
		Command = 8,
	}

	/// <summary><c>Ctrl+Shift+K</c> read into modifiers and a key.</summary>
	internal readonly struct Hotkey : IEquatable<Hotkey>
	{
		// The names of the Input System's Key enum, which this assembly does not reference.
		[NoAutoStaticsCleanup]
		private static readonly Dictionary<string, string> s_Keys = MakeKeys();

		private Hotkey(HotkeyModifiers modifiers, string key)
		{
			Modifiers = modifiers;
			Key = key;
		}

		public HotkeyModifiers Modifiers { get; }

		/// <summary>The key's name in the Input System's <c>Key</c> enum: <c>K</c>, <c>Digit1</c>, <c>F9</c>.</summary>
		public string Key { get; }

		/// <summary>Reads modifiers and one key with <c>+</c> between, the key last. Case is ignored. False for anything else.</summary>
		public static bool TryParse(string text, out Hotkey hotkey)
		{
			hotkey = default;
			if (string.IsNullOrEmpty(text))
				return false;

			string[] parts = text.Split('+');
			var modifiers = HotkeyModifiers.None;
			for (int i = 0; i < parts.Length - 1; i++)
			{
				HotkeyModifiers modifier = ModifierOf(parts[i].Trim());
				if (modifier == HotkeyModifiers.None || (modifiers & modifier) != 0)
					return false;
				modifiers |= modifier;
			}

			if (!s_Keys.TryGetValue(parts[parts.Length - 1].Trim(), out string key))
				return false;

			hotkey = new Hotkey(modifiers, key);
			return true;
		}

		/// <summary>Every name <see cref="Key"/> can be. For tests.</summary>
		internal static IEnumerable<string> KeyNames => s_Keys.Values;

		public bool Equals(Hotkey other) => Modifiers == other.Modifiers && Key == other.Key;

		public override bool Equals(object obj) => obj is Hotkey other && Equals(other);

		public override int GetHashCode() => HashCode.Combine(Modifiers, Key);

		/// <summary>The modifiers in the order Ctrl, Shift, Alt, Cmd, then the key.</summary>
		public override string ToString()
		{
			var text = new StringBuilder();
			if ((Modifiers & HotkeyModifiers.Control) != 0)
				text.Append("Ctrl+");
			if ((Modifiers & HotkeyModifiers.Shift) != 0)
				text.Append("Shift+");
			if ((Modifiers & HotkeyModifiers.Alt) != 0)
				text.Append("Alt+");
			if ((Modifiers & HotkeyModifiers.Command) != 0)
				text.Append("Cmd+");
			return text.Append(Key != null && Key.StartsWith("Digit", StringComparison.Ordinal) ? Key.Substring(5) : Key).ToString();
		}

		private static HotkeyModifiers ModifierOf(string name)
		{
			switch (name.ToLowerInvariant())
			{
				case "ctrl":
				case "control":
					return HotkeyModifiers.Control;
				case "shift":
					return HotkeyModifiers.Shift;
				case "alt":
				case "option":
					return HotkeyModifiers.Alt;
				case "cmd":
				case "command":
				case "meta":
					return HotkeyModifiers.Command;
				default:
					return HotkeyModifiers.None;
			}
		}

		private static Dictionary<string, string> MakeKeys()
		{
			var keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			string[] named =
			{
				"Space", "Enter", "Tab", "Backquote", "Quote", "Semicolon", "Comma", "Period", "Slash", "Backslash", "LeftBracket", "RightBracket",
				"Minus", "Equals", "Escape", "LeftArrow", "RightArrow", "UpArrow", "DownArrow", "Backspace", "PageDown", "PageUp", "Home", "End",
				"Insert", "Delete", "NumpadEnter", "NumpadDivide", "NumpadMultiply", "NumpadPlus", "NumpadMinus", "NumpadPeriod", "NumpadEquals",
			};
			foreach (string name in named)
				keys.Add(name, name);
			for (char letter = 'A'; letter <= 'Z'; letter++)
				keys.Add(letter.ToString(), letter.ToString());
			for (int i = 0; i <= 9; i++)
			{
				keys.Add(i.ToString(), "Digit" + i);
				keys.Add("Digit" + i, "Digit" + i);
				keys.Add("Numpad" + i, "Numpad" + i);
			}

			for (int i = 1; i <= 12; i++)
				keys.Add("F" + i, "F" + i);
			keys.Add("`", "Backquote");
			keys.Add("Esc", "Escape");
			keys.Add("Return", "Enter");
			keys.Add("Del", "Delete");
			keys.Add("Up", "UpArrow");
			keys.Add("Down", "DownArrow");
			keys.Add("Left", "LeftArrow");
			keys.Add("Right", "RightArrow");
			return keys;
		}
	}

	/// <summary>Which entry each hotkey belongs to.</summary>
	internal static class HotkeyMap
	{
		/// <summary>
		/// Clears <paramref name="target"/> and fills it from the entries, in their order: of two with one hotkey the first keeps it.
		/// </summary>
		/// <param name="entries">The entries.</param>
		/// <param name="reserved">The name of the key that opens the console, which no hotkey can have; null or <c>None</c> for none.</param>
		/// <param name="target">The dictionary to fill.</param>
		/// <param name="warn">Told about each hotkey that is left out; can be null.</param>
		public static void Build(List<ConsoleEntry> entries, string reserved, Dictionary<Hotkey, ConsoleEntry> target, Action<string> warn = null)
		{
			target.Clear();
			foreach (ConsoleEntry entry in entries)
			{
				if (string.IsNullOrEmpty(entry.Hotkey))
					continue;

				if (!Hotkey.TryParse(entry.Hotkey, out Hotkey hotkey))
					warn?.Invoke($"The hotkey '{entry.Hotkey}' of '{entry.TypedName}' cannot be read.");
				else if (entry.IsOption && !(entry.CanSet && entry.Value.Kind == ConsoleValueKind.Bool))
					warn?.Invoke($"The hotkey of '{entry.TypedName}' does nothing: only a command, or a bool that can be set, can have one.");
				else if (hotkey.Key == reserved)
					warn?.Invoke($"The hotkey '{hotkey}' of '{entry.TypedName}' is left out: its key opens the console.");
				else if (target.TryGetValue(hotkey, out ConsoleEntry first))
					warn?.Invoke($"The hotkey '{hotkey}' of '{entry.TypedName}' is left out: '{first.TypedName}' has it.");
				else
					target.Add(hotkey, entry);
			}
		}
	}
}
