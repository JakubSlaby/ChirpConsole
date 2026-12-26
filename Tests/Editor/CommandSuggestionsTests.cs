using System.Linq;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>Suggestions over a registry of entries made here.</summary>
	public class CommandSuggestionsTests
	{
		private CommandSuggestions m_Suggestions;

		[SetUp]
		public void SetUp()
		{
			ConsoleRegistry.Reset();
			m_Suggestions = new CommandSuggestions();
			foreach (string path in new[] { "Cheat", "Player/Heal", "Health/Kill", "Heal", "Other" })
				Add(path);
		}

		[TearDown]
		public void TearDown() => ConsoleRegistry.Reset();

		[Test]
		public void NamesThatStartWithTheTextComeFirstThenPartsThenTheRest()
		{
			CollectionAssert.AreEqual(new[] { "/heal", "/health.kill", "/player.heal", "/cheat" }, Texts("/HEA"));
			Assert.AreEqual("/heal ", m_Suggestions.Items[0].Line);
			Assert.IsNull(m_Suggestions.Header);
		}

		[Test]
		public void ASlashAloneSuggestsEveryNameAndNoSlashNone()
		{
			for (int i = 0; i < 10; i++)
				Add($"Many/Entry {i}");

			Assert.AreEqual(15, Texts("/").Length);
			Assert.AreEqual("/cheat", m_Suggestions.Items[0].Text);
			CollectionAssert.IsEmpty(Texts("heal"));
			CollectionAssert.IsEmpty(Texts("heal "));
			Assert.IsNull(m_Suggestions.Header);
		}

		[Test]
		public void AnEmptyLineAndAnUnknownNameSuggestNothing()
		{
			CollectionAssert.IsEmpty(Texts(""));
			CollectionAssert.IsEmpty(Texts("/nothing like it"));
			Assert.IsNull(m_Suggestions.Header);
		}

		[Test]
		public void ACompleteNameShowsTheSignatureAndTheValuesOfTheArgument()
		{
			ConsoleRegistry.Add(
				new ConsoleEntry(
					"Set",
					new[]
					{
						new ConsoleParameter("mode", ConsoleValueKind.Enum, typeof(ConsoleTestMode), new[] { "Off", "Slow", "Fast" }, new long[] { 0, 5, -1 }),
						new ConsoleParameter("on", ConsoleValueKind.Bool, isOptional: true, defaultValue: ConsoleValue.From(true)),
					},
					(object target, in ConsoleArguments arguments) => null
				)
			);

			CollectionAssert.AreEqual(new[] { "Off", "Slow", "Fast" }, Texts("/set "));
			Assert.AreEqual("/set <mode: ConsoleTestMode> <on: bool = true>", m_Suggestions.Header);
			Assert.AreEqual("/set", m_Suggestions.HeaderStart);
			Assert.AreEqual("<mode: ConsoleTestMode>", m_Suggestions.HeaderCurrent);
			Assert.AreEqual("<on: bool = true>", m_Suggestions.HeaderEnd);
			CollectionAssert.AreEqual(new[] { "Slow", "Fast" }, Texts("/set s"), "the start before the middle");
			Assert.AreEqual("/set Slow ", m_Suggestions.Items[0].Line);

			CollectionAssert.AreEqual(new[] { "true", "false" }, Texts("/set Off "));
			CollectionAssert.AreEqual(new[] { "false" }, Texts("/set Off f"));
			Assert.AreEqual("/set Off false ", m_Suggestions.Items[0].Line);

			CollectionAssert.IsEmpty(Texts("/set Off false "), "nothing is left to type");
			Assert.IsNotNull(m_Suggestions.Header);
			Assert.IsFalse(m_Suggestions.AsksForTarget);
		}

		[Test]
		public void AnOptionSuggestsItsValuesAndAReadOnlyOneNothing()
		{
			ConsoleRegistry.Add(new ConsoleEntry("Flag", new ConsoleParameter("Flag", ConsoleValueKind.Bool), _ => ConsoleValue.From(true), (object _, in ConsoleValue __) => { }));
			ConsoleRegistry.Add(new ConsoleEntry("Fixed", new ConsoleParameter("Fixed", ConsoleValueKind.Bool), _ => ConsoleValue.From(true), null));

			CollectionAssert.AreEqual(new[] { "true", "false" }, Texts("/flag "));
			Assert.AreEqual("/flag <value: bool>", m_Suggestions.Header);
			CollectionAssert.IsEmpty(Texts("/fixed "));
			Assert.AreEqual("/fixed (read only)", m_Suggestions.Header);
		}

		private static void Add(string path) => ConsoleRegistry.Add(new ConsoleEntry(path, new ConsoleParameter[0], (object target, in ConsoleArguments arguments) => null));

		private string[] Texts(string line)
		{
			m_Suggestions.Update(line);
			return m_Suggestions.Items.Select(item => item.Text).ToArray();
		}
	}
}
