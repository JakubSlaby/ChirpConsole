namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// What the console asks of the game while it is open. Set it as <see cref="ChirpConsole.Host"/>. The console undoes exactly what it did: every call
	/// with true is followed by one with false on the same object, when the console closes, the host is replaced or Play mode ends.
	/// </summary>
	public interface IConsoleHost
	{
		/// <summary>Stops the game reading input while the console is open.</summary>
		void SetInputBlocked(bool blocked);

		/// <summary>Pauses the game, when <c>Console/Pause Game</c> is on.</summary>
		void SetPaused(bool paused);
	}
}
