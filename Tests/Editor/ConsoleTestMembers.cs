using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	internal enum ConsoleTestMode
	{
		Off,
		Slow = 5,
		Fast = -1,
	}

	/// <summary>One static member of each kind, marked for real. While the package is in <c>testables</c> they are also in the console of the project.</summary>
	[ConsoleOptions("Chirp Tests")]
	internal sealed partial class ConsoleTestMembers
	{
		[ConsoleOption(Description = "Counts."), ConsoleRange(0, 100)]
		[AutoStaticsCleanup]
		internal static int Count { get; set; }

		[ConsoleOption, ConsoleRange(0, 0.1)]
		[AutoStaticsCleanup]
		internal static float s_Speed;

		[ConsoleOption(Hotkey = "Ctrl+F9")]
		[AutoStaticsCleanup]
		internal static bool IsOn { get; set; }

		[ConsoleOption]
		[AutoStaticsCleanup]
		internal static string Text { get; set; }

		[ConsoleOption]
		[AutoStaticsCleanup]
		internal static ConsoleTestMode Mode { get; set; }

		[ConsoleOption(Release = true)]
		internal static readonly int Fixed = 23;

		[ConsoleCommand]
		internal static void Reset()
		{
			Count = 0;
			s_Speed = 0;
			IsOn = false;
			Text = null;
			Mode = ConsoleTestMode.Off;
		}

		[ConsoleCommand("Chirp Tests/Describe")]
		internal static string Describe(int a, float b = 1.5f, bool c = true, string d = "x y", ConsoleTestMode e = ConsoleTestMode.Fast, GameObject f = null) =>
			FormattableString.Invariant($"{a} {b} {c} {d} {e} {(f == null ? "none" : f.name)}");

		[ConsoleCommand]
		internal static float Half(float value) => value / 2;

		[ConsoleCommand]
		internal static void Throw() => throw new NotSupportedException("thrown on purpose");
	}

	/// <summary>An options object.</summary>
	[ConsoleOptions]
	internal sealed class ConsoleTestObjectOptions
	{
		[ConsoleOption]
		public int Amount { get; set; } = 10;

		[ConsoleCommand]
		public int AddTo(int more) => Amount += more;
	}

	/// <summary>An options class that has nothing marked, as one with development entries only has in a release build.</summary>
	[ConsoleOptions]
	internal sealed class ConsoleTestEmptyOptions { }
}
