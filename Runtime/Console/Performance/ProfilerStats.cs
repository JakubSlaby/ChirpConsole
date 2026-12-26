using System;
using Unity.Profiling;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The profiler counters the console reads. <see cref="Start"/> makes the recorders and <see cref="Stop"/> disposes them; in between, what a counter
	/// is at is what it was for the last whole frame. -1 stands for a counter that this player does not have.
	/// </summary>
	internal sealed class ProfilerStats : IDisposable
	{
		private ProfilerRecorder m_SystemUsed;
		private ProfilerRecorder m_TotalUsed;
		private ProfilerRecorder m_GcUsed;
		private ProfilerRecorder m_GcReserved;
		private ProfilerRecorder m_GcPerFrame;
		private ProfilerRecorder m_DrawCalls;
		private ProfilerRecorder m_SetPass;
		private ProfilerRecorder m_MainThread;

		/// <summary>Whether the recorders are there and recording.</summary>
		public bool IsRunning { get; private set; }

		public long SystemUsedBytes => Read(m_SystemUsed);
		public long TotalUsedBytes => Read(m_TotalUsed);
		public long GcUsedBytes => Read(m_GcUsed);
		public long GcReservedBytes => Read(m_GcReserved);
		public long GcAllocatedBytes => Read(m_GcPerFrame);
		public long DrawCalls => Read(m_DrawCalls);
		public long SetPassCalls => Read(m_SetPass);
		public long MainThreadNanoseconds => Read(m_MainThread);

		public void Start()
		{
			if (IsRunning)
				return;

			IsRunning = true;
			m_SystemUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
			m_TotalUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
			m_GcUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
			m_GcReserved = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Reserved Memory");
			m_GcPerFrame = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
			m_DrawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
			m_SetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
			m_MainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
		}

		public void Stop()
		{
			if (!IsRunning)
				return;

			IsRunning = false;
			m_SystemUsed.Dispose();
			m_TotalUsed.Dispose();
			m_GcUsed.Dispose();
			m_GcReserved.Dispose();
			m_GcPerFrame.Dispose();
			m_DrawCalls.Dispose();
			m_SetPass.Dispose();
			m_MainThread.Dispose();
		}

		public void Dispose() => Stop();

		private long Read(in ProfilerRecorder recorder) => IsRunning && recorder.Valid ? recorder.LastValue : -1;
	}
}
