using System.Collections.Generic;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class HotkeyTests
	{
		[TestCase("K", HotkeyModifiers.None, "K")]
		[TestCase("ctrl+k", HotkeyModifiers.Control, "K")]
		[TestCase("Ctrl + Shift + K", HotkeyModifiers.Control | HotkeyModifiers.Shift, "K")]
		[TestCase("Option+1", HotkeyModifiers.Alt, "Digit1")]
		[TestCase("Cmd+F9", HotkeyModifiers.Command, "F9")]
		[TestCase("Control+`", HotkeyModifiers.Control, "Backquote")]
		[TestCase("Shift+numpad5", HotkeyModifiers.Shift, "Numpad5")]
		[TestCase("Esc", HotkeyModifiers.None, "Escape")]
		public void ReadsModifiersAndAKey(string text, object modifiers, string key)
		{
			Assert.IsTrue(Hotkey.TryParse(text, out Hotkey hotkey));

			Assert.AreEqual(modifiers, hotkey.Modifiers);
			Assert.AreEqual(key, hotkey.Key);
		}

		[Test]
		public void TheOrderOfTheModifiersDoesNotMatterAndIsShownTheSame()
		{
			Assert.IsTrue(Hotkey.TryParse("Cmd+Alt+Shift+Ctrl+2", out Hotkey one));
			Assert.IsTrue(Hotkey.TryParse("Ctrl+Shift+Alt+Cmd+2", out Hotkey other));

			Assert.AreEqual(one, other);
			Assert.AreEqual("Ctrl+Shift+Alt+Cmd+2", one.ToString());
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase("Ctrl")]
		[TestCase("Ctrl+")]
		[TestCase("Ctrl+Nope")]
		[TestCase("K+Ctrl")]
		[TestCase("Ctrl+Ctrl+K")]
		[TestCase("Hyper+K")]
		[TestCase("F13")]
		[TestCase("Ctrl+K+L")]
		public void RefusesAnythingElse(string text) => Assert.IsFalse(Hotkey.TryParse(text, out _));

		[Test]
		public void TheFirstOfTwoKeepsAHotkeyAndTheWarningNamesBoth()
		{
			ConsoleEntry first = Command("Chirp/First", "Ctrl+K");
			ConsoleEntry second = Command("Chirp/Second", "control+k");
			var warnings = new List<string>();
			var map = new Dictionary<Hotkey, ConsoleEntry>();

			HotkeyMap.Build(new List<ConsoleEntry> { first, second }, "Backquote", map, warnings.Add);

			Assert.AreEqual(1, map.Count);
			Assert.AreSame(first, System.Linq.Enumerable.Single(map.Values));
			Assert.AreEqual(1, warnings.Count);
			StringAssert.Contains("chirp.first", warnings[0]);
			StringAssert.Contains("chirp.second", warnings[0]);
		}

		[Test]
		public void TheOpeningKeyAWrongTextAndAnOptionThatIsNoBoolAreLeftOut()
		{
			var number = new ConsoleEntry("Chirp/Number", new ConsoleParameter("Number", ConsoleValueKind.Int), _ => ConsoleValue.From(1), null, hotkey: "F5");
			var warnings = new List<string>();
			var map = new Dictionary<Hotkey, ConsoleEntry>();

			HotkeyMap.Build(
				new List<ConsoleEntry> { Command("Chirp/Open", "Shift+Backquote"), Command("Chirp/Wrong", "Ctrl+Nope"), number },
				"Backquote",
				map,
				warnings.Add
			);

			Assert.IsEmpty(map);
			Assert.AreEqual(3, warnings.Count, string.Join("\n", warnings));
		}

		private static ConsoleEntry Command(string path, string hotkey) => new ConsoleEntry(path, new ConsoleParameter[0], (object _, in ConsoleArguments __) => null, hotkey: hotkey);
	}
}
