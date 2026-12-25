using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The last <see cref="c_FrameCapacity"/> frame times, in seconds, and the frames per second they come to. Every figure is frames divided by the
	/// time they took. Working them out allocates nothing; none is worked out until asked for.
	/// </summary>
	internal sealed class FrameStats
	{
		public const int c_FrameCapacity = 1024;

		// The share of the slowest frames that the two lows are of.
		public const int c_OnePercent = 100;
		public const int c_TenthOfAPercent = 1000;

		// The slowest of the frames, longest first, while a low is worked out. It holds the larger of the two shares.
		private readonly float[] m_Slowest = new float[c_FrameCapacity / c_OnePercent];

		public SampleRing Frames { get; } = new SampleRing(c_FrameCapacity);

		/// <summary>Adds a frame's time. A frame that took no time, as the first one can say, is left out.</summary>
		public void Add(float seconds)
		{
			if (seconds > 0)
				Frames.Add(seconds);
		}

		public void Clear() => Frames.Clear();

		/// <summary>Over the newest frames that together took <paramref name="seconds"/>, or all of them when they took less; 0 with no frame.</summary>
		public float Current(float seconds)
		{
			float time = 0;
			int frames = 0;
			while (frames < Frames.Count && time < seconds)
				time += Frames.FromNewest(frames++);
			return frames == 0 ? 0 : frames / time;
		}

		/// <summary>Over every kept frame; 0 with none.</summary>
		public float Average() => Current(float.PositiveInfinity);

		/// <summary>Over the slowest frames only: one in <paramref name="share"/> of those kept, and at least one. 0 with no frame.</summary>
		/// <param name="share"><see cref="c_OnePercent"/> or <see cref="c_TenthOfAPercent"/>.</param>
		public float Low(int share)
		{
			if (Frames.Count == 0)
				return 0;

			int wanted = Math.Max(1, Frames.Count / share);
			int held = 0;
			for (int age = 0; age < Frames.Count; age++)
			{
				float frame = Frames.FromNewest(age);
				if (held == wanted && frame <= m_Slowest[held - 1])
					continue;

				if (held < wanted)
					held++;
				int place = held - 1;
				while (place > 0 && m_Slowest[place - 1] < frame)
				{
					m_Slowest[place] = m_Slowest[place - 1];
					place--;
				}

				m_Slowest[place] = frame;
			}

			float time = 0;
			for (int i = 0; i < held; i++)
				time += m_Slowest[i];
			return held / time;
		}
	}
}
