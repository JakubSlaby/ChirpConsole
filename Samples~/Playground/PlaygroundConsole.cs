using UnityEngine;
#if CHIRP_CONSOLE_PLAYGROUND_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace WhiteSparrow.Shared.Logging.Console.Samples
{
	/// <summary>Everything a game does once to have the console: install it, and give it a host, a key and a storage.</summary>
	internal static class PlaygroundConsole
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void InstallConsole()
		{
			// Both numbers have defaults: ChirpConsole.Install() alone is enough.
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 8192, TextCapacity = 1 << 21 });
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ConfigureConsole()
		{
			ChirpConsole.Host = new PlaygroundHost();
			ConsoleStorage.Register("cloud", new CloudStorage());
			ChirpConsole.OpenChanged += open => Debug.Log(open ? "The console is open." : "The console is closed.");

#if CHIRP_CONSOLE_PLAYGROUND_INPUT_SYSTEM
			ConsoleKeyTrigger.Key = Key.Backquote; // any other key, or Key.None for no key
#endif
		}
	}
}
