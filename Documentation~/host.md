[Back to the README](../README.md)

# The host

While it is open the console can ask the game to stand aside. Give it an `IConsoleHost`:

```csharp
internal sealed class PlaygroundHost : IConsoleHost
{
	private float m_TimeScale = 1;

	/// <summary>The game reads no input while this is true.</summary>
	public bool InputBlocked { get; private set; }

	public void SetInputBlocked(bool blocked) => InputBlocked = blocked;

	public void SetPaused(bool paused)
	{
		if (paused)
		{
			m_TimeScale = Time.timeScale;
			Time.timeScale = 0;
		}
		else
		{
			Time.timeScale = m_TimeScale;
		}
	}
}
```

```csharp
ChirpConsole.Host = new PlaygroundHost();
```

- Opening calls `SetInputBlocked(true)`, and `SetPaused(true)` when *Pause Game* is on. The game otherwise keeps running.
- The console undoes exactly what it did, on the same object: when it closes, when its object is destroyed, when the host is replaced or cleared, and
  when Play mode ends.
- The host is cleared when Play mode ends, so set it in every Play session.
- `Console/Pause Game` is in the registry only while a host is set.
- What a host throws is logged once and does not stop the console from opening or closing.
