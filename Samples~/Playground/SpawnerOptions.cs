namespace WhiteSparrow.Shared.Logging.Console.Samples
{
	[ConsoleOptions("Spawner")]
	internal sealed class SpawnerOptions
	{
		[ConsoleOption(Release = true), ConsoleRange(0, 500)]
		public int Count { get; set; } = 10;

		[ConsoleCommand]
		public void Respawn() { }
	}
}
