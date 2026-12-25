using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class CommandTokenizerTests
	{
		[Test]
		public void SpacesSplitAndExtraOnesAreNothing() => CollectionAssert.AreEqual(new[] { "name", "1", "2" }, Split("  name   1\t2  "));

		[Test]
		public void QuotesHoldAnArgumentWithSpaces()
		{
			CollectionAssert.AreEqual(new[] { "kill", "Enemies/Grunt (3)", "5" }, Split("kill \"Enemies/Grunt (3)\" 5"));
			CollectionAssert.AreEqual(new[] { "say", "" }, Split("say \"\""), "two quotes are an argument with no text");
			CollectionAssert.AreEqual(new[] { "say", "a b" }, Split("say a\" \"b"));
		}

		[Test]
		public void AnEscapedQuoteIsAQuoteAndOtherBackslashesAreText()
		{
			CollectionAssert.AreEqual(new[] { "say", "a \"b\" c" }, Split("say \"a \\\"b\\\" c\""));
			CollectionAssert.AreEqual(new[] { "say", "a\\b" }, Split("say a\\b"));
		}

		[Test]
		public void AnOpenQuoteIsSaidAndItsTextKept()
		{
			var tokens = new List<CommandToken>();
			Assert.IsFalse(CommandTokenizer.Split("say \"a b ", tokens));
			Assert.AreEqual("a b ", tokens[1].Text);
			Assert.AreEqual(4, tokens[1].Start);
			Assert.IsTrue(tokens[1].IsUnclosed);
		}

		[TestCase("")]
		[TestCase("   ")]
		[TestCase(null)]
		public void AnEmptyLineHasNoParts(string line) => CollectionAssert.IsEmpty(Split(line));

		[TestCase("Grunt")]
		[TestCase("Grunt (3)")]
		[TestCase("a \"b\"")]
		[TestCase("")]
		public void WhatIsQuotedComesBackAsItWas(string text) => CollectionAssert.AreEqual(new[] { text }, Split(CommandTokenizer.Quote(text)));

		private static string[] Split(string line)
		{
			var tokens = new List<CommandToken>();
			Assert.IsTrue(CommandTokenizer.Split(line, tokens));
			return tokens.Select(token => token.Text).ToArray();
		}
	}
}
