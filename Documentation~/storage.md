[Back to the README](../README.md)

# Stored options

An option that names a storage keeps its value between sessions:

```csharp
[ConsoleOption(Storage = ConsoleStorage.PlayerPrefs, Release = true)]      // built in
internal static int Lives { get; set; } = 3;                               // stored.lives

[ConsoleOption(Storage = "cloud", ApplyAfterSceneLoad = true)]             // a storage the game registered
internal static float Volume = 1f;
```

| Moment | What happens |
| --- | --- |
| Start of the game, or of a Play session | The member's present value is remembered as its default, and a stored value, if there is one, is set on it. This happens after all assemblies are loaded and before the first scene, so read the value from `BeforeSceneLoad` on. |
| `ApplyAfterSceneLoad = true` | The same, after the first scene has loaded, for a value the scene would otherwise overwrite. |
| Registered later (an options object, or its storage) | The same, at once. |
| Changed in the console (tab, command line or hotkey) | Set, then written. Dragging a slider writes when it is let go. |
| Changed by game code | **Not written.** The console does not see it. `ConsoleRegistry.Save("stored.lives")` writes the present value. |
| *Reset* on the row, or `/reset <name>` | The default is set, and the stored value deleted. |
| The stored value no longer fits (the type changed, the enum name is gone, out of range) | Ignored with one warning. |

- The key is `chirp.console/` and the typed name, so renaming an entry loses its value. An enum is stored by name, a `bool` as 0 or 1.
- A storage is flushed when the console closes, when the application loses the focus or quits, and when Play mode ends; not with every change.
- With domain reload off, a static member that nothing sets back keeps last session's value. The default stays the one from the first session.

## A storage of the game's own

```csharp
internal sealed class CloudStorage : IConsoleOptionStorage
{
	private readonly Dictionary<string, ConsoleValue> m_Values = new Dictionary<string, ConsoleValue>();

	public bool TryRead(string key, ConsoleValueKind kind, out ConsoleValue value) => m_Values.TryGetValue(key, out value);

	public void Write(string key, in ConsoleValue value) => m_Values[key] = value;

	public void Delete(string key) => m_Values.Remove(key);

	public void Flush() { }
}
```

```csharp
ConsoleStorage.Register("cloud", new CloudStorage());
```

Implement `IConsoleOptionStorage` (`TryRead`, `Write`, `Delete`, `Flush`) and give it to `ConsoleStorage.Register(id, storage)`.
It is forgotten when Play mode ends, so register it in every session, from a startup method. A storage sees `int`, `float`, `bool` and `string` values; an
enum comes as the string of its name. When a stored value is not of the kind asked for, give one of another kind and the console ignores it with a
warning. What a storage throws is logged once, and the console goes on. A scene object cannot be stored.
