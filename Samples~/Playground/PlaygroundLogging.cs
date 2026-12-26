using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Profiling;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using WhiteSparrow.Shared.Logging.Core;

namespace WhiteSparrow.Shared.Logging.Console.Samples
{
	/// <summary>
	/// Logs at every level, from worker threads too, and registers the options objects. Its first line in the player's log says what the build has of the
	/// console. Chirp's channel calls need the <c>CHIRP</c> scripting define.
	/// </summary>
	public sealed class PlaygroundLogging : MonoBehaviour
	{
		[NoAutoStaticsCleanup]
		private static readonly ChirpLogger s_Combat = new ChirpLogger("Combat");

		[NoAutoStaticsCleanup]
		private static readonly ChirpLogger s_Loading = new ChirpLogger("Loading");

		private readonly SpawnerOptions m_Spawner = new SpawnerOptions();
		private readonly SpawnerOptions m_SouthSpawner = new SpawnerOptions();
		private float m_Next;
		private int m_Tick;

		private void OnEnable()
		{
			ConsoleRegistry.Register(m_Spawner);                             // spawner.count, spawner.respawn
			ConsoleRegistry.Register(m_SouthSpawner, "Spawner/South");       // a second object of the class needs a group of its own
		}

		private void OnDisable()
		{
			ConsoleRegistry.Unregister(m_Spawner);
			ConsoleRegistry.Unregister(m_SouthSpawner);
		}

		private void Start()
		{
			WriteProbe();
			LogEverything();
		}

		private void Update()
		{
			// Unscaled, so that the lines go on while the game is paused.
			if (Time.unscaledTime < m_Next)
				return;

			m_Next = Time.unscaledTime + 1;
			s_Loading.Log($"Tick {++m_Tick}, time scale {Time.timeScale}");
		}

		private void OnGUI()
		{
			// Where the build has no console there is no button either. A touch screen has no backquote key.
			if (ChirpConsole.IsAvailable && !ChirpConsole.IsOpen && GUI.Button(new Rect(10, 10, 120, 30), "Console"))
				ChirpConsole.Open();
		}

		/// <summary>A line at every level, and lines from two other threads.</summary>
		internal static void LogEverything()
		{
			Chirp.Logger.Debug("A debug line on no channel");
			s_Combat.Log("A log line: **Sword** landed for <color=#FFB000>12</color>");
			s_Combat.Info("An info line");
			s_Combat.Warning("A warning line");
			s_Combat.Assert(false, "A failed assert");
			s_Combat.Error("An error line");
			s_Combat.Exception(new InvalidOperationException("An exception's message"));

			Task first = Task.Run(() => s_Loading.Info($"A line from worker thread {Thread.CurrentThread.ManagedThreadId}"));
			Task second = Task.Run(() => s_Loading.Warning($"A warning from worker thread {Thread.CurrentThread.ManagedThreadId}"));
			Task.WaitAll(first, second);
		}

		// One line, so that a player can be checked without looking at it.
		private static void WriteProbe()
		{
			var entries = new List<ConsoleEntry>();
			ConsoleRegistry.GetEntries(entries);
			var names = new List<string>();
			foreach (ConsoleEntry entry in entries)
				names.Add(entry.TypedName);
			names.Sort(StringComparer.Ordinal);

			var counters = new List<string>();
			AddIfValid(counters, ProfilerCategory.Memory, "System Used Memory");
			AddIfValid(counters, ProfilerCategory.Memory, "Total Used Memory");
			AddIfValid(counters, ProfilerCategory.Memory, "GC Used Memory");
			AddIfValid(counters, ProfilerCategory.Memory, "GC Reserved Memory");
			AddIfValid(counters, ProfilerCategory.Memory, "GC Allocated In Frame");
			AddIfValid(counters, ProfilerCategory.Render, "Draw Calls Count");
			AddIfValid(counters, ProfilerCategory.Render, "SetPass Calls Count");
			AddIfValid(counters, ProfilerCategory.Internal, "Main Thread");

			Debug.Log($"ConsoleProbe: available={ChirpConsole.IsAvailable}, entries={names.Count} [{string.Join(" ", names)}], counters={counters.Count} [{string.Join(", ", counters)}]");
		}

		private static void AddIfValid(List<string> target, ProfilerCategory category, string name)
		{
			using (ProfilerRecorder recorder = ProfilerRecorder.StartNew(category, name))
			{
				if (recorder.Valid)
					target.Add(name);
			}
		}
	}
}
