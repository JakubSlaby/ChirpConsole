using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Generator.Tests
{
	public class CachingTests
	{
		private const string c_Source =
			@"using WhiteSparrow.Shared.Logging.Console;
internal enum Mode { A, B }
[ConsoleOptions] internal class Spawner { [ConsoleOption] public Mode Mode; [ConsoleCommand] public void Run(int a = 1) { } [ConsoleOption] int m_hidden; }
";

		[Test]
		public void AnEditToAnotherFileLeavesEveryStageCached()
		{
			GeneratorRun first = GeneratorRun.Of(c_Source, "UNITY_EDITOR");
			var other = CSharpSyntaxTree.ParseText("internal class Unrelated { }", (CSharpParseOptions)first.Compilation.SyntaxTrees[0].Options, "Other.cs");

			GeneratorRun second = first.Again(first.Compilation.AddSyntaxTrees(other));

			Assert.IsNotNull(second.Table);
			foreach (string stage in new[] { ConsoleGenerator.c_Members, ConsoleGenerator.c_Classes, ConsoleGenerator.c_Entries, ConsoleGenerator.c_Table })
				AssertUnchanged(second, stage);
			AssertOutputsCached(second, 3);
		}

		[Test]
		public void AnEditThatOnlyMovesTheMembersWritesNoNewTable()
		{
			GeneratorRun first = GeneratorRun.Of(c_Source, "UNITY_EDITOR");
			SyntaxTree tree = first.Compilation.SyntaxTrees.Single(t => t.FilePath == GeneratorRun.c_SourceFile);
			var moved = CSharpSyntaxTree.ParseText("\n\n" + c_Source, (CSharpParseOptions)tree.Options, tree.FilePath);

			GeneratorRun second = first.Again(first.Compilation.ReplaceSyntaxTree(tree, moved));

			AssertUnchanged(second, ConsoleGenerator.c_Entries);
			AssertUnchanged(second, ConsoleGenerator.c_Table);
			Assert.AreEqual(first.Errors.Single().Location.GetLineSpan().StartLinePosition.Line + 2, second.Errors.Single().Location.GetLineSpan().StartLinePosition.Line);
		}

		[Test]
		public void AnEditToAMemberWritesANewTable()
		{
			GeneratorRun first = GeneratorRun.Of(c_Source, "UNITY_EDITOR");
			SyntaxTree tree = first.Compilation.SyntaxTrees.Single(t => t.FilePath == GeneratorRun.c_SourceFile);
			var changed = CSharpSyntaxTree.ParseText(c_Source.Replace("a = 1", "a = 2"), (CSharpParseOptions)tree.Options, tree.FilePath);

			GeneratorRun second = first.Again(first.Compilation.ReplaceSyntaxTree(tree, changed));

			Assert.AreNotEqual(first.Table, second.Table);
			Assert.Contains(IncrementalStepRunReason.Modified, Reasons(second, ConsoleGenerator.c_Table).ToList());
		}

		[Test]
		public void DeclaringTheLinkAttributeInAnotherFileWritesANewTable()
		{
			GeneratorRun first = GeneratorRun.Of(c_Source, "UNITY_EDITOR");
			var options = (CSharpParseOptions)first.Compilation.SyntaxTrees[0].Options;
			var other = CSharpSyntaxTree.ParseText("[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]", options, "Other.cs");

			GeneratorRun second = first.Again(first.Compilation.AddSyntaxTrees(other));

			StringAssert.Contains("AlwaysLinkAssembly", first.Table);
			StringAssert.DoesNotContain("AlwaysLinkAssembly", second.Table);
			AssertUnchanged(second, ConsoleGenerator.c_Entries);
		}

		private static void AssertUnchanged(GeneratorRun run, string stage)
		{
			List<IncrementalStepRunReason> reasons = Reasons(run, stage).ToList();
			CollectionAssert.IsNotEmpty(reasons, stage);
			foreach (IncrementalStepRunReason reason in reasons)
				Assert.That(reason, Is.EqualTo(IncrementalStepRunReason.Cached).Or.EqualTo(IncrementalStepRunReason.Unchanged), stage);
		}

		private static void AssertOutputsCached(GeneratorRun run, int count)
		{
			var reasons = run.Driver.GetRunResult().Results.Single().TrackedOutputSteps.SelectMany(s => s.Value).SelectMany(s => s.Outputs).Select(o => o.Reason).ToList();
			CollectionAssert.IsNotEmpty(reasons);
			CollectionAssert.AreEqual(Enumerable.Repeat(IncrementalStepRunReason.Cached, reasons.Count), reasons);
			Assert.LessOrEqual(reasons.Count, count);
		}

		private static IEnumerable<IncrementalStepRunReason> Reasons(GeneratorRun run, string stage) =>
			run.Driver.GetRunResult().Results.Single().TrackedSteps[stage].SelectMany(s => s.Outputs).Select(o => o.Reason);
	}
}
