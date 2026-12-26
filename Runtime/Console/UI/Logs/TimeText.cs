using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>Writes a line's time as text into a caller's buffer. Allocates nothing.</summary>
	internal static class TimeText
	{
		/// <summary>A buffer of this size holds anything written here.</summary>
		public const int c_MaxLength = 24;

		/// <summary>Writes <c>HH:mm:ss.fff</c> and returns its length.</summary>
		/// <param name="utcTicks">The moment, in UTC.</param>
		/// <param name="offsetTicks">What to add for the local time.</param>
		/// <param name="target">At least 12 characters.</param>
		public static int WriteClock(long utcTicks, long offsetTicks, Span<char> target)
		{
			long ofDay = (utcTicks + offsetTicks) % TimeSpan.TicksPerDay;
			if (ofDay < 0)
				ofDay += TimeSpan.TicksPerDay;

			int milliseconds = (int)(ofDay / TimeSpan.TicksPerMillisecond);
			Digits(target, 0, 2, milliseconds / 3600000);
			target[2] = ':';
			Digits(target, 3, 2, milliseconds / 60000 % 60);
			target[5] = ':';
			Digits(target, 6, 2, milliseconds / 1000 % 60);
			target[8] = '.';
			Digits(target, 9, 3, milliseconds % 1000);
			return 12;
		}

		/// <summary>Writes <c>+123.456</c>, seconds since <paramref name="launchTicks"/>, and returns its length. Earlier moments get a minus.</summary>
		/// <param name="utcTicks">The moment, in UTC.</param>
		/// <param name="launchTicks">The moment to count from, in UTC.</param>
		/// <param name="target">At least <see cref="c_MaxLength"/> characters.</param>
		public static int WriteSinceLaunch(long utcTicks, long launchTicks, Span<char> target)
		{
			long ticks = utcTicks - launchTicks;
			long milliseconds = Math.Abs(ticks) / TimeSpan.TicksPerMillisecond;
			long seconds = milliseconds / 1000;

			int length = 1;
			for (long rest = seconds; rest >= 10; rest /= 10)
				length++;

			target[0] = ticks < 0 ? '-' : '+';
			Digits(target, 1, length, seconds);
			target[1 + length] = '.';
			Digits(target, 2 + length, 3, milliseconds % 1000);
			return length + 5;
		}

		private static void Digits(Span<char> target, int start, int count, long value)
		{
			for (int i = start + count - 1; i >= start; i--)
			{
				target[i] = (char)('0' + value % 10);
				value /= 10;
			}
		}
	}
}
