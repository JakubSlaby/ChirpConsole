using System;
using System.Text;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class RowTextTests
	{
		[TestCase("one line", "one line")]
		[TestCase("first\nsecond", "first")]
		[TestCase("first\r\nsecond", "first")]
		[TestCase("\n  \n\tthird", " third")]
		[TestCase("<b></b>\nsecond", "second")]
		[TestCase("", "")]
		[TestCase("\n\n", "")]
		public void TheFirstLineWithAnythingToShow(string message, string expected) => Assert.AreEqual(expected, FirstLine(message));

		[TestCase("<color=#FF0000>red</color> text", "red text")]
		[TestCase("<color=red><b>both</b></color>", "both")]
		[TestCase("<COLOR=RED>upper</COLOR>", "upper")]
		[TestCase("<#ff8800>short</color>", "short")]
		[TestCase("<size=14>big</size> <a href=\"x\">link</a>", "big link")]
		[TestCase("line<br/>break", "linebreak")]
		public void TagsAreTakenOut(string message, string expected) => Assert.AreEqual(expected, FirstLine(message));

		[TestCase("a < b")]
		[TestCase("a <b and c> d")]
		[TestCase("List<int> has 3")]
		[TestCase("<Update>d__4.MoveNext()")]
		[TestCase("<color=red never closed")]
		[TestCase("<> <")]
		[TestCase("<#12345> <#wide>")]
		[TestCase("ends with <")]
		public void ALessThanThatIsNoTagStays(string message) => Assert.AreEqual(message, FirstLine(message));

		[TestCase("**bold** and *italic* and ***both***", "bold and italic and both")]
		[TestCase("__bold__ and _italic_", "bold and italic")]
		[TestCase("**outer *inner* outer**", "outer inner outer")]
		[TestCase("run `a * b * c` now", "run a * b * c now")]
		[TestCase("## Heading", "Heading")]
		[TestCase("[c:red]red[/c] [s:14]big[/s]", "red big")]
		[TestCase("```json\n{ \"a\": 1 }\n```", "json")]
		[TestCase("```\nx * y * z\n```", "x * y * z")]
		public void MarkdownMarksAreTakenOut(string message, string expected) => Assert.AreEqual(expected, FirstLine(message, true));

		[TestCase("2 * 3 = 6")]
		[TestCase("**never closed")]
		[TestCase("a ` b")]
		[TestCase("**** four")]
		[TestCase("array[c:0] is [s:]")]
		public void MarksThatMarkNothingStay(string message)
		{
			string expected = message.Replace("[c:0]", "");
			Assert.AreEqual(expected, FirstLine(message, true));
		}

		[Test]
		public void MarksInAPlainLineStay() => Assert.AreEqual("**bold** `x` # [c:red]", FirstLine("**bold** `x` # [c:red]"));

		[TestCase("zł", 2, "z")]
		[TestCase("zł", 3, "zł")]
		[TestCase("a€", 3, "a")]
		[TestCase("a\uD83D\uDE00", 4, "a")]
		[TestCase("a\uD83D\uDE00", 5, "a\uD83D\uDE00")]
		public void ACharacterThatDoesNotFitWholeIsLeftOut(string message, int target, string expected) => Assert.AreEqual(expected, FirstLine(message, false, target));

		[TestCase(1)]
		[TestCase(2)]
		[TestCase(3)]
		public void ASourceCutInsideACharacterLosesOnlyThatCharacter(int cut)
		{
			byte[] whole = Encoding.UTF8.GetBytes("ab\uD83D\uDE00");
			var target = new byte[16];

			int written = RowText.WriteFirstLine(whole.AsSpan(0, whole.Length - cut), false, target);

			Assert.AreEqual("ab", Encoding.UTF8.GetString(target, 0, written));
		}

		[Test]
		public void AllLinesKeepTheirBreaks()
		{
			byte[] source = Encoding.UTF8.GetBytes("**one**\n\n<b>two</b>\n```\na * b * c\n```\n_end_");
			var target = new byte[source.Length];

			int written = RowText.WriteAll(source, true, target);

			Assert.AreEqual("one\n\ntwo\n\na * b * c\n\nend", Encoding.UTF8.GetString(target, 0, written));
		}

		[Test]
		public void WritingDoesNotAllocate()
		{
			byte[] source = Encoding.UTF8.GetBytes("\n## **Sword** `landed` on <color=#FF0000>Grunt</color> List<int> żółć [c:red]x[/c]\nsecond");
			var target = new byte[512];
			TestDelegate write = () =>
			{
				RowText.WriteFirstLine(source, true, target);
				RowText.WriteFirstLine(source, false, target);
			};
			write();

			Assert.That(write, Is.Not.AllocatingGCMemory());
		}

		private static string FirstLine(string message, bool markdown = false, int target = 512)
		{
			var buffer = new byte[target];
			return Encoding.UTF8.GetString(buffer, 0, RowText.WriteFirstLine(Encoding.UTF8.GetBytes(message), markdown, buffer));
		}
	}
}
