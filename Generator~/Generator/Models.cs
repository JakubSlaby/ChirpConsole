using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace WhiteSparrow.Shared.Logging.Console.Generator
{
	// What passes between the generator's stages. Nothing here may hold a symbol, a syntax node or a Location: they are new after every edit.

	/// <summary>A command's parameter or an option's value. <paramref name="Default"/> is the C# of its default, or null.</summary>
	internal sealed record ParameterModel(string Name, string Kind, string? Type, EquatableArray<string> EnumNames, EquatableArray<long> EnumValues, string? Min, string? Max, string? Default);

	/// <summary>A marked member that can become an entry.</summary>
	/// <param name="Path">The whole path, the class's group included.</param>
	/// <param name="OptionsClass">The options class of an instance member, or null for a static one.</param>
	/// <param name="LocalPath">The path without that class's group.</param>
	/// <param name="Access">The C# that names the member, on <c>target</c> for an instance member.</param>
	/// <param name="Value">An option's value; null for a command.</param>
	internal sealed record EntryModel(
		string Path,
		string LocalPath,
		string? OptionsClass,
		string Access,
		EquatableArray<ParameterModel> Parameters,
		ParameterModel? Value,
		bool HasResult,
		bool CanSet,
		string? Description,
		string? Hotkey,
		string? Storage,
		bool ApplyAfterSceneLoad,
		bool Release
	);

	/// <summary>A class with <c>[ConsoleOptions]</c>.</summary>
	internal sealed record ClassModel(string Type, string Group);

	/// <summary>A place in a source file.</summary>
	internal sealed record LocationModel(string File, TextSpan Span, LinePositionSpan Lines)
	{
		public static LocationModel? From(Location? location) =>
			location?.SourceTree == null ? null : new LocationModel(location.SourceTree.FilePath, location.SourceSpan, location.GetLineSpan().Span);

		public Location ToLocation() => Location.Create(File, Span, Lines);
	}

	/// <summary>One error, by its id.</summary>
	internal sealed record ErrorModel(string Id, LocationModel? Location, EquatableArray<string> Arguments);

	/// <summary>What came of one marked member: an entry, or the reasons why not.</summary>
	/// <param name="Member">The member as an error names it.</param>
	internal sealed record MemberResult(EntryModel? Entry, string Member, LocationModel? Location, EquatableArray<ErrorModel> Errors);

	/// <summary>What came of one class with <c>[ConsoleOptions]</c>.</summary>
	internal sealed record ClassResult(ClassModel? Class, EquatableArray<ErrorModel> Errors);
}
