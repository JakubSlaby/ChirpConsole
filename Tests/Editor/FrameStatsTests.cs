using System;
using System.Linq;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class FrameStatsTests
	{
		// Frame times between 4 and 40 ms, with a few slow ones, the same every run.
		private static float[] Frames(int count)
		{
			var random = new Random(8);
			return Enumerable.Range(0, count).Select(i => i % 97 == 0 ? 0.05f + i % 7 * 0.01f : 0.004f + (float)random.NextDouble() * 0.036f).ToArray();
		}

		private static float Fps(float[] frames) => frames.Length / frames.Sum();

		private static float SortedLow(float[] frames, int share) => Fps(frames.OrderByDescending(frame => frame).Take(Math.Max(1, frames.Length / share)).ToArray());

		[TestCase(1)]
		[TestCase(37)]
		[TestCase(99)]
		[TestCase(1000)]
		[TestCase(1024)]
		[TestCase(3000)]
		public void TheAverageAndTheLowsAreThoseOfAPlainSort(int count)
		{
			var stats = new FrameStats();
			float[] frames = Frames(count);
			foreach (float frame in frames)
				stats.Add(frame);

			float[] kept = frames.Skip(Math.Max(0, count - FrameStats.c_FrameCapacity)).ToArray();

			Assert.AreEqual(kept.Length, stats.Frames.Count);
			Assert.AreEqual(Fps(kept), stats.Average(), 0.01f);
			Assert.AreEqual(SortedLow(kept, 100), stats.Low(FrameStats.c_OnePercent), 0.01f);
			Assert.AreEqual(SortedLow(kept, 1000), stats.Low(FrameStats.c_TenthOfAPercent), 0.01f);
		}

		[Test]
		public void UnderAHundredFramesTheLowsAreTheSlowestFrame()
		{
			var stats = new FrameStats();
			for (int i = 0; i < 50; i++)
				stats.Add(i == 20 ? 0.1f : 0.01f);

			Assert.AreEqual(10, stats.Low(FrameStats.c_OnePercent), 0.001f);
			Assert.AreEqual(10, stats.Low(FrameStats.c_TenthOfAPercent), 0.001f);
		}

		[Test]
		public void AFrameOfNoTimeIsLeftOut()
		{
			var stats = new FrameStats();
			stats.Add(0);
			Assert.AreEqual(0, stats.Frames.Count);
			Assert.AreEqual(0, stats.Average());
			Assert.AreEqual(0, stats.Low(FrameStats.c_OnePercent));
			Assert.AreEqual(0, stats.Current(0.25f));

			stats.Add(0.02f);
			stats.Add(0);

			Assert.AreEqual(1, stats.Frames.Count);
			Assert.AreEqual(50, stats.Average(), 0.001f);
		}

		[Test]
		public void TheCurrentFigureIsOfTheNewestFramesOnly()
		{
			var stats = new FrameStats();
			for (int i = 0; i < 100; i++)
				stats.Add(0.1f);
			for (int i = 0; i < 25; i++)
				stats.Add(0.01f);

			Assert.AreEqual(100, stats.Current(0.2499f), 0.01f);
		}

		[Test]
		public void AddingAFrameAndWorkingOutTheFiguresAllocateNothing()
		{
			var stats = new FrameStats();
			float[] frames = Frames(2000);
			int next = 0;
			float sum = 0;
			LogStoreAllocationTests.AssertNoAllocation(() =>
			{
				for (int i = 0; i < 20; i++)
					stats.Add(frames[next++ % frames.Length]);
				sum += stats.Current(0.25f) + stats.Average() + stats.Low(FrameStats.c_OnePercent) + stats.Low(FrameStats.c_TenthOfAPercent);
			});

			Assert.Greater(sum, 0);
		}
	}
}
