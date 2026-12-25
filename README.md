# Chirp Console

An in-game console for [Chirp](https://github.com/JakubSlaby/Chirp). This version keeps the log in memory; it has no window yet.

## Installing

Needs Unity 6000.7 or later.

1. **Install Chirp first**, by Git URL, in the Package Manager: `https://github.com/JakubSlaby/Chirp.git#0.13.0` (or later). A package cannot name a Git
   URL as a dependency, so this step cannot be skipped.
2. Add this package the same way: `https://github.com/JakubSlaby/ChirpConsole.git`.

Chirp's channel calls are compiled out without the `CHIRP` scripting define. Without it only captured `Debug.Log` lines reach the console, and only
when Chirp's Unity output is registered.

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

The EditMode tests are in `Tests/Editor`. Add `com.jakubslaby.chirp.console` to `testables` in the project's `Packages/manifest.json`. They expect the
`CHIRP` define and Chirp's Unity output to be registered.
