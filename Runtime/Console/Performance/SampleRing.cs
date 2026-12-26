using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The newest samples of one figure, in memory made once. Allocates nothing after that.</summary>
	internal sealed class SampleRing
	{
		private readonly float[] m_Samples;
		private int m_Next;

		public SampleRing(int capacity) => m_Samples = new float[capacity];

		public int Capacity => m_Samples.Length;
		public int Count { get; private set; }

		/// <summary>Adds a sample; a full ring forgets its oldest one.</summary>
		public void Add(float sample)
		{
			m_Samples[m_Next] = sample;
			m_Next = (m_Next + 1) % m_Samples.Length;
			Count = Math.Min(Count + 1, m_Samples.Length);
		}

		/// <summary>The sample <paramref name="age"/> places before the newest one, which is 0. <paramref name="age"/> is under <see cref="Count"/>.</summary>
		public float FromNewest(int age) => m_Samples[(m_Next - 1 - age + m_Samples.Length) % m_Samples.Length];

		/// <summary>The largest of the newest <paramref name="count"/> samples, or of as many as there are; 0 with none.</summary>
		public float MaxOfNewest(int count)
		{
			float max = 0;
			for (int age = Math.Min(count, Count) - 1; age >= 0; age--)
				max = Math.Max(max, FromNewest(age));
			return max;
		}

		public void Clear()
		{
			m_Next = 0;
			Count = 0;
		}
	}
}
