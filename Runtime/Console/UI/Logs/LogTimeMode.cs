namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>What the time column of the log shows.</summary>
	internal enum LogTimeMode
	{
		/// <summary>No column.</summary>
		Off,

		/// <summary>The time of day, <c>17:04:12.381</c>.</summary>
		Clock,

		/// <summary>Seconds since the game started, <c>+123.456</c>.</summary>
		SinceLaunch,
	}
}
