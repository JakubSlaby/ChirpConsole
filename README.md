# Chirp Console

An in-game console for [Chirp](https://github.com/JakubSlaby/Chirp). Press the backquote key in Play mode and the log opens over the game: one tight line
per log, and the full text of the selected one below. A toolbar narrows the log by level, channel and text, and a command line under the log runs the
game's own commands. An *Options* tab shows the same commands and options as controls, an option or command can have a hotkey, and an option can keep its
value between sessions. A *Performance* tab and a small overlay over the game show frame rate, memory and rendering figures.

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

Each Play session starts with an empty log. The console blocks the game's input only through a [host](#the-host).

The window has three tabs, *Logs* (the log and the command line), [*Options*](#the-options-tab) and [*Performance*](#performance). It opens on the tab it was closed on. The gear on
the title bar opens the console's own [settings](#the-consoles-settings).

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

## The command line

The field under the log has the keys when the console opens. Type a name and arguments and press Enter. The line and what it gave appear in the log on
the `Console` channel; those lines go straight into the console and never to Unity's log.

```text
> hits.damage 1.5
  Damage = 1.5
> help hits.damage
```

| Rule | |
| --- | --- |
| Line | `name argument argument`. Case is ignored in names. Quotes hold an argument with spaces, and `\"` is a quote as text. |
| Options | The name alone prints the value. With a value it is set, and the value it then has is printed. |
| `bool` | `true`, `false`, `on`, `off`, `1`, `0`. |
| Numbers | With a point as the decimal mark, whatever the system's language. `NaN` and infinity are refused, as is a number outside its `[ConsoleRange]`. |
| Enums | By name, case ignored. |
| Scene objects | By name or by path (`"Enemies/Grunt (3)"`), case ignored, inactive ones included. When a text is the path of an object, only paths count. Several matches are an error that lists the first five. |
| Arguments | Optional ones can be left out. Anything else that is missing, left over or out of range is an error that names the parameter and what it takes. |
| Errors | An unknown name suggests the nearest one. A command that throws is logged as any exception is. |

**A command that needs a scene object, typed without one, asks for it:** the list shows the fitting objects, and Enter or a click on one runs the command
on that very object, so two with the same name can be told apart here. Typing narrows the list. When a value still has to follow, the object's path goes
into the line instead.

| Key | |
| --- | --- |
| Tab | Takes the marked suggestion into the line. |
| F1 | Where a scene object is expected: opens the [object picker](#picking-an-object), as a click on *All objects…* under the suggestions does. |
| Up, Down | Move the mark while there are suggestions; otherwise go through the last 32 lines of this Play session. |
| Enter | Runs the line. It takes the marked suggestion instead when the arrows moved the mark, or when an object is asked for and the line does not name one. |
| Escape | Closes the suggestions. |

Suggestions are names that start with the text, then names with a part that does, then names that contain it, eight at most. With the name typed, they
show the command's parameters and the values of the argument at the end, where there are values to choose from: an enum, a `bool` or a scene object.

Built in, in every build that has the console: `help` lists everything, `help <name>` describes one, `clear` empties the log, and `reset <name>` sets a
[stored option](#storing-a-value) back to its default.

## The options tab

Every entry of the registry, in groups by the first part of its path. A group can be folded. The search keeps the rows whose typed name
or path contains the text, case ignored.

| Entry | Row |
| --- | --- |
| `bool` | A box. |
| `int`, `float` | A field, with a slider when `[ConsoleRange]` gives both ends. |
| `string`, enum, scene object | A field, a dropdown, a button that opens the picker. |
| Read-only option | Its value, as text. |
| Stored option | Its control and *Reset*, which sets the default and forgets the stored value. |
| Command | A field per parameter and *Run*. *Run* first asks for a scene object that is still missing. |

- A change takes effect at once and is written to the log as the command line writes it. Dragging a slider writes one line, when it is let go.
- Values are read four times a second while the tab is shown, and not at all otherwise. A field being typed into is left alone.
- A result, or an error, shows at the end of the row for two seconds. A getter that throws marks its row red, is logged once, and is not read again until
  the tab is shown again.
- Resting the pointer on a row shows its description and typed name.
- With more than 30 entries, the groups past the first 30 rows start folded, and a group's rows are made when it is first unfolded or searched.
- Escape closes the picker, else empties the search, else closes the console.

## Picking an object

The picker lists the objects of the loaded scenes that fit a parameter, each with its path, with a search field. *Inactive* (off at first) includes the
inactive ones. Up, Down and Enter, or a click, pick one; Escape closes it. A pick on the command line runs a command that was only waiting for it, and
otherwise puts the object's path into the line. It shows everything that fits, where the suggestions under the command line show eight.

## Hotkeys

```csharp
[ConsoleCommand("Time/Freeze", Hotkey = "Ctrl+F9")]
internal static void Freeze() => Time.timeScale = 0;

[ConsoleOption(Hotkey = "Ctrl+Shift+H")]
internal static bool DrawHits { get; set; }
```

A hotkey runs a command whose parameters are all optional, with their defaults, or flips a `bool` option. It works while the console is open or closed,
but not while a text field of the console has the keys. It needs the Input System package and an installed console.

| | |
| --- | --- |
| Written as | Modifiers `Ctrl`, `Shift`, `Alt`, `Cmd`, then one key, joined by `+`. The key is a name of the Input System's `Key` (`F9`, `H`, `Space`), a digit, or `` ` ``, `Esc`, `Return`, `Del`, `Up`, `Down`, `Left`, `Right`. |
| Modifiers | Exactly the ones named: `Ctrl+F9` does not fire on `Ctrl+Shift+F9`. `Cmd` is not `Ctrl`. |
| Refused, with a warning | A text that cannot be read, the key that opens the console (with any modifiers), and a hotkey that another entry already has: the first keeps it. |

## Performance

The *Performance* tab shows the figures with a graph of frame times and one of managed memory, the number of lines, dropped lines and text in use of
the log, and the lines at each level. The same frame figures can stay over the game in a small overlay, with the console closed: set
[`Console/Performance Overlay`](#the-consoles-settings), from the tab, the options tab or the command line
(`console.performance-overlay figures`). The overlay takes no pointer and no keys, blocks no input, does not count as the console being open, and is
drawn under the console's window. With the setting stored as on, it is there as soon as the console is installed, without ever being opened.

| Figure | Meaning |
| --- | --- |
| FPS, ms | The frames of the last quarter second, divided by their time. |
| avg | The same over the last 1,024 frames. |
| 1%, 0.1% | The same over the slowest 1% (and 0.1%) of the last 1,024 frames, and at least one frame. |
| Memory | *System Used*, *Total Used*, *GC Used* and *GC Reserved* of the profiler. |
| GC per frame, Main thread | The mean over the last quarter second. In the Editor the Editor's own allocations are in the first. |
| CPU, GPU | From `FrameTimingManager`, when the player has Frame Timing Stats on (the Editor always does). |

A figure the player does not have shows `n/a`.

Frame times are unscaled, so a paused game is measured too. The figures are written four times a second. Measuring starts with the tab or the overlay,
with empty graphs, and stops with them: with both off nothing is recorded and nothing runs each frame. The first two frames are left out, as they hold the
cost of putting the panel on screen. A bar of the frame graph is green from `Console/Green Fps` (60), yellow down to `Console/Red Fps` (30) and red below, on
whole frames per second. The graph holds up to 512 bars, at most one per unit of width, and its height steps between fixed levels.

Showing it allocates nothing, once UI Toolkit's renderer has settled.

**Cost**, on an Apple M4 in the Editor, over 1,200 frames each at about 500 frames a second, the game's player loop with a mostly empty scene:

| Overlay | Main thread time added per frame |
| --- | --- |
| Figures | about 0.03 ms |
| Figures and graph | about 0.10 ms |

That is the player loop, without the Editor's own submission of the draw calls. In the profiler's *Main Thread* total (1.9 ms a frame) neither could be
told from the noise of about 0.05 ms. It has not been measured in a player.

## The log store

Lines are kept in memory that is allocated once: by default 4,096 lines and 1 MiB of UTF-8 text, about 1.2 MB in all. When either fills up, the
oldest lines go first. Storing a line allocates nothing.

| Rule | |
| --- | --- |
| Long lines | A message and a trace keep at most 16 KiB each, cut at a whole character and flagged. |
| Repeats | A line equal to the one just before it (level, channel, markdown flag, message and trace) is counted on that line, which keeps the first and last time. Two lines that differ only past the cut count as equal. |
| Channels | Loggers with the same name are one channel. Past 1,024 channels the rest share one named `Other`. |
| Counts | Lines per level are counted, repeats included, and survive the store dropping old lines. Clearing resets them. |

## Commands and options

Mark a member, and it is an entry in the console's registry when the game starts, with no reflection: a Roslyn generator in the package writes the code
that adds it. They are run from the [command line](#the-command-line), the [options tab](#the-options-tab), a
[hotkey](#hotkeys), or from code through `ConsoleRegistry`.

An assembly needs a reference to `WhiteSparrow.Logging.Console.Commands` in its asmdef, and nothing else of the console. Code outside any asmdef has it already.
The namespace is `WhiteSparrow.Shared.Logging.Console`.

```csharp
internal static class HitOptions
{
	[ConsoleOption("Hits/Draw Casts", Description = "Draw every hit cast in the Scene view.")]
	internal static bool DrawCasts { get; set; }

	[ConsoleOption, ConsoleRange(0, 10)]
	internal static float Damage = 1f;                      // Hit/Damage

	[ConsoleCommand("Time/Set Scale")]
	internal static void SetScale(float scale = 1f) => Time.timeScale = scale;

	[ConsoleCommand("Health/Kill")]
	internal static void Kill(HealthBehaviour target) => target.Kill();
}
```

| Member | Becomes |
| --- | --- |
| Static method | A command, always there. |
| Static property or field | An option, always there. Without a setter that is `internal` or `public`, or `readonly` or `const`, it can only be read. |
| Instance member of a class with `[ConsoleOptions]` | The same, while an object of that class is registered. |

| | |
| --- | --- |
| Reach | The member, and every class it sits in, is `internal` or `public`. |
| Path | `Group/Label`; the group can have slashes of its own. Without one: the class's name without a trailing `Options` or `Commands`, and the member's name, both as words. |
| Typed name | Made from the path: `Hits/Draw Casts` is `hits.draw-casts`. Two entries cannot share one. |
| Types | `int`, `float`, `bool`, `string` and any enum. A command's parameter can also be a `GameObject` or a class derived from `MonoBehaviour`. |
| Parameters | Default values are kept. `[ConsoleRange(min, max)]` limits an `int` or `float`, option or parameter, in the console; the registry does not enforce it on code. |
| Result | Whatever a command returns is turned into text. |
| `Hotkey` | See [Hotkeys](#hotkeys). |
| `Storage`, `ApplyAfterSceneLoad` | See [Storing a value](#storing-a-value). |

### Options objects

A plain class with `[ConsoleOptions]` puts its instance members in the console while an object of it is registered:

```csharp
[ConsoleOptions("Spawner")]
internal sealed class SpawnerOptions
{
	[ConsoleOption, ConsoleRange(0, 500)]
	public int Count { get; set; } = 10;

	[ConsoleCommand]
	public void Respawn() { }
}

ConsoleRegistry.Register(options);                   // spawner.count, spawner.respawn
ConsoleRegistry.Register(other, "Spawner/South");    // a second object of the class needs a group of its own
ConsoleRegistry.Unregister(options);
```

- The path of an instance member is the part after the class's group. The group is the class's name, as above, when none is given; static members of the class use it too.
- `Register` throws when the object is registered already, its class is not marked, or a name is taken. From a `SubsystemRegistration` method it may run before
  the generated code of its assembly; the entries then appear once that has run, and a mistake is logged instead.
- **Every registered object is forgotten when Play mode ends**, as are the listeners of `ConsoleRegistry.Changed`. Register in every Play session.
- Never a `MonoBehaviour`. A command reaches a scene object by taking it as a parameter.

### Storing a value

An option that names a storage keeps its value between sessions:

```csharp
[ConsoleOption(Storage = ConsoleStorage.PlayerPrefs)]                  // built in
internal static bool DrawCasts { get; set; }

[ConsoleOption(Storage = "cloud", ApplyAfterSceneLoad = true)]         // ConsoleStorage.Register("cloud", new CloudStorage())
internal static float Volume = 1f;
```

| Moment | What happens |
| --- | --- |
| Start of the game, or of a Play session | The member's present value is remembered as its default, and a stored value, if there is one, is set on it. This happens after all assemblies are loaded and before the first scene, so read the value from `BeforeSceneLoad` on. |
| `ApplyAfterSceneLoad = true` | The same, after the first scene has loaded, for a value the scene would otherwise overwrite. |
| Registered later (an options object, or its storage) | The same, at once. |
| Changed in the console (tab, command line or hotkey) | Set, then written. Dragging a slider writes when it is let go. |
| Changed by game code | **Not written.** The console does not see it. `ConsoleRegistry.Save("hits.draw-casts")` writes the present value. |
| *Reset* on the row, or `reset <name>` | The default is set, and the stored value deleted. |
| The stored value no longer fits (the type changed, the enum name is gone, out of range) | Ignored with one warning. |

- The key is `chirp.console/` and the typed name, so renaming an entry loses its value. An enum is stored by name, a `bool` as 0 or 1.
- A storage is flushed when the console closes, when the application loses the focus or quits, and when Play mode ends; not with every change.
- With domain reload off, a static member that nothing sets back keeps last session's value. The default stays the one from the first session.

**Writing a storage:** implement `IConsoleOptionStorage` (`TryRead`, `Write`, `Delete`, `Flush`) and give it to `ConsoleStorage.Register(id, storage)`.
It is forgotten when Play mode ends, so register it in every session, from a startup method. A storage sees `int`, `float`, `bool` and `string` values; an
enum comes as the string of its name. When a stored value is not of the kind asked for, give one of another kind and the console ignores it with a
warning. What a storage throws is logged once, and the console goes on. A scene object cannot be stored.

### Builds

| | Editor, development build | Release build with `CHIRP_CONSOLE` | Release build |
| --- | --- | --- | --- |
| Entries with `Release = true` | yes | yes | no |
| Other entries | yes | no | no |
| `ConsoleRegistry.Register` | works | works | does nothing |

`CHIRP_CONSOLE` is a scripting define of the project. An entry that is left out is not in the registry; the marked member itself is still in the game's code.
A development build is one with `DEVELOPMENT_BUILD` defined, which Unity has marked as deprecated.

### Compile errors

| Error | When |
| --- | --- |
| `CHC001` | The member, a class it sits in, or an option's getter is not `internal` or `public`. |
| `CHC002` | A type that is not supported, or a `[ConsoleRange]` on something other than an `int` or `float`. |
| `CHC003` | An instance member in a class without `[ConsoleOptions]`. |
| `CHC004` | `[ConsoleOptions]` on a class derived from `UnityEngine.Object`, or on a static, abstract or generic one. |
| `CHC005` | Two entries in the assembly with the same typed name. Across assemblies the first one stays, with a warning. |
| `CHC006` | `Hotkey` on a command with a required parameter, or on an option that is not a `bool` that can be set. |
| `CHC007` | `Storage` on an option that cannot be set. |
| `CHC008` | A `ref`, `out` or `params` parameter, a generic method, a member of a generic class, an indexer, or a property's accessor. |

## The host

While it is open the console can ask the game to stand aside. Give it an `IConsoleHost`:

```csharp
internal sealed class GameConsoleHost : IConsoleHost
{
	public void SetInputBlocked(bool blocked) => PlayerInput.SetBlocked(this, blocked);
	public void SetPaused(bool paused) => Pause.Set(this, paused);
}

ChirpConsole.Host = new GameConsoleHost();
```

- Opening calls `SetInputBlocked(true)`, and `SetPaused(true)` when *Pause Game* is on. The game otherwise keeps running.
- The console undoes exactly what it did, on the same object: when it closes, when its object is destroyed, when the host is replaced or cleared, and
  when Play mode ends.
- The host is cleared when Play mode ends, so set it in every Play session.
- `Console/Pause Game` is in the registry only while a host is set.
- What a host throws is logged once and does not stop the console from opening or closing.

## The console's settings

In the group `Console`, kept in PlayerPrefs, and in every build that has the console. The gear on the title bar shows them.

| Option | Values | Default |
| --- | --- | --- |
| `Console/Time` | `Off`, `Clock` (time of day), `SinceLaunch` (seconds since the game started). Off gives the column to the message. | `Clock` |
| `Console/Pause Game` | on, off. There while a [host](#the-host) is set. | off |
| `Console/Performance Overlay` | `Off`, `Figures`, `FiguresAndGraph`. | `Off` |
| `Console/Overlay Corner` | `TopLeft`, `TopRight`, `BottomLeft`, `BottomRight`. | `TopRight` |
| `Console/Green Fps`, `Console/Red Fps` | The colour thresholds of the [frame graph](#performance), 1 to 240. | 60, 30 |
| `Console/Scale` | 0 follows the screen; otherwise 1 to 3 in quarter steps. A slider applies it when it is let go. No more is applied than leaves 360 units of height; the setting stays as set. | 0 |

## Tests

The EditMode tests are in `Tests/Editor`, the PlayMode tests in `Tests/Runtime`. Add `com.jakubslaby.chirp.console` to `testables` in the project's `Packages/manifest.json`. They expect the
`CHIRP` define and Chirp's Unity output to be registered. One test writes and deletes `chirp.console/test-only.value` in PlayerPrefs; the others use
storages in memory. While it is listed there, the tests' own entries, under `Chirp Tests`, are in the console too.

The generator's source is in `Generator~`, which Unity ignores, with tests of its own: `dotnet test Generator~/ConsoleGenerator.sln`, which needs the .NET 10 SDK. After an edit to it or to
`ConsoleNames.cs`, run `Generator~/build.sh` and commit the DLL. An EditMode test fails while the DLL is behind its source.
