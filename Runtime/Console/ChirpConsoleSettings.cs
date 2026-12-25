namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>What <see cref="ChirpConsole.Install"/> needs to know once, before the first line is stored.</summary>
	public sealed class ChirpConsoleSettings
	{
		/// <summary>The most lines kept. The oldest go first.</summary>
		public int LineCapacity { get; set; } = LogStore.c_DefaultEntryCapacity;

		/// <summary>The bytes of UTF-8 text kept, messages and traces together. At least 32 KiB, so that the longest line fits.</summary>
		public int TextCapacity { get; set; } = LogStore.c_DefaultTextCapacity;

		/// <summary>The sorting order of the console's panel. Panels of the game with a higher one are drawn over it.</summary>
		public float SortingOrder { get; set; } = 1000;
	}
}
