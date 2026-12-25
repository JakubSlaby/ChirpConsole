using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The console's own options, in the group <c>Console</c>, kept in PlayerPrefs and there in every build that has the console.</summary>
	internal static partial class ConsoleSettings
	{
		private const float c_MinScale = 1;
		private const float c_MaxScale = 3;
		private const float c_ScaleStep = 0.25f;

		private const int c_DefaultGreenFps = 60;
		private const int c_DefaultRedFps = 30;

		[AutoStaticsCleanup]
		private static float s_Scale;

		[AutoStaticsCleanup]
		private static OverlayMode s_Overlay;

		/// <summary>What the time column of the log shows.</summary>
		[ConsoleOption("Console/Time", Description = "What the time column of the log shows.", Storage = ConsoleStorage.PlayerPrefs, Release = true)]
		[AutoStaticsCleanup]
		internal static LogTimeMode Time { get; set; } = LogTimeMode.Clock;

		/// <summary>The size of the console; 0 to follow the screen.</summary>
		/// <remarks>In quarter steps from 1 up: below 1 the text cannot be read, so what is over 0 and under 1 counts as 1. The panel applies no more than leaves 360 units of height,
		/// and the value stays as set.</remarks>
		[ConsoleOption("Console/Scale", Description = "The size of the console, from 1 to 3, as far as the screen has room. 0 follows the screen.", Storage = ConsoleStorage.PlayerPrefs, Release = true)]
		[ConsoleRange(0, 3)]
		internal static float Scale
		{
			get => s_Scale;
			set => s_Scale = value <= 0 ? 0 : Mathf.Clamp(Mathf.Round(value / c_ScaleStep) * c_ScaleStep, c_MinScale, c_MaxScale);
		}

		/// <summary>The figures over the game, also while the console is closed.</summary>
		[ConsoleOption(
			"Console/Performance Overlay",
			Description = "Performance figures over the game, also with the console closed.",
			Storage = ConsoleStorage.PlayerPrefs,
			Release = true
		)]
		internal static OverlayMode PerformanceOverlay
		{
			get => s_Overlay;
			set
			{
				s_Overlay = value;
				ChirpConsole.SyncOverlay();
			}
		}

		/// <summary>Where the overlay is.</summary>
		[ConsoleOption("Console/Overlay Corner", Description = "The corner of the screen the overlay is in.", Storage = ConsoleStorage.PlayerPrefs, Release = true)]
		[AutoStaticsCleanup]
		internal static OverlayCorner OverlayCorner { get; set; } = OverlayCorner.TopRight;

		/// <summary>The frames a second from which a bar of the frame graph is green.</summary>
		[ConsoleOption("Console/Green Fps", Description = "Frame graph: green from this many frames a second.", Storage = ConsoleStorage.PlayerPrefs, Release = true)]
		[ConsoleRange(1, 240)]
		[AutoStaticsCleanup]
		internal static int GreenFps { get; set; } = c_DefaultGreenFps;

		/// <summary>The frames a second under which a bar of the frame graph is red.</summary>
		[ConsoleOption("Console/Red Fps", Description = "Frame graph: red under this many frames a second.", Storage = ConsoleStorage.PlayerPrefs, Release = true)]
		[ConsoleRange(1, 240)]
		[AutoStaticsCleanup]
		internal static int RedFps { get; set; } = c_DefaultRedFps;
	}
}
