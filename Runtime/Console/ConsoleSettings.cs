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

		[AutoStaticsCleanup]
		private static float s_Scale;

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
	}
}
