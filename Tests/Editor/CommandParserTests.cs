using System.Globalization;
using System.Threading;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class CommandParserTests
	{
		private readonly ConsoleParameter m_Int = new ConsoleParameter("count", ConsoleValueKind.Int);
		private readonly ConsoleParameter m_Float = new ConsoleParameter("speed", ConsoleValueKind.Float);
		private readonly ConsoleParameter m_Bool = new ConsoleParameter("on", ConsoleValueKind.Bool);
		private readonly ConsoleParameter m_String = new ConsoleParameter("text", ConsoleValueKind.String);
		private readonly ConsoleParameter m_Enum = new ConsoleParameter("mode", ConsoleValueKind.Enum, typeof(ConsoleTestMode), new[] { "Off", "Slow", "Fast" }, new long[] { 0, 5, -1 });

		private CultureInfo m_Culture;

		[SetUp]
		public void SetUp() => m_Culture = Thread.CurrentThread.CurrentCulture;

		[TearDown]
		public void TearDown() => Thread.CurrentThread.CurrentCulture = m_Culture;

		[Test]
		public void EveryKindParses()
		{
			Assert.AreEqual(-12, Parse(m_Int, "-12").AsInt);
			Assert.AreEqual(1.5f, Parse(m_Float, "1.5").AsFloat);
			Assert.AreEqual(2000f, Parse(m_Float, "2e3").AsFloat);
			foreach (string yes in new[] { "true", "ON", "1" })
				Assert.IsTrue(Parse(m_Bool, yes).AsBool, yes);
			foreach (string no in new[] { "False", "off", "0" })
				Assert.IsFalse(Parse(m_Bool, no).AsBool, no);
			Assert.AreEqual("a b", Parse(m_String, "a b").AsString);
			Assert.AreEqual(-1, Parse(m_Enum, "fast").AsEnum);
			Assert.AreEqual(5, Parse(m_Enum, "Slow").AsEnum);
		}

		[TestCase("count", "1.5")]
		[TestCase("count", "1,000")]
		[TestCase("count", "3000000000")]
		[TestCase("speed", "1,5")]
		[TestCase("speed", "NaN")]
		[TestCase("speed", "Infinity")]
		[TestCase("speed", "-Infinity")]
		[TestCase("speed", "1e400")]
		[TestCase("speed", "")]
		[TestCase("on", "yes")]
		[TestCase("on", "2")]
		[TestCase("mode", "5")]
		[TestCase("mode", "Medium")]
		public void AWrongArgumentNamesTheParameterAndWhatItTakes(string name, string text)
		{
			ConsoleParameter parameter =
				name == "count" ? m_Int
				: name == "speed" ? m_Float
				: name == "on" ? m_Bool
				: m_Enum;

			Assert.IsFalse(CommandParser.TryParse(parameter, text, out _, out string error), text);

			StringAssert.Contains($"'{name}' takes {CommandParser.Takes(parameter)}", error);
			StringAssert.Contains($"'{text}'", error);
		}

		[Test]
		public void APointIsTheDecimalMarkUnderAGermanCulture()
		{
			Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");

			Assert.AreEqual(1.5f, Parse(m_Float, "1.5").AsFloat);
			Assert.IsFalse(CommandParser.TryParse(m_Float, "1,5", out _, out _));
			var limited = new ConsoleParameter("speed", ConsoleValueKind.Float, min: 0, max: 0.5);
			Assert.AreEqual("a float from 0 to 0.5", CommandParser.Takes(limited));
		}

		[Test]
		public void LimitsAreKept()
		{
			var limited = new ConsoleParameter("speed", ConsoleValueKind.Float, min: 0, max: 0.1);
			var atLeast = new ConsoleParameter("count", ConsoleValueKind.Int, min: 2);

			Assert.AreEqual(0.1f, Parse(limited, "0.1").AsFloat);
			Assert.AreEqual(2, Parse(atLeast, "2").AsInt);
			Assert.IsFalse(CommandParser.TryParse(limited, "0.2", out _, out string error));
			Assert.AreEqual("'speed' takes a float from 0 to 0.1, not '0.2'.", error);
			Assert.IsFalse(CommandParser.TryParse(limited, "-0.01", out _, out _));
			Assert.IsFalse(CommandParser.TryParse(atLeast, "1", out _, out error));
			Assert.AreEqual("'count' takes an int of at least 2, not '1'.", error);
		}

		[Test]
		public void DefaultsAreLeftToTheEntryAndTooFewAndTooManyAreSaid()
		{
			var entry = new ConsoleEntry(
				"Test/Give",
				new[] { m_Int, new ConsoleParameter("speed", ConsoleValueKind.Float, isOptional: true, defaultValue: ConsoleValue.From(2.5f)) },
				(object target, in ConsoleArguments arguments) => $"{arguments[0].AsInt} {arguments[1].AsFloat.ToString(CultureInfo.InvariantCulture)}"
			);

			Assert.IsTrue(CommandParser.TryParseArguments(entry, new[] { "3" }, null, out ConsoleValue[] values, out _, out _));
			Assert.AreEqual("3 2.5", entry.Invoke(values));

			Assert.IsFalse(CommandParser.TryParseArguments(entry, new string[0], null, out _, out ConsoleParameter target, out string error));
			Assert.IsNull(target);
			Assert.AreEqual("'test.give' needs a value for 'count': an int.", error);

			Assert.IsFalse(CommandParser.TryParseArguments(entry, new[] { "1", "2", "3" }, null, out _, out _, out error));
			Assert.AreEqual("'test.give' takes 2 arguments; '3' is too many.", error);
		}

		private static ConsoleValue Parse(ConsoleParameter parameter, string text)
		{
			Assert.IsTrue(CommandParser.TryParse(parameter, text, out ConsoleValue value, out string error), error);
			return value;
		}
	}
}
