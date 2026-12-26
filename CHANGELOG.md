# Changelog

## Unreleased

### Changed

- Commands are typed with a slash: `/` lists every command and option, and suggestions come only after one. A line without it still runs. Lines the
  console writes, and `/help`, show names with the slash.
- The suggestions hold everything that fits, eight on screen at a time, instead of the first eight.
- The scene is looked through for objects when Tab is pressed, with what is typed as the filter, and no longer on every key.

### Added

- A tip over the command line with the command's parameters, the one being typed standing out, and what Tab fills in.

## 0.1.0

### Added

- The package itself: `com.jakubslaby.chirp.console`, for Unity 6000.7 and Chirp 0.13.0, the one version it has been tried with.
- A log store of fixed size that keeps every line Chirp submits, from any thread, with no allocation per line. A line equal to the one before it
  is counted instead of stored again.
- A Chirp output that writes into that store.
- The console window: `ChirpConsole.Install`, `Open`, `Close`, `Toggle`, `IsInstalled`, `IsOpen` and `OpenChanged`, set up with `ChirpConsoleSettings`.
- The log list, one 16 px row per line, which allocates nothing for a new line, and a detail pane with the whole message, its stack trace and *Copy*.
- `ConsoleKeyTrigger`, which opens and closes the console with the backquote key or another. Compiled when the Input System is installed.
- A toolbar over the log: a button for each level with its count, a channel menu, a text search that ignores the case of ASCII letters, and *Clear*.
  Ctrl+F or Cmd+F goes to the search, and Escape empties it or closes the console.
- `[ConsoleCommand]` and `[ConsoleOption]`, which make a static member an entry of `ConsoleRegistry` at compile time, in any assembly that references
  `WhiteSparrow.Logging.Console.Commands`; `[ConsoleOptions]` for the instance members of an object registered with `ConsoleRegistry.Register`; `[ConsoleRange]` for limits.
  A mistake is a compile error on the member's line (`CHC001` to `CHC008`).
- Entries are left out of release builds unless marked `Release = true`, and then need the `CHIRP_CONSOLE` define.
- Entries in a package's assembly that nothing refers to are kept in a player with managed stripping, in the builds that have them.
- A command line under the log: typed names with arguments, errors that say what a parameter takes, suggestions for names, enums, `bool`s and scene
  objects, a history of 32 lines, and a list of fitting objects for a command that needs one. `help`, `help <name>` and `clear` are built in.
- Tabs in the window: *Logs* and *Options*. The options tab shows every entry as a row with controls, in groups, with a search.
- An object picker for scene object parameters, from the options tab and, with F1 or *All objects…*, from the command line.
- Hotkeys: `Hotkey` on a command or a `bool` option, with the Input System.
- Stored options: `Storage` on `[ConsoleOption]`, with `ConsoleStorage.PlayerPrefs` built in and `IConsoleOptionStorage` for others, applied before
  the first scene or, with `ApplyAfterSceneLoad`, after it. *Reset* on a row, `reset <name>`, and `ConsoleRegistry.Save` for values game code changed.
- `ChirpConsole.Host` (`IConsoleHost`), which blocks the game's input while the console is open and pauses it when *Pause Game* is on.
- The console's own settings, `Console/Time`, `Console/Pause Game` and `Console/Scale`, and a gear on the title bar that shows them.
- Enum values show as words in the options tab's dropdowns.
- A *Performance* tab (FPS, frame time, average and 1% and 0.1% lows, memory, GC, draw calls, CPU and GPU time, graphs, log figures) and an
  overlay with the frame figures and graph over the game, set by `Console/Performance Overlay` and `Console/Overlay Corner`, stored between sessions.
  Nothing is measured while both are off.
- `ChirpConsole.IsAvailable`. In a release build without the `CHIRP_CONSOLE` define, `Install`, `Open` and `Toggle` do nothing and nothing listens to
  the keyboard.
- A *Playground* sample, and the documentation in `Documentation~`.
