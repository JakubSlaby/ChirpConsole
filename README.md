# Chirp Console

An in-game console for [Chirp](https://github.com/JakubSlaby/Chirp). Press the backquote key in Play mode and the log opens over the game: one tight line
per log, and the full text of the selected one below.

## Installing

Needs Unity 6000.7 or later.

1. **Install Chirp first**, by Git URL, in the Package Manager: `https://github.com/JakubSlaby/Chirp.git#0.13.0` (or later). A package cannot name a Git
   URL as a dependency, so this step cannot be skipped.
2. Add this package the same way: `https://github.com/JakubSlaby/ChirpConsole.git`.

Chirp's channel calls are compiled out without the `CHIRP` scripting define. Without it only captured `Debug.Log` lines reach the console, and only
when Chirp's Unity output is registered.

## Using it

Install it once, from code that runs at startup:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
private static void InstallConsole() => ChirpConsole.Install();
```

`Install` keeps lines from that moment on, and calling it again does nothing. Pass a `ChirpConsoleSettings` to change the number of lines and bytes kept,
or the panel's sorting order (1000).

| | |
| --- | --- |
| Open and close | Backquote, which needs the Input System package, or `ChirpConsole.Open()`, `Close()` and `Toggle()`. They do nothing until the console is installed. |
| Another key | `ConsoleKeyTrigger.Key`, in the `WhiteSparrow.Logging.Console.InputSystem` assembly. `Key.None` for no key. Set it in every Play session: it goes back to backquote when Play mode ends. |
| Know when it opens | `ChirpConsole.OpenChanged`. It forgets its listeners when Play mode ends, so subscribe in every Play session. |

Each Play session starts with an empty log. The console does not block the game's own input.

## The log

A row shows the time of day, a bar in the colour of the level, the channel, the first line of the message, and how often it repeated (`x14`). Rich-text
tags and Chirp's markdown marks are taken out. A row shows at most 512 bytes.

- **Scrolling:** the wheel, the scroll bar, the arrow keys, Page Up, Page Down, Home and End. The list follows the newest line while it is at the end.
  Scrolled up, it stays on the same lines until they are dropped.
- **Selecting** a line shows all of it below: the full time, the message with its formatting, and the stack trace. *Copy* puts it on the clipboard as plain
  text. Chirp records a stack trace from `Assert` up, so other lines have none.
- **Size:** the panel scales with the screen's density, from 1 at 96 dpi to 3, and less where the screen would hold fewer than 360 units of height.

Chirp 0.13 passes on an exception's message but not its type, so that is what a row shows.

A new line allocates nothing. The one exception is UI Toolkit's own renderer, which allocates 72-byte records while it is settling and less and less often
after that. Selecting a line makes strings, for that line only.

## The log store

Lines are kept in memory that is allocated once: by default 4,096 lines and 1 MiB of UTF-8 text, about 1.2 MB in all. When either fills up, the
oldest lines go first. Storing a line allocates nothing.

| Rule | |
| --- | --- |
| Long lines | A message and a trace keep at most 16 KiB each, cut at a whole character and flagged. |
| Repeats | A line equal to the one just before it (level, channel, markdown flag, message and trace) is counted on that line, which keeps the first and last time. Two lines that differ only past the cut count as equal. |
| Channels | Loggers with the same name are one channel. Past 1,024 channels the rest share one named `Other`. |
| Counts | Lines per level are counted, repeats included, and survive the store dropping old lines. Clearing resets them. |

## Tests

The EditMode tests are in `Tests/Editor`, the PlayMode tests in `Tests/Runtime`. Add `com.jakubslaby.chirp.console` to `testables` in the project's `Packages/manifest.json`. They expect the
`CHIRP` define and Chirp's Unity output to be registered.
