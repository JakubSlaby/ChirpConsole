# Changelog

## 0.1.0

### Added

- The package itself: `com.jakubslaby.chirp.console`, for Unity 6000.7 and Chirp 0.13.0 or later.
- A log store of fixed size that keeps every line Chirp submits, from any thread, with no allocation per line. A line equal to the one before it
  is counted instead of stored again.
- A Chirp output that writes into that store.
- The console window: `ChirpConsole.Install`, `Open`, `Close`, `Toggle`, `IsInstalled`, `IsOpen` and `OpenChanged`, set up with `ChirpConsoleSettings`.
- The log list, one 16 px row per line, which allocates nothing for a new line, and a detail pane with the whole message, its stack trace and *Copy*.
- `ConsoleKeyTrigger`, which opens and closes the console with the backquote key or another. Compiled when the Input System is installed.
- A toolbar over the log: a button for each level with its count, a channel menu, a text search that ignores the case of ASCII letters, and *Clear*.
  Ctrl+F or Cmd+F goes to the search, and Escape empties it or closes the console.
