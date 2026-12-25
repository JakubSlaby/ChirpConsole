using System;
using System.Text;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class Utf8SearchTests
	{
		[TestCase("Sword landed", "Sword", 0)]
		[TestCase("Sword landed", "d l", 4)]
		[TestCase("Sword landed", "landed", 6)]
		[TestCase("Sword landed", "d", 4)]
		[TestCase("aaab", "aab", 1)]
		public void FoundAtTheStartMiddleAndEnd(string text, string needle, int expected) => Assert.AreEqual(expected, IndexOf(text, needle));

		[TestCase("Sword LANDED", "sword landed", 0)]
		[TestCase("sword landed", "LaNdEd", 6)]
		[TestCase("x Zz", "zZ", 2)]
		public void CaseIsIgnoredForAsciiLetters(string text, string needle, int expected) => Assert.AreEqual(expected, IndexOf(text, needle));

		// The neighbours of the letters differ from each other by the same 32 that upper and lower case do.
		[TestCase("@[\\]^", "`")]
		[TestCase("@[\\]^", "{")]
		[TestCase("`{|}~", "@")]
		[TestCase("a[b", "a{b")]
		public void CharactersThatAreNotLettersMatchOnlyThemselves(string text, string needle) => Assert.AreEqual(-1, IndexOf(text, needle));

		[Test]
		public void OtherCharactersMatchOnlyInTheSameCase()
		{
			// "ż" takes two bytes, so "ó" starts at byte 2.
			Assert.AreEqual(2, IndexOf("żółć", "ół"));
			Assert.AreEqual(0, IndexOf("Żółć", "Żó"));
			Assert.AreEqual(-1, IndexOf("żółć", "Ż"));
			Assert.AreEqual(0, IndexOf("中文 \uD83D\uDE00", "中"));
			Assert.AreEqual(7, IndexOf("中文 \uD83D\uDE00", "\uD83D\uDE00"));
		}

		[Test]
		public void ANeedleThatIsNotThereIsNotFound()
		{
			Assert.AreEqual(-1, IndexOf("Sword", "shield"));
			Assert.AreEqual(-1, IndexOf("Sword", "ords"));
			Assert.AreEqual(-1, IndexOf("Sword", "Swords"), "longer than the text");
			Assert.AreEqual(-1, IndexOf("", "a"));
		}

		[Test]
		public void AnEmptyNeedleIsFound()
		{
			Assert.AreEqual(0, IndexOf("Sword", ""));
			Assert.AreEqual(0, IndexOf("", ""));
		}

		private static int IndexOf(string text, string needle) => Utf8Search.IndexOf(Encoding.UTF8.GetBytes(text), Encoding.UTF8.GetBytes(needle));
	}
}
