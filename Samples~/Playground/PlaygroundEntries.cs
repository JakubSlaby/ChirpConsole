using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console.Samples
{
	/// <summary>How hard the game is, to show an enum option.</summary>
	internal enum Difficulty
	{
		Easy,
		Normal,
		VeryHard,
	}

	internal static class HitOptions
	{
		[ConsoleOption("Hits/Draw Casts", Description = "Draw every hit cast in the Scene view.")]
		internal static bool DrawCasts { get; set; }

		[ConsoleOption(Release = true), ConsoleRange(0, 10)]
		internal static float Damage = 1f;                      // Hit/Damage

		[ConsoleCommand("Time/Set Scale", Release = true)]
		internal static void SetScale(float scale = 1f) => Time.timeScale = scale;

		[ConsoleCommand("Health/Kill")]
		internal static void Kill(HealthBehaviour target) => target.Kill();
	}

	internal static class PlaygroundHotkeys
	{
		[ConsoleCommand("Time/Freeze", Hotkey = "Ctrl+F9")]
		internal static void Freeze() => Time.timeScale = 0;

		[ConsoleOption(Hotkey = "Ctrl+Shift+H")]
		internal static bool DrawHits { get; set; }
	}

	internal static class StoredOptions
	{
		[ConsoleOption(Storage = ConsoleStorage.PlayerPrefs, Release = true)]      // built in
		internal static int Lives { get; set; } = 3;                               // stored.lives

		[ConsoleOption(Storage = "cloud", ApplyAfterSceneLoad = true)]             // a storage the game registered
		internal static float Volume = 1f;

		/// <summary>What the game changes itself is written only when asked.</summary>
		internal static void GainALife()
		{
			Lives++;
			ConsoleRegistry.Save("stored.lives");
		}
	}

	internal static class PlaygroundCommands
	{
		[ConsoleOption(Description = "A string option.")]
		internal static string PlayerName { get; set; } = "Robin";

		[ConsoleOption]
		internal static Difficulty Difficulty { get; set; } = Difficulty.Normal;

		[ConsoleOption(Description = "An option that can only be read.", Release = true)]
		internal static int Frame => Time.frameCount;

		[ConsoleCommand(Release = true, Description = "Adds two numbers.")]
		internal static int Add(int left, int right = 1) => left + right;

		[ConsoleCommand]
		internal static string Greet(string who, bool loudly = false) => loudly ? "HELLO " + who.ToUpperInvariant() : "Hello " + who;

		[ConsoleCommand(Release = true)]
		internal static void SetDifficulty(Difficulty difficulty) => Difficulty = difficulty;

		[ConsoleCommand]
		internal static void Hide(GameObject target) => target.SetActive(false);

		[ConsoleCommand]
		internal static void GainALife() => StoredOptions.GainALife();

		[ConsoleCommand(Release = true, Description = "Logs a line at every level, from the main thread and two others.")]
		internal static void LogBurst() => PlaygroundLogging.LogEverything();
	}
}
