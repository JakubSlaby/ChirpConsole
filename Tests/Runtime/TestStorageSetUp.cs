using NUnit.Framework;
using Unity.Scripting.LifecycleManagement;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// For the whole run the built-in storage is one in memory, so that no test depends on what whoever runs them has stored, or changes it. The
	/// console's options, which startup gave the stored values, are set to their defaults.
	/// </summary>
	[SetUpFixture]
	public class TestStorageSetUp
	{
		[NoAutoStaticsCleanup]
		internal static MemoryOptionStorage Storage { get; private set; }

		[OneTimeSetUp]
		public void SetUp()
		{
			Storage = new MemoryOptionStorage();
			ConsoleStorage.Register(ConsoleStorage.PlayerPrefs, Storage);
			ConsoleSettings.Time = LogTimeMode.Clock;
			ConsoleSettings.Scale = 0;
			ConsoleSettings.PerformanceOverlay = OverlayMode.Off;
			ConsoleSettings.OverlayCorner = OverlayCorner.TopRight;
			ConsoleSettings.GreenFps = 60;
			ConsoleSettings.RedFps = 30;
		}

		[OneTimeTearDown]
		public void TearDown() => ConsoleStorage.Unregister(ConsoleStorage.PlayerPrefs);
	}
}
