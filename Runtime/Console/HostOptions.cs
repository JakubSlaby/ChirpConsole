namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The console's options that need a host. An object, so that it is registered only while there is one: static options are always there, and a switch
	/// that does nothing would be shown.
	/// </summary>
	[ConsoleOptions("Console")]
	internal sealed class HostOptions
	{
		private bool m_PauseGame;

		[ConsoleOption(Description = "Pauses the game while the console is open.", Storage = ConsoleStorage.PlayerPrefs, Release = true)]
		internal bool PauseGame
		{
			get => m_PauseGame;
			set
			{
				m_PauseGame = value;
				ChirpConsole.SyncHost();
			}
		}
	}
}
