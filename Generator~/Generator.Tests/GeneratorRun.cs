using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Generator.Tests
{
	/// <summary>
	/// Runs the generator on a source compiled together with the package's own Commands sources, so a table that no longer fits the registry does not
	/// compile here either.
	/// </summary>
	internal sealed class GeneratorRun
	{
		public const string c_SourceFile = "Game.cs";
		public const string c_AssemblyName = "My.Game";

		private static readonly MetadataReference[] s_References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))
			.Split(Path.PathSeparator)
			.Where(p => Path.GetFileName(p).StartsWith("System.", StringComparison.Ordinal) || Path.GetFileName(p) == "netstandard.dll")
			.Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
			.ToArray();

		private GeneratorRun(CSharpCompilation compilation, GeneratorDriver driver)
		{
			Driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out ImmutableArray<Diagnostic> diagnostics);
			Compilation = compilation;
			Output = output;
			Errors = diagnostics;
			Table = Driver.GetRunResult().GeneratedTrees.SingleOrDefault()?.ToString();
		}

		public GeneratorDriver Driver { get; }
		public CSharpCompilation Compilation { get; }
		public Compilation Output { get; }
		public ImmutableArray<Diagnostic> Errors { get; }

		/// <summary>The generated file, or null when there is none.</summary>
		public string Table { get; }

		public static GeneratorRun Of(string source, params string[] symbols)
		{
			// The language version Unity compiles with.
			var options = new CSharpParseOptions(LanguageVersion.CSharp9, preprocessorSymbols: symbols);
			var trees = Directory
				.GetFiles(CommandsFolder(), "*.cs")
				.Concat(Directory.GetFiles(Path.Combine(CommandsFolder(), "Storage"), "*.cs"))
				.Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), options, f))
				.Append(CSharpSyntaxTree.ParseText(UnityStubs.c_Source, options, "UnityStubs.cs"))
				.Append(CSharpSyntaxTree.ParseText(source, options, c_SourceFile));
			var compilation = CSharpCompilation.Create(c_AssemblyName, trees, s_References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
			var driver = CSharpGeneratorDriver.Create(
				new[] { new ConsoleGenerator().AsSourceGenerator() },
				parseOptions: options,
				driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, true)
			);
			return new GeneratorRun(compilation, driver);
		}

		/// <summary>Runs the same driver again on a changed compilation.</summary>
		public GeneratorRun Again(CSharpCompilation compilation) => new GeneratorRun(compilation, Driver);

		/// <summary>Compiles everything and runs the generated startup method; gives the registry by reflection.</summary>
		public LoadedRegistry Load()
		{
			using var stream = new MemoryStream();
			var result = Output.Emit(stream);
			Assert.IsTrue(result.Success, string.Join("\n", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)) + "\n" + Table);
			return new LoadedRegistry(Assembly.Load(stream.ToArray()));
		}

		private static string CommandsFolder([CallerFilePath] string file = null) => Path.Combine(Path.GetDirectoryName(file), "..", "..", "Runtime", "Commands");
	}

	/// <summary>The registry of an assembly compiled in a test.</summary>
	internal sealed class LoadedRegistry
	{
		private readonly Assembly m_assembly;
		private readonly Type m_registry;

		public LoadedRegistry(Assembly assembly)
		{
			m_assembly = assembly;
			m_registry = Type("WhiteSparrow.Shared.Logging.Console.ConsoleRegistry");
			Type("ConsoleTable_My_Game")?.GetMethod("Register", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null);
		}

		public Type Type(string name) => m_assembly.GetType(name);

		public object New(string type) => Activator.CreateInstance(Type(type), true);

		public void Register(object options, string group = null) => m_registry.GetMethod("Register").Invoke(null, new[] { options, group });

		public string[] Names()
		{
			var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Type("WhiteSparrow.Shared.Logging.Console.ConsoleEntry")));
			m_registry.GetMethod("GetEntries").Invoke(null, new object[] { list });
			return list.Cast<object>().Select(e => e.ToString()).OrderBy(n => n, StringComparer.Ordinal).ToArray();
		}

		public dynamic Entry(string name)
		{
			var arguments = new object[] { name, null };
			Assert.IsTrue((bool)m_registry.GetMethod("TryGet").Invoke(null, arguments), name);
			return arguments[1];
		}
	}
}
