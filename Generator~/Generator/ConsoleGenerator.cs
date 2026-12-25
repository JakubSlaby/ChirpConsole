using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace WhiteSparrow.Shared.Logging.Console.Generator
{
	/// <summary>
	/// Finds the members of one assembly marked <c>[ConsoleCommand]</c> or <c>[ConsoleOption]</c> and writes the table that adds them to the registry.
	/// Unity runs it on the Commands assembly and on every assembly that references it.
	/// </summary>
	[Generator(LanguageNames.CSharp)]
	public sealed class ConsoleGenerator : IIncrementalGenerator
	{
		// The names of the stages, for the caching test.
		internal const string c_Members = "Members";
		internal const string c_Entries = "Entries";
		internal const string c_Classes = "Classes";
		internal const string c_Table = "Table";

		private const string c_CommandAttribute = "WhiteSparrow.Shared.Logging.Console.ConsoleCommandAttribute";
		private const string c_OptionAttribute = "WhiteSparrow.Shared.Logging.Console.ConsoleOptionAttribute";
		private const string c_AlwaysLinkAttribute = "UnityEngine.Scripting.AlwaysLinkAssemblyAttribute";

		public void Initialize(IncrementalGeneratorInitializationContext context)
		{
			var commands = context.SyntaxProvider.ForAttributeWithMetadataName(c_CommandAttribute, static (_, _) => true, MemberReader.ReadCommand).Collect();
			var options = context.SyntaxProvider.ForAttributeWithMetadataName(c_OptionAttribute, static (_, _) => true, MemberReader.ReadOption).Collect();
			var classes = context
				.SyntaxProvider.ForAttributeWithMetadataName(MemberReader.c_OptionsAttribute, static (_, _) => true, MemberReader.ReadClass)
				.Collect()
				.Select(static (results, _) => new EquatableArray<ClassResult>(results))
				.WithTrackingName(c_Classes);
			var members = commands.Combine(options).Select(static (pair, _) => new EquatableArray<MemberResult>(InOrder(pair.Left, pair.Right))).WithTrackingName(c_Members);

			// The errors know their lines, which move with every edit above them. The entries do not, so such an edit writes no new table.
			context.RegisterSourceOutput(members, static (output, results) => Report(output, results.SelectMany(r => r.Errors).Concat(FindTakenNames(results))));
			context.RegisterSourceOutput(classes, static (output, results) => Report(output, results.SelectMany(r => r.Errors)));

			var entries = members.Select(static (results, _) => new EquatableArray<EntryModel>(results.Where(r => r.Entry != null).Select(r => r.Entry!))).WithTrackingName(c_Entries);
			var tables = classes.Select(static (results, _) => new EquatableArray<ClassModel>(results.Where(r => r.Class != null).Select(r => r.Class!)));
			var assembly = context.CompilationProvider.Select(static (compilation, _) => compilation.AssemblyName ?? "Assembly");
			// Only the answer goes on, so that an edit elsewhere writes no new table.
			var isLinked = context.CompilationProvider.Select(static (compilation, _) => IsAlwaysLinked(compilation));

			var table = entries.Combine(tables).Combine(assembly).Combine(isLinked).WithTrackingName(c_Table);
			context.RegisterSourceOutput(
				table,
				static (output, source) =>
				{
					(((EquatableArray<EntryModel> entries, EquatableArray<ClassModel> classes), string assembly), bool isLinked) = source;
					if (entries.Count == 0 && classes.Count == 0)
						return;

					output.AddSource("ConsoleTable.g.cs", SourceText.From(TableWriter.Write(assembly, classes.ToList(), entries.ToList(), !isLinked), Encoding.UTF8));
				}
			);
		}

		// The attribute may be there once only, so a second one would not compile.
		private static bool IsAlwaysLinked(Compilation compilation) =>
			compilation.Assembly.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == c_AlwaysLinkAttribute);

		private static IEnumerable<MemberResult> InOrder(ImmutableArray<MemberResult> commands, ImmutableArray<MemberResult> options) =>
			commands.Concat(options).OrderBy(r => r.Location?.File, System.StringComparer.Ordinal).ThenBy(r => r.Location?.Span.Start ?? 0);

		private static IEnumerable<ErrorModel> FindTakenNames(IEnumerable<MemberResult> results)
		{
			var first = new Dictionary<string, MemberResult>();
			foreach (MemberResult result in results)
			{
				if (result.Entry == null)
					continue;

				string typedName = ConsoleNames.ToTypedName(result.Entry.Path);
				if (first.TryGetValue(typedName, out MemberResult? taken))
					yield return new ErrorModel(Errors.c_NameTaken, result.Location, new EquatableArray<string>(new[] { result.Member, taken.Member, typedName }));
				else
					first.Add(typedName, result);
			}
		}

		private static void Report(SourceProductionContext output, IEnumerable<ErrorModel> errors)
		{
			foreach (ErrorModel error in errors)
				output.ReportDiagnostic(Errors.ToDiagnostic(error));
		}
	}
}
