using System;
using System.Globalization;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class ConsoleValueTests
	{
		[Test]
		public void EachKindGivesBackWhatWentIn()
		{
			Assert.AreEqual(int.MinValue, ConsoleValue.From(int.MinValue).AsInt);
			Assert.AreEqual(-0.1f, ConsoleValue.From(-0.1f).AsFloat);
			Assert.IsTrue(ConsoleValue.From(true).AsBool);
			Assert.AreEqual("x", ConsoleValue.From("x").AsString);
			Assert.IsNull(ConsoleValue.From((string)null).AsString);
			Assert.AreEqual(long.MinValue, ConsoleValue.FromEnum(long.MinValue).AsEnum);
			Assert.AreSame(Texture2D.whiteTexture, ConsoleValue.From(Texture2D.whiteTexture).AsObject);
		}

		[Test]
		public void ReadingAnotherKindThrows()
		{
			Assert.Throws<InvalidOperationException>(() => _ = ConsoleValue.From(1).AsFloat);
			Assert.Throws<InvalidOperationException>(() => _ = ConsoleValue.From(1).AsString);
			Assert.Throws<InvalidOperationException>(() => _ = default(ConsoleValue).AsInt);
		}

		[Test]
		public void ValuesAreEqualByKindAndContent()
		{
			Assert.AreEqual(ConsoleValue.From(new string('a', 2)), ConsoleValue.From("aa"));
			Assert.AreNotEqual(ConsoleValue.From(1), ConsoleValue.FromEnum(1));
			Assert.AreNotEqual(ConsoleValue.From(1), ConsoleValue.From(2));
		}

		[Test]
		public void TextHasAPointInEveryLanguage()
		{
			CultureInfo before = Thread.CurrentThread.CurrentCulture;
			Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
			try
			{
				Assert.AreEqual("1.5", ConsoleValue.From(1.5f).ToString());
				Assert.AreEqual("0.1", ConsoleValue.From(0.1f).ToString());
				Assert.AreEqual("1.5", ConsoleEntry.ResultText(1.5f));
			}
			finally
			{
				Thread.CurrentThread.CurrentCulture = before;
			}

			Assert.AreEqual("true", ConsoleValue.From(true).ToString());
			Assert.AreEqual("none", ConsoleValue.From((UnityEngine.Object)null).ToString());
			Assert.AreEqual("null", ConsoleEntry.ResultText<string>(null));
		}
	}
}
