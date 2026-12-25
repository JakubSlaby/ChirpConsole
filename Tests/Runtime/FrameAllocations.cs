using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Profiling;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// Counts <c>GC.Alloc</c> samples made on the main thread in each player loop, from the start of <c>EarlyUpdate</c> to the end of rendering.
	/// What the Editor does between two loops is left out, which a counter over whole frames cannot do.
	/// </summary>
	/// <remarks>
	/// <see cref="Recorder"/> and not <c>ProfilerRecorder</c>: the latter sums a marker's samples only when a frame ends, so read inside one it says 0.
	/// </remarks>
	internal sealed class FrameAllocations : IDisposable
	{
		private struct Begin { }

		private struct End { }

		private readonly PlayerLoopSystem m_Original;
		private readonly Recorder m_Recorder;
		private int m_Target;
		private bool m_InFrame;

		public FrameAllocations()
		{
			m_Recorder = Recorder.Get("GC.Alloc");
			m_Recorder.enabled = false;
			m_Recorder.FilterToCurrentThread();

			m_Original = PlayerLoop.GetCurrentPlayerLoop();
			PlayerLoopSystem loop = m_Original;
			loop.subSystemList = (PlayerLoopSystem[])m_Original.subSystemList.Clone();
			for (int i = 0; i < loop.subSystemList.Length; i++)
			{
				ref PlayerLoopSystem phase = ref loop.subSystemList[i];
				if (phase.type != typeof(EarlyUpdate) && phase.type != typeof(PostLateUpdate))
					continue;

				var systems = new List<PlayerLoopSystem>(phase.subSystemList);
				if (phase.type == typeof(EarlyUpdate))
				{
					systems.Insert(0, new PlayerLoopSystem { type = typeof(Begin), updateDelegate = OnBegin });
				}
				else
				{
					// The profiler closes its frame here, and the recorder's count with it.
					int end = systems.FindIndex(system => system.type == typeof(PostLateUpdate.ProfilerEndFrame));
					systems.Insert(end < 0 ? systems.Count : end, new PlayerLoopSystem { type = typeof(End), updateDelegate = OnEnd });
				}

				phase.subSystemList = systems.ToArray();
			}

			PlayerLoop.SetPlayerLoop(loop);
		}

		/// <summary>Called inside the measured part of each frame, with the frame's number from 0.</summary>
		public Action<int> OnFrame { get; set; }

		public int Frames { get; private set; }

		/// <summary>Allocations over the measured frames.</summary>
		public int Count { get; private set; }

		/// <summary>The most allocations in one measured frame.</summary>
		public int Worst { get; private set; }

		/// <summary>Runs <paramref name="frames"/> whole player loops with the counter on.</summary>
		public IEnumerator Measure(int frames)
		{
			Frames = 0;
			Count = 0;
			Worst = 0;
			m_Target = frames;
			while (Frames < frames)
				yield return null;
		}

		public void Dispose()
		{
			PlayerLoop.SetPlayerLoop(m_Original);
			m_Recorder.enabled = false;
			m_Recorder.CollectFromAllThreads();
		}

		private void OnBegin()
		{
			if (Frames >= m_Target)
				return;

			m_InFrame = true;
			m_Recorder.enabled = true;
			OnFrame?.Invoke(Frames);
		}

		private void OnEnd()
		{
			if (!m_InFrame)
				return;

			m_Recorder.enabled = false;
			m_InFrame = false;
			int count = m_Recorder.sampleBlockCount;
			Count += count;
			Worst = Math.Max(Worst, count);
			Frames++;
		}
	}
}
