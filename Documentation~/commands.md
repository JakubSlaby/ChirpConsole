[Back to the README](../README.md)

# Commands and options

Mark a member, and it is an entry in the console's registry when the game starts, with no reflection: a Roslyn generator in the package writes the code
that adds it. They are run from the [command line](#the-command-line), the [options tab](#the-options-tab), a
[hotkey](#hotkeys), or from code through `ConsoleRegistry`.

An assembly needs a reference to `WhiteSparrow.Logging.Console.Commands` in its asmdef, and nothing else of the console. Code outside any asmdef has it already.
The namespace is `WhiteSparrow.Shared.Logging.Console`. `HealthBehaviour` is a `MonoBehaviour` of the game.

```csharp
internal static class HitOptions
{
	[ConsoleOption("Hits/Draw Casts", Description = "Draw every hit cast in the Scene view.")]
	internal static bool DrawCasts { get; set; }

	[ConsoleOption(Release = true), ConsoleRange(0, 10)]
	internal static float Damage = 1f;                      // Hit/Damage

	[ConsoleCommand("Time/Set Scale", Release = true)]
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
| Types | `int`, `float`, `bool`, `string` and any enum. A command's parameter can also be a `GameObject` or a class derived from `MonoBehaviour`; an option cannot. |
| Parameters | Default values are kept. `[ConsoleRange(min, max)]` limits an `int` or `float`, option or parameter, in the console; the registry does not enforce it on code. |
| Result | Whatever a command returns is turned into text. |
| `Hotkey` | See [Hotkeys](#hotkeys). |
| `Storage`, `ApplyAfterSceneLoad` | See [Storing a value](storage.md). |

## Options objects

A plain class with `[ConsoleOptions]` puts its instance members in the console while an object of it is registered:

```csharp
[ConsoleOptions("Spawner")]
internal sealed class SpawnerOptions
{
	[ConsoleOption(Release = true), ConsoleRange(0, 500)]
	public int Count { get; set; } = 10;

	[ConsoleCommand]
	public void Respawn() { }
}
```

```csharp
ConsoleRegistry.Register(m_Spawner);                             // spawner.count, spawner.respawn
ConsoleRegistry.Register(m_SouthSpawner, "Spawner/South");       // a second object of the class needs a group of its own
```

```csharp
ConsoleRegistry.Unregister(m_Spawner);
ConsoleRegistry.Unregister(m_SouthSpawner);
```

- The path of an instance member is the part after the class's group. The group is the class's name, as above, when none is given; static members of the class use it too.
- `Register` throws when the object is registered already, its class is not marked, or a name is taken. From a `SubsystemRegistration` method it may run before
  the generated code of its assembly; the entries then appear once that has run, and a mistake is logged instead.
- **Every registered object is forgotten when Play mode ends**, as are the listeners of `ConsoleRegistry.Changed`. Register in every Play session.
- Never a `MonoBehaviour`. A command reaches a scene object by taking it as a parameter.

## Compile errors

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

## The command line

The field under the log has the keys when the console opens. Type `/`, and every command and option is listed; go on with a name and arguments and press Enter. The line and what it gave appear in the log on
the `Console` channel; those lines go straight into the console and never to Unity's log.

```text
> /hit.damage 1.5
  Damage = 1.5
> /help hit.damage
```

| Rule | |
| --- | --- |
| Line | `/name argument argument`. A line without the slash runs too, but nothing is suggested for it. Case is ignored in names. Quotes hold an argument with spaces, and `\"` is a quote as text. |
| Options | The name alone prints the value. With a value it is set, and the value it then has is printed. |
| `bool` | `true`, `false`, `on`, `off`, `1`, `0`. |
| Numbers | With a point as the decimal mark, whatever the system's language. `NaN` and infinity are refused, as is a number outside its `[ConsoleRange]`. |
| Enums | By name, case ignored. |
| Scene objects | By name or by path (`"Enemies/Grunt (3)"`), case ignored, inactive ones included. When a text is the path of an object, only paths count. Several matches are an error that lists the first five. |
| Arguments | Optional ones can be left out. Anything else that is missing, left over or out of range is an error that names the parameter and what it takes. |
| Errors | An unknown name suggests the nearest one. A command that throws is logged as any exception is. |

**The tip**, right over the field, shows the command's parameters with the one being typed standing out, and what Tab fills in for it.

**A scene object is searched for with Tab.** The loaded scenes are not looked through before that. What is typed of the argument is the filter, by name and
by path; with nothing typed, everything that fits is listed. Typing on narrows the list, and a second Tab takes the marked object's path into the line. The
search ends with its argument, or with Escape. Enter or a click on an object runs the command on that very object, so two with the same name can be told
apart here. When a value still has to follow, or the parameter is optional, the object's path goes into the line instead.

A command that needs a scene object and is run without one asks for it: the search starts by itself.

| Key | |
| --- | --- |
| Tab | Takes the marked suggestion into the line. Where a scene object is expected and nothing is listed yet, searches the scene. After Escape, brings the suggestions back. |
| F1 | Where a scene object is expected: opens the [object picker](#picking-an-object), as a click on *Object picker…* under the found objects does. |
| Up, Down | Move the mark while there are suggestions; otherwise go through the last 32 lines of this Play session. |
| Enter | Runs the line. It takes the marked suggestion instead when the arrows moved the mark, or when the scene was searched and the line does not name an object. |
| Escape | Closes the suggestions and the tip. |

Suggestions are names that start with the text, then names with a part that does, then names that contain it. Eight are on screen at a time; the arrows and
the wheel reach the rest. With the name typed, they are the values of the argument at the end, where there are values to choose from: an enum or a `bool`
at once, a scene object after Tab.

Built in, in every build that has the console: `/help` lists everything, `/help <name>` describes one, `/clear` empties the log, and `/reset <name>` sets a
[stored option](storage.md) back to its default.

## The options tab

Every entry of the registry, in groups by the first part of its path. A group can be folded. The search keeps the rows whose typed name
or path contains the text, case ignored.

| Entry | Row |
| --- | --- |
| `bool` | A box. |
| `int`, `float` | A field, with a slider when `[ConsoleRange]` gives both ends. |
| `string`, enum | A field, a dropdown. A scene object parameter of a command has a button that opens the picker. |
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
otherwise puts the object's path into the line.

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
