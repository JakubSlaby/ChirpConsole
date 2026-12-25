using System;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>How the figures are written, and when a graph changes its height.</summary>
	public class PerformanceTextTests
	{
		private static string Written(Func<FigureText, FigureText> write) => write(new FigureText()).Text.ToString();

		[TestCase(0L, "0")]
		[TestCase(999L, "999")]
		[TestCase(1204L, "1,204")]
		[TestCase(1000000L, "1,000,000")]
		[TestCase(-1L, "n/a")]
		public void AWholeNumber(long value, string expected) => Assert.AreEqual(expected, Written(text => text.Whole(value)));

		[TestCase(8.47, "8.5 ms")]
		[TestCase(1234.04, "1,234.0 ms")]
		[TestCase(0.0, "0.0 ms")]
		[TestCase(-1.0, "n/a")]
		[TestCase(double.NaN, "n/a")]
		public void ATime(double value, string expected) => Assert.AreEqual(expected, Written(text => text.Tenths(value, " ms")));

		[TestCase(0L, "0 B")]
		[TestCase(1023L, "1,023 B")]
		[TestCase(1229L, "1.2 KB")]
		[TestCase(-1L, "n/a")]
		public void ABytesFigure(long value, string expected) => Assert.AreEqual(expected, Written(text => text.Bytes(value)));

		[Test]
		public void MegabytesAndRoundedAndAddedOn()
		{
			Assert.AreEqual("1,204 MB", Written(text => text.Megabytes(1204L << 20)));
			Assert.AreEqual("117", Written(text => text.Rounded(116.6)));
			Assert.AreEqual("n/a", Written(text => text.Rounded(-1)));
			Assert.AreEqual("log 3", Written(text => text.Add("log ").Whole(3)));
		}

		[Test]
		public void WhatDoesNotFitIsLeftOut()
		{
			string long_ = new string('x', FigureText.c_Capacity + 10);

			Assert.AreEqual(FigureText.c_Capacity, Written(text => text.Add(long_)).Length);
		}

		[Test]
		public void AGraphGoesUpAtOnceAndDownOnlyWellUnderTheLevelBelow()
		{
			float[] levels = { 1, 2, 4, 8 };

			Assert.AreEqual(2, GraphElement.NextLevel(levels, 0, 3));
			Assert.AreEqual(3, GraphElement.NextLevel(levels, 0, 100), "the last one holds anything");
			Assert.AreEqual(2, GraphElement.NextLevel(levels, 2, 1.9f), "just under the level below");
			Assert.AreEqual(1, GraphElement.NextLevel(levels, 2, 1.7f));
			Assert.AreEqual(0, GraphElement.NextLevel(levels, 3, 0));
		}

		[Test]
		public void TheTextOfTheStoreInUseGrowsAndStopsAtTheRing()
		{
			var store = new LogStore(8, 64, 16);
			Assert.AreEqual(0, store.TextBytesInUse);
			store.Append(LogLevel.Log, 0, 1, "0123456789".AsSpan(), default);
			Assert.AreEqual(10, store.TextBytesInUse);

			for (int i = 0; i < 100; i++)
				store.Append(LogLevel.Log, 0, 1, ("line " + i + " abcdefgh").AsSpan(), default);

			Assert.LessOrEqual(store.TextBytesInUse, store.TextCapacity);
			Assert.Greater(store.TextBytesInUse, store.TextCapacity / 2);
			store.Clear();
			Assert.AreEqual(0, store.TextBytesInUse);
		}
	}
}
