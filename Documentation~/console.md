[Back to the README](../README.md)

# The window and the log

The console is one window with three tabs, *Logs* (the log and the [command line](commands.md#the-command-line)), [*Options*](commands.md#the-options-tab) and
[*Performance*](performance.md). It opens on the tab it was closed on. The gear on the title bar opens the console's own [settings](#the-consoles-settings).
Each Play session starts with an empty log. The console's panel has the sorting order 1000 (`ChirpConsoleSettings.SortingOrder`): a panel of the game with
a higher one is drawn over it. The console blocks the game's input only through a [host](host.md).

## The log

A row shows the time of day (or what [`Console/Time`](#the-consoles-settings) says), a bar in the colour of the level, the channel, the first line of the message, and how often it repeated (`x14`). Rich-text
tags and Chirp's markdown marks are taken out. A row shows at most 512 bytes.

- **Scrolling:** the wheel, the scroll bar, the arrow keys, Page Up, Page Down, Home and End. The list follows the newest line while it is at the end.
  Scrolled up, it stays on the same lines until they are dropped.
- **Selecting** a line shows all of it below: the full time, the message with its formatting, and the stack trace. *Copy* puts it on the clipboard as plain
  text. Chirp records a stack trace from `Assert` up, so other lines have none.
- **Size:** the panel scales with the screen's density, from 1 at 96 dpi to 3, and less where the screen would hold fewer than 360 units of height.
  [`Console/Scale`](#the-consoles-settings) sets it instead, within the same 360 units.

Chirp 0.13 passes on an exception's message but not its type, so that is what a row shows.

A new line allocates nothing, with or without a filter. The one exception is UI Toolkit's own renderer, which allocates 72-byte records while it is settling and less and less often
after that. Selecting a line makes strings, for that line only.

## Filtering and searching

| | |
| --- | --- |
| Levels | A button for each of Debug, Log, Info and Warning, and one Error button for Assert, Error and Exception. A click shows or hides; Alt and a click leaves only that one. A captured `Debug.Log` line is at the Debug level. |
| Counts | On each button: the lines at that level since the log was last cleared, repeats and dropped lines included. The filter does not change them. |
| Channels | *Channels* lists the channels seen so far, by name, each with a box, under *All* and *None*. *Default* stands for lines of no channel. A channel first seen later is shown. |
| Search | Lines whose message or channel name contains the text. Ctrl+F or Cmd+F goes to the search of the open tab. |
| Escape | On *Logs*: closes the command line's suggestions if they are open, else the channel menu, else empties the search, else closes the console. |
| Clear | Forgets every line. |

The search ignores case for the ASCII letters only; other letters match only as written. It does not look in stack traces. It reads the message as it was
logged, so rich-text tags and markdown marks are part of it (`**Sword** landed` is not found by `sword landed`), and a match may lie past what a row
shows. Up to 128 characters are used.

When nothing passes, the list says *No lines match*, with a *Reset filters* button. A selected line stays selected while it is hidden, and is brought back
into view when the filter lets it through again, if it was in view before. Filters last for the Play session.

## The console's settings

In the group `Console`, kept in PlayerPrefs, and in every build that has the console. The gear on the title bar shows them.

| Option | Values | Default |
| --- | --- | --- |
| `Console/Time` | `Off`, `Clock` (time of day), `SinceLaunch` (seconds since the game started). Off gives the column to the message. | `Clock` |
| `Console/Pause Game` | on, off. There while a [host](host.md) is set. | off |
| `Console/Performance Overlay` | `Off`, `Figures`, `FiguresAndGraph`. | `Off` |
| `Console/Overlay Corner` | `TopLeft`, `TopRight`, `BottomLeft`, `BottomRight`. | `TopRight` |
| `Console/Green Fps`, `Console/Red Fps` | The colour thresholds of the [frame graph](performance.md), 1 to 240. | 60, 30 |
| `Console/Scale` | 0 follows the screen; otherwise 1 to 3 in quarter steps. A slider applies it when it is let go. No more is applied than leaves 360 units of height; the setting stays as set. | 0 |

## The log store

Lines are kept in memory that is allocated once: by default 4,096 lines and 1 MiB of UTF-8 text, about 1.2 MB in all. When either fills up, the
oldest lines go first. Storing a line allocates nothing.

| Rule | |
| --- | --- |
| Long lines | A message and a trace keep at most 16 KiB each, cut at a whole character and flagged. |
| Repeats | A line equal to the one just before it (level, channel, markdown flag, message and trace) is counted on that line, which keeps the first and last time. Two lines that differ only past the cut count as equal. |
| Channels | Loggers with the same name are one channel. Past 1,024 channels the rest share one named `Other`. |
| Counts | Lines per level are counted, repeats included, and survive the store dropping old lines. Clearing resets them. |
