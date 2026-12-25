using System;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class TimeTextTests
	{
		private static readonly long s_Day = new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc).Ticks;

		[TestCase(0, 0, "00:00:00.000")]
		[TestCase(61452.381, 0, "17:04:12.381")]
		[TestCase(86399.999, 0, "23:59:59.999")]
		[TestCase(86400.001, 0, "00:00:00.001")]
		[TestCase(84600, 1, "00:30:00.000")]
		[TestCase(1800, -1, "23:30:00.000")]
		public void Clock(double seconds, int offsetHours, string expected)
		{
			var target = new char[12];

			int length = TimeText.WriteClock(s_Day + Ticks(seconds), offsetHours * TimeSpan.TicksPerHour, target);

			Assert.AreEqual(expected, new string(target, 0, length));
		}

		[TestCase(0, "+0.000")]
		[TestCase(9.999, "+9.999")]
		[TestCase(123.456, "+123.456")]
		[TestCase(3723.004, "+3723.004")]
		[TestCase(100000, "+100000.000")]
		[TestCase(-0.25, "-0.250")]
		public void SinceLaunch(double seconds, string expected)
		{
			var target = new char[TimeText.c_MaxLength];

			int length = TimeText.WriteSinceLaunch(s_Day + Ticks(seconds), s_Day, target);

			Assert.AreEqual(expected, new string(target, 0, length));
		}

		[Test]
		public void TheLongestTimeFits()
		{
			var target = new char[TimeText.c_MaxLength];

			Assert.LessOrEqual(TimeText.WriteSinceLaunch(long.MaxValue, 0, target), TimeText.c_MaxLength);
		}

		[Test]
		public void WritingDoesNotAllocate()
		{
			var target = new char[TimeText.c_MaxLength];
			TestDelegate write = () =>
			{
				long offset = TimeZoneInfo.Local.GetUtcOffset(new DateTime(s_Day, DateTimeKind.Utc)).Ticks;
				TimeText.WriteClock(s_Day, offset, target);
				TimeText.WriteSinceLaunch(s_Day + 5, s_Day, target);
			};
			write();

			Assert.That(write, Is.Not.AllocatingGCMemory());
		}

		private static long Ticks(double seconds) => (long)Math.Round(seconds * 1000) * TimeSpan.TicksPerMillisecond;
	}
}
