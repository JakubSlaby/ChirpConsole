using System.Globalization;
using Unity.Scripting.LifecycleManagement;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>Commands that need a scene object, and an option to type. While the package is in <c>testables</c> they are in the project's console.</summary>
	internal static partial class ConsoleTargetCommands
	{
		[ConsoleOption("Chirp Tests/Play Value")]
		[AutoStaticsCleanup]
		internal static int PlayValue { get; set; }

		[ConsoleCommand("Chirp Tests/Poke", Description = "Says which target it was given.")]
		internal static string Poke(ConsoleTestTarget target) => "poked " + target.Id.ToString(CultureInfo.InvariantCulture);

		[ConsoleCommand("Chirp Tests/Give")]
		internal static string Give(ConsoleTestTarget target, int amount) => string.Format(CultureInfo.InvariantCulture, "{0} got {1}", target.Id, amount);
	}
}
