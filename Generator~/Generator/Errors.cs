using System.Linq;
using Microsoft.CodeAnalysis;

namespace WhiteSparrow.Shared.Logging.Console.Generator
{
	/// <summary>The compile errors, which the package's README lists.</summary>
	internal static class Errors
	{
		public const string c_NotReachable = "CHC001";
		public const string c_UnsupportedType = "CHC002";
		public const string c_NoOptionsObject = "CHC003";
		public const string c_BadOptionsClass = "CHC004";
		public const string c_NameTaken = "CHC005";
		public const string c_BadHotkey = "CHC006";
		public const string c_BadStorage = "CHC007";
		public const string c_BadMethod = "CHC008";

		private static readonly DiagnosticDescriptor[] s_All =
		{
			Make(c_NotReachable, "The console cannot reach the member", "'{0}' must be internal or public for the console to reach '{1}'"),
			Make(c_UnsupportedType, "The console does not support the type", "'{0}': {1}"),
			Make(c_NoOptionsObject, "An instance member needs an options class", "'{0}' is not static. Make it static, or mark its class with [ConsoleOptions] and register an object of it."),
			Make(c_BadOptionsClass, "The class cannot be an options class", "'{0}' cannot have [ConsoleOptions] because it is {1}"),
			Make(c_NameTaken, "Two console entries have one name", "'{0}' has the same typed name as '{1}': '{2}'. Give one of them another path."),
			Make(c_BadHotkey, "The member cannot have a hotkey", "'{0}' cannot have a hotkey: {1}"),
			Make(c_BadStorage, "The option cannot be stored", "'{0}' cannot have a storage because it cannot be set from the console"),
			Make(c_BadMethod, "The member cannot be a console entry", "'{0}' cannot be a console entry because it {1}"),
		};

		public static Diagnostic ToDiagnostic(ErrorModel error)
		{
			DiagnosticDescriptor descriptor = s_All.First(d => d.Id == error.Id);
			return Diagnostic.Create(descriptor, error.Location?.ToLocation() ?? Location.None, error.Arguments.Cast<object>().ToArray());
		}

		private static DiagnosticDescriptor Make(string id, string title, string message) => new DiagnosticDescriptor(id, title, message, "ChirpConsole", DiagnosticSeverity.Error, true);
	}
}
