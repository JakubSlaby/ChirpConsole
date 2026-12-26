using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>Lines run against the table the generator wrote for this assembly.</summary>
	public class CommandRunnerTests
	{
		[SetUp]
		public void SetUp()
		{
			ConsoleRegistry.Reset();
			ConsoleTable_WhiteSparrow_Logging_Console_Tests_Editor.Register();
			ConsoleTestMembers.Reset();
		}

		[TearDown]
		public void TearDown() => ConsoleRegistry.Reset();

		[Test]
		public void AnOptionAloneIsReadAndWithAValueIsSet()
		{
			ConsoleTestMembers.Count = 3;
			Assert.AreEqual("Count = 3", Done("chirp-tests.count"));

			Assert.AreEqual("Count = 7", Done("CHIRP-TESTS.COUNT 7"));
			Assert.AreEqual(7, ConsoleTestMembers.Count);
			Assert.AreEqual("Mode = Slow", Done("chirp-tests.mode slow"));
		}

		[Test]
		public void AValueThatDoesNotFitChangesNothing()
		{
			ConsoleTestMembers.Count = 3;

			StringAssert.Contains("from 0 to 100", Failed("chirp-tests.count 101"));
			StringAssert.Contains("can only be read", Failed("chirp-tests.fixed 1"));
			StringAssert.Contains("too many", Failed("chirp-tests.count 1 2"));
			StringAssert.Contains("quote", Failed("chirp-tests.text \"a"));

			Assert.AreEqual(3, ConsoleTestMembers.Count);
		}

		[Test]
		public void ValuesGivenWithoutALineAreCheckedToo()
		{
			Assert.IsTrue(ConsoleRegistry.TryGet("chirp-tests.count", out ConsoleEntry count));

			Assert.AreEqual(CommandStatus.Failed, CommandRunner.Run(count, ConsoleValue.From(101)).Status);
			Assert.AreEqual(CommandStatus.Failed, CommandRunner.Run(count, ConsoleValue.From(1f)).Status);
			Assert.AreEqual("Count = 9", CommandRunner.Run(count, ConsoleValue.From(9)).Text);
		}

		[Test]
		public void StaticCommandsAndThoseOfAnOptionsObjectRun()
		{
			Assert.AreEqual("2.5", Done("chirp-tests.half 5"));
			Assert.AreEqual("1 1.5 True x y Fast none", Done("chirp-tests.describe 1"));
			Assert.AreEqual("2 0.5 False a b Off none", Done("chirp-tests.describe 2 0.5 off \"a b\" off"));

			var options = new ConsoleTestObjectOptions();
			ConsoleRegistry.Register(options, "Run");
			Assert.AreEqual("15", Done("run.add-to 5"));
			Assert.AreEqual(15, options.Amount);
		}

		[Test]
		public void TheNameMayStartWithOneSlashAndASlashAloneIsNothing()
		{
			ConsoleTestMembers.Count = 3;
			Assert.AreEqual("Count = 7", Done("/chirp-tests.count 7"));
			Assert.AreEqual("2.5", Done("  /chirp-tests.half 5"));
			StringAssert.Contains("nothing to run", Failed("/"));
			StringAssert.Contains("There is no command '/chirp-tests.count'", Failed("//chirp-tests.count"));
			StringAssert.Contains("an int", Failed("/chirp-tests.count /5"), "only the name's slash is left out");
		}

		[Test]
		public void AnEntryIsDescribedAsItIsTyped()
		{
			Assert.IsTrue(ConsoleRegistry.TryGet("chirp-tests.count", out ConsoleEntry count));
			Assert.AreEqual("/chirp-tests.count 9", CommandRunner.Describe(count, ConsoleValue.From(9)));
		}

		[Test]
		public void AnUnknownNameSuggestsTheNearest()
		{
			Assert.AreEqual("There is no command 'chirp-tests.cuont'. Did you mean 'chirp-tests.count'?", Failed("chirp-tests.cuont 1"));
			Assert.AreEqual("There is no command 'zzz'.", Failed("zzz"));
		}

		[Test]
		public void ACommandThatThrowsIsLoggedOnceAndTheRunnerStillWorks()
		{
			int logged = 0;
			Application.LogCallback count = (message, _, type) => logged += type == LogType.Exception && message.Contains("thrown on purpose") ? 1 : 0;
			Application.logMessageReceived += count;
			try
			{
				LogAssert.Expect(LogType.Exception, new Regex("thrown on purpose"));
				CommandResult result = CommandRunner.Run("chirp-tests.throw");

				Assert.AreEqual(CommandStatus.Threw, result.Status);
				Assert.AreEqual("'chirp-tests.throw' threw NotSupportedException.", result.Text);
				Assert.AreEqual(1, logged);
				Assert.AreEqual("2", Done("chirp-tests.half 4"));
			}
			finally
			{
				Application.logMessageReceived -= count;
			}
		}

		private static string Done(string line)
		{
			CommandResult result = CommandRunner.Run(line);
			Assert.AreEqual(CommandStatus.Done, result.Status, result.Text);
			return result.Text;
		}

		private static string Failed(string line)
		{
			CommandResult result = CommandRunner.Run(line);
			Assert.AreEqual(CommandStatus.Failed, result.Status, result.Text);
			return result.Text;
		}
	}
}
