using Unity.Scripting.LifecycleManagement;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	internal enum StoredTestMode
	{
		Off,
		Fast,
		VerySlow,
	}

	/// <summary>A stored option of every kind, on an object so that each test has fresh ones.</summary>
	[ConsoleOptions("Chirp Stored")]
	internal sealed class StoredTestOptions
	{
		public const string c_Storage = "chirp-test-memory";

		[ConsoleOption(Storage = c_Storage)]
		[ConsoleRange(0, 100)]
		internal int Number = 5;

		[ConsoleOption(Storage = c_Storage)]
		internal float Real = 0.5f;

		[ConsoleOption(Storage = c_Storage)]
		internal bool Flag;

		[ConsoleOption(Storage = c_Storage)]
		internal string Text = "start";

		[ConsoleOption(Storage = c_Storage)]
		internal StoredTestMode Mode = StoredTestMode.Fast;

		[ConsoleOption(Storage = c_Storage, ApplyAfterSceneLoad = true)]
		internal int Late = 1;

		[ConsoleOption]
		internal int Unstored = 3;
	}

	/// <summary>Stored static options: they keep their entries from one Play session to the next.</summary>
	internal static class StoredTestMembers
	{
		[ConsoleOption("Chirp Stored Static/Set Back", Storage = StoredTestOptions.c_Storage)]
		[NoAutoStaticsCleanup]
		internal static int SetBack = 1;

		[ConsoleOption("Chirp Stored Static/Kept", Storage = StoredTestOptions.c_Storage)]
		[NoAutoStaticsCleanup]
		internal static int Kept = 1;
	}
}
