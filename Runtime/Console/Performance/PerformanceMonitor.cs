using System;
using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>What the tab and the overlay write. A figure under 0 is one there is none of, shown as <c>n/a</c>.</summary>
	internal struct PerformanceFigures
	{
		public double Fps, FrameMs, AverageFps, OnePercentLow, TenthPercentLow;
		public long SystemBytes, TotalBytes, GcUsedBytes, GcReservedBytes, GcPerFrameBytes, DrawCalls, SetPassCalls;
		public double MainThreadMs, CpuMs, GpuMs;

		public static PerformanceFigures None =>
			new PerformanceFigures
			{
				Fps = -1,
				FrameMs = -1,
				AverageFps = -1,
				OnePercentLow = -1,
				TenthPercentLow = -1,
				SystemBytes = -1,
				TotalBytes = -1,
				GcUsedBytes = -1,
				GcReservedBytes = -1,
				GcPerFrameBytes = -1,
				DrawCalls = -1,
				SetPassCalls = -1,
				MainThreadMs = -1,
				CpuMs = -1,
				GpuMs = -1,
			};
	}

	/// <summary>
	/// Measures while something shows the figures, and not otherwise: <see cref="SetRunning"/> starts with empty graphs, and <see cref="Sample"/> is
	/// called once a frame. The figures are worked out four times a second.
	/// </summary>
	internal sealed class PerformanceMonitor : IDisposable
	{
		public const int c_MemorySamples = 512;
		public const float c_RefreshInterval = 0.25f;

		// The frames after a start, which hold what it cost to put the console or the overlay on screen.
		private const int c_FramesSkipped = 2;

		private readonly FrameTiming[] m_Timings = new FrameTiming[1];
		private int m_Skip;
		private float m_SinceRefresh;
		private int m_Frames;
		private long m_GcSum;
		private long m_MainThreadSum;
		private bool m_HasFigures;

		public FrameStats Frames { get; } = new FrameStats();

		/// <summary>The managed memory in use, one sample a frame, in bytes.</summary>
		public SampleRing Memory { get; } = new SampleRing(c_MemorySamples);

		public ProfilerStats Profiler { get; } = new ProfilerStats();

		public bool IsRunning { get; private set; }

		/// <summary>The figures as last worked out.</summary>
		public PerformanceFigures Figures { get; private set; } = PerformanceFigures.None;

		/// <summary>Goes up each time <see cref="Figures"/> changes.</summary>
		public int Revision { get; private set; }

		public void SetRunning(bool running)
		{
			if (running == IsRunning)
				return;

			IsRunning = running;
			if (!running)
			{
				Profiler.Stop();
				return;
			}

			Frames.Clear();
			Memory.Clear();
			Profiler.Start();
			m_Skip = c_FramesSkipped;
			m_HasFigures = false;
			ResetInterval();
			Figures = PerformanceFigures.None;
			Revision++;
		}

		/// <summary>Takes this frame's figures.</summary>
		/// <param name="seconds">What the last frame took, unscaled, so that a paused game is measured too.</param>
		public void Sample(float seconds)
		{
			if (!IsRunning)
				return;

			if (FrameTimingManager.IsFeatureEnabled())
				FrameTimingManager.CaptureFrameTimings();

			if (m_Skip > 0)
			{
				m_Skip--;
				return;
			}

			Frames.Add(seconds);
			long gcUsed = Profiler.GcUsedBytes;
			if (gcUsed >= 0)
				Memory.Add(gcUsed);
			m_Frames++;
			m_GcSum += Profiler.GcAllocatedBytes;
			m_MainThreadSum += Profiler.MainThreadNanoseconds;
			m_SinceRefresh += seconds;
			// The first at once, so that there is something to read.
			if (m_HasFigures && m_SinceRefresh < c_RefreshInterval)
				return;

			Refresh();
			ResetInterval();
		}

		public void Dispose()
		{
			IsRunning = false;
			Profiler.Stop();
		}

		private void Refresh()
		{
			PerformanceFigures figures = PerformanceFigures.None;
			if (Frames.Frames.Count > 0)
			{
				figures.Fps = Frames.Current(c_RefreshInterval);
				figures.FrameMs = 1000 / figures.Fps;
				figures.AverageFps = Frames.Average();
				figures.OnePercentLow = Frames.Low(FrameStats.c_OnePercent);
				figures.TenthPercentLow = Frames.Low(FrameStats.c_TenthOfAPercent);
			}

			figures.SystemBytes = Profiler.SystemUsedBytes;
			figures.TotalBytes = Profiler.TotalUsedBytes;
			figures.GcUsedBytes = Profiler.GcUsedBytes;
			figures.GcReservedBytes = Profiler.GcReservedBytes;
			figures.DrawCalls = Profiler.DrawCalls;
			figures.SetPassCalls = Profiler.SetPassCalls;
			// These two differ from frame to frame, so they are the mean over the interval. A counter that is not there adds -1 a frame.
			figures.GcPerFrameBytes = m_GcSum < 0 ? -1 : m_GcSum / m_Frames;
			figures.MainThreadMs = m_MainThreadSum < 0 ? -1 : m_MainThreadSum / (double)m_Frames / 1e6;
			if (FrameTimingManager.IsFeatureEnabled() && FrameTimingManager.GetLatestTimings(1, m_Timings) > 0)
			{
				// 0 where a platform does not say.
				figures.CpuMs = m_Timings[0].cpuFrameTime > 0 ? m_Timings[0].cpuFrameTime : -1;
				figures.GpuMs = m_Timings[0].gpuFrameTime > 0 ? m_Timings[0].gpuFrameTime : -1;
			}

			Figures = figures;
			Revision++;
			m_HasFigures = true;
		}

		private void ResetInterval()
		{
			m_SinceRefresh = 0;
			m_Frames = 0;
			m_GcSum = 0;
			m_MainThreadSum = 0;
		}
	}
}
