using System;
using System.Text;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class Utf8TextTests
	{
		private static readonly string[] s_Samples =
		{
			"",
			"plain ASCII, 0123 \t\n",
			"two bytes: żółć ß é",
			"three bytes: € 中文 \uFFFF \u0800",
			"four bytes: \uD83D\uDE00 \uD800\uDC00 \uDBFF\uDFFF",
			"edges: \u007F \u0080 \u07FF",
			"lone high \uD83D, lone low \uDE00, reversed \uDE00\uD83D, at the end \uD83D",
		};

		[TestCaseSource(nameof(s_Samples))]
		public void WritesWhatEncodingUtf8Writes(string sample)
		{
			byte[] expected = Encoding.UTF8.GetBytes(sample);
			var target = new byte[expected.Length + 8];

			int written = Utf8Text.Write(sample.AsSpan(), target, out bool cut);

			Assert.IsFalse(cut);
			Assert.AreEqual(expected, target.AsSpan(0, written).ToArray());
			Assert.AreEqual(expected.Length, Utf8Text.Measure(sample.AsSpan(), int.MaxValue, out bool measuredCut));
			Assert.IsFalse(measuredCut);
		}

		[TestCase("a", 1)]
		[TestCase("ż", 2)]
		[TestCase("€", 3)]
		[TestCase("\uD83D\uDE00", 4)]
		[TestCase("\uD83D", 3)]
		public void StopsBeforeACharacterThatDoesNotFit(string character, int size)
		{
			string sample = "ab" + character + "z";
			for (int limit = 2; limit < 2 + size; limit++)
			{
				var target = new byte[limit];

				int written = Utf8Text.Write(sample.AsSpan(), target, out bool cut);
				int measured = Utf8Text.Measure(sample.AsSpan(), limit, out bool measuredCut);

				Assert.AreEqual(2, written, $"limit {limit}");
				Assert.AreEqual(2, measured, $"limit {limit}");
				Assert.IsTrue(cut);
				Assert.IsTrue(measuredCut);
				Assert.AreEqual((byte)'b', target[1]);
			}
		}

		[Test]
		public void TextThatFitsExactlyIsNotCut()
		{
			var target = new byte[5];

			Assert.AreEqual(5, Utf8Text.Write("ab€".AsSpan(), target, out bool cut));
			Assert.IsFalse(cut);
			Assert.AreEqual(5, Utf8Text.Measure("ab€".AsSpan(), 5, out cut));
			Assert.IsFalse(cut);
		}
	}
}
