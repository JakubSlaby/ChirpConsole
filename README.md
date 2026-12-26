# Chirp Console

An in-game console for [Chirp](https://github.com/JakubSlaby/Chirp). Press the backquote key and the log opens over the game: one tight line per log, and
the full text of the selected one below, with filters by level, channel and text. A command line and an options tab run the game's own commands, which you
add with an attribute. A performance tab and an overlay show frame rate, memory and rendering figures.

## Requirements and limits

| | |
| --- | --- |
| Unity | 6000.7 or later. |
| Chirp | 0.13.0, installed first. It has been compiled and tested against that version only. |
| Players | Tried as macOS (Apple silicon) players with IL2CPP and High managed stripping. No Windows, Linux, phone, console or web player has been built or run. |
| Input | The Input System package, for the backquote key and hotkeys. Without it, open the console with `ChirpConsole.Toggle()`. |
| Touch | No gesture opens it. Show a button of your own that calls `ChirpConsole.Open()`. |

## Installing

1. **Install Chirp**, by Git URL, in the Package Manager: `https://github.com/JakubSlaby/Chirp.git#0.13.0`. A package cannot name a Git URL as a
   dependency, so this step cannot be skipped.
2. Add this package the same way: `https://github.com/JakubSlaby/ChirpConsole.git`.
3. Add the `CHIRP` scripting define (*Project Settings > Player > Scripting Define Symbols*). Without it Chirp's channel calls are compiled out, and only
   captured `Debug.Log` lines reach the console, and only when Chirp's Unity output is registered.

The **Playground** sample (in the Package Manager, under *Samples*) is a scene that logs at every level and has a command and an option of every kind.
Every code example here is taken from it.

## Quick start

Install the console once, from code that runs at startup:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
private static void InstallConsole()
{
	// Both numbers have defaults: ChirpConsole.Install() alone is enough.
	ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 8192, TextCapacity = 1 << 21 });
}
```

`Install` keeps lines from that moment on, and calling it again does nothing. Then press Play, and backquote.

| | |
| --- | --- |
| Open and close | Backquote, or `ChirpConsole.Open()`, `Close()` and `Toggle()`. They do nothing until the console is installed. |
| Another key | `ConsoleKeyTrigger.Key = Key.Backquote; // any other key, or Key.None for no key`, in the `WhiteSparrow.Logging.Console.InputSystem` assembly. It goes back to backquote when Play mode ends, so set it in every Play session. |
| Know when it opens | `ChirpConsole.OpenChanged`. It forgets its listeners when Play mode ends, so subscribe in every Play session. |
| Is there a console in this build | `ChirpConsole.IsAvailable`. See [builds](Documentation~/builds.md). |

To add a command, mark a static method. Its asmdef needs a reference to `WhiteSparrow.Logging.Console.Commands` (code outside any asmdef has it):

```csharp
[ConsoleCommand(Release = true, Description = "Adds two numbers.")]
internal static int Add(int left, int right = 1) => left + right;
```

Typed into the command line as `/playground.add 2 3`, it prints `5`.

**A release build has no console** unless the project defines `CHIRP_CONSOLE`, and then only entries marked `Release = true`.

## Documentation

| | |
| --- | --- |
| [The window and the log](Documentation~/console.md) | Rows, filtering and searching, the console's own settings, the log store's limits. |
| [Commands and options](Documentation~/commands.md) | The attributes, options objects, compile errors, the command line, the options tab, hotkeys. |
| [Stored options](Documentation~/storage.md) | Keeping a value between sessions, and storages of your own. |
| [The host](Documentation~/host.md) | Blocking the game's input and pausing it while the console is open. |
| [Performance](Documentation~/performance.md) | The performance tab, the overlay, what each figure means, and its cost. |
| [Builds](Documentation~/builds.md) | What each kind of player has, stripping, size, and which figures a player has. |
| [Working on the package](Documentation~/development.md) | Tests and the generator. |
