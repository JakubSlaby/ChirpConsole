using System.Linq;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Generator.Tests
{
	public class ErrorTests
	{
		// Every case is on line 4, which is what the error must point at; the attribute is on the line before it.
		private const string c_Before = "using UnityEngine; using WhiteSparrow.Shared.Logging.Console;\n";

		[TestCase("CHC001", "static class C {\n[ConsoleCommand]\nstatic void Run() { } }")]
		[TestCase("CHC001", "class O { static class C {\n[ConsoleOption]\ninternal static int X; } }")]
		[TestCase("CHC001", "static class C {\n[ConsoleOption]\ninternal static int X { private get; set; } }")]
		[TestCase("CHC001", "static class C {\n[ConsoleOption]\ninternal static int X { set { } } }")]
		[TestCase("CHC001", "class O {\n[ConsoleOptions]\nclass C { } }")]
		[TestCase("CHC002", "static class C {\n[ConsoleOption]\ninternal static Vector3 X; }")]
		[TestCase("CHC002", "static class C {\n[ConsoleOption]\ninternal static double X; }")]
		[TestCase("CHC002", "static class C {\n[ConsoleOption]\ninternal static int? X; }")]
		[TestCase("CHC002", "static class C {\n[ConsoleOption]\ninternal static GameObject X; }")]
		[TestCase("CHC002", "static class C {\n[ConsoleCommand]\ninternal static void Run(Transform t) { } }")]
		[TestCase("CHC002", "static class C {\n[ConsoleCommand]\ninternal static System.Span<int> Run() => default; }")]
		[TestCase("CHC002", "static class C {\n[ConsoleOption, ConsoleRange(0, 1)]\ninternal static bool X; }")]
		[TestCase("CHC003", "class C {\n[ConsoleCommand]\ninternal void Run() { } }")]
		[TestCase("CHC003", "class C : MonoBehaviour {\n[ConsoleOption]\ninternal int X; }")]
		[TestCase("CHC004", "\n[ConsoleOptions]\nclass C : MonoBehaviour { [ConsoleOption] internal int X; }")]
		[TestCase("CHC004", "\n[ConsoleOptions]\nstatic class C { }")]
		[TestCase("CHC004", "\n[ConsoleOptions]\nabstract class C { }")]
		[TestCase("CHC004", "\n[ConsoleOptions]\nclass C<T> { }")]
		[TestCase("CHC005", "static class C { [ConsoleOption(\"A/Same Name\")] internal static int X;\n[ConsoleCommand(\"a/same-name\")]\ninternal static void Run() { } }")]
		[TestCase("CHC005", "static class C { [ConsoleCommand] internal static void Run() { }\n[ConsoleCommand]\ninternal static void Run(int x) { } }")]
		[TestCase("CHC006", "static class C {\n[ConsoleCommand(Hotkey = \"K\")]\ninternal static void Run(int a = 1, GameObject b) { } }")]
		[TestCase("CHC006", "static class C {\n[ConsoleOption(Hotkey = \"K\")]\ninternal static int X; }")]
		[TestCase("CHC006", "static class C {\n[ConsoleOption(Hotkey = \"K\")]\ninternal static bool X => true; }")]
		[TestCase("CHC007", "static class C {\n[ConsoleOption(Storage = \"s\")]\ninternal static readonly int X; }")]
		[TestCase("CHC008", "static class C {\n[ConsoleCommand]\ninternal static void Run(ref int x) { } }")]
		[TestCase("CHC008", "static class C {\n[ConsoleCommand]\ninternal static void Run(out int x) => x = 1; }")]
		[TestCase("CHC008", "static class C {\n[ConsoleCommand]\ninternal static void Run(params int[] x) { } }")]
		[TestCase("CHC008", "static class C {\n[ConsoleCommand]\ninternal static void Run<T>() { } }")]
		[TestCase("CHC008", "static class C<T> {\n[ConsoleCommand]\ninternal static void Run() { } }")]
		[TestCase("CHC008", "static class C { internal static int X {\n[ConsoleCommand]\nget => 1; } }")]
		public void AMistakeIsReportedOnItsLine(string id, string source)
		{
			GeneratorRun run = GeneratorRun.Of(c_Before + source, "UNITY_EDITOR");

			Assert.AreEqual(1, run.Errors.Length, string.Join("\n", run.Errors));
			Diagnostic error = run.Errors[0];
			Assert.AreEqual(id, error.Id);
			Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
			Assert.AreEqual(GeneratorRun.c_SourceFile, error.Location.GetLineSpan().Path);
			Assert.AreEqual(4, error.Location.GetLineSpan().StartLinePosition.Line + 1);
			TestContext.WriteLine(error.GetMessage());
		}

		[Test]
		public void AMistakeLeavesTheOtherEntries()
		{
			GeneratorRun run = GeneratorRun.Of(c_Before + "static class C { [ConsoleOption] static int X; [ConsoleOption] internal static int Y; }", "UNITY_EDITOR");
			Assert.AreEqual(1, run.Errors.Length);
			CollectionAssert.AreEqual(new[] { "c.y" }, run.Load().Names());
		}

		[Test]
		public void ATypeTheCompilerDoesNotKnowIsLeftToTheCompiler() =>
			CollectionAssert.IsEmpty(GeneratorRun.Of(c_Before + "static class C { [ConsoleOption] internal static Nothing X; }", "UNITY_EDITOR").Errors);
	}
}
