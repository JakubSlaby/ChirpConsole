[Back to the README](../README.md)

# Builds

## What each kind of build has

| | Editor, development build | Release build with `CHIRP_CONSOLE` | Release build |
| --- | --- | --- | --- |
| Log, performance, settings | yes | yes | no |
| Entries with `Release = true` | yes | yes | no |
| Other entries | yes | no | no |
| `ChirpConsole.Install()`, `Open()`, `Toggle()` | work | work | compile, and do nothing |
| `ChirpConsole.IsAvailable` | true | true | false |
| Backquote and hotkeys | work | work | nothing listens |
| `ConsoleRegistry.Register` | works | works | does nothing |

`CHIRP_CONSOLE` is a scripting define of the project (*Project Settings > Player > Scripting Define Symbols*). A development build is one with
`DEVELOPMENT_BUILD` defined, which Unity has marked as deprecated.

- In a release build without the define, nothing is installed as a Chirp output and no object is made. `ChirpConsole.Host` and `ConsoleStorage.Register`
  keep what they are given and nothing uses it.
- An entry that is left out is not in the registry, and nothing in the console refers to it. The marked method itself is still in the game's assembly
  unless Unity's code stripping removes it.
- The package's code and its `Resources` folder are part of every build, the console or not. See [Size](#size).
- Use `ChirpConsole.IsAvailable` to hide a button of your own that opens the console.
- In a development build Unity's own *Development Console* also opens over the game at the first error. `Debug.developerConsoleEnabled = false` stops it.

## What has been tried

macOS players for Apple silicon, built by Unity 6000.7.0f1 with IL2CPP and High managed stripping, one of each column above. In the first two the
console opened with backquote (pressed by a script through the Input System), showed lines from the main thread and worker threads, and ran commands
typed into it. In the release build nothing opened. A stored option was kept from one run to the next and set before the first scene, and the overlay
came up from its stored setting without the console being opened. The entry of a package assembly that nothing refers to was in the release player with
`CHIRP_CONSOLE`. No other platform, and no Mono player, has been tried.

## Code stripping

Unity leaves an assembly out of a player when nothing refers to it: no scene, no asset, no other code. A startup method does not count as a reference
in an asmdef that is **in a package**. The console finds your entries through such a method, so it keeps those assemblies itself:

- The generated code of an assembly with entries carries `[assembly: AlwaysLinkAssembly]`, so a package that holds only `[ConsoleCommand]`s or static
  `[ConsoleOption]`s, and that nothing else refers to, has them in the player. There is nothing to add by hand.
- It is there only in the builds where the assembly has something to add. An assembly with a `Release = true` entry or a `[ConsoleOptions]` class is kept
  in the Editor, development builds and release builds with `CHIRP_CONSOLE`. One with development entries only is not kept in any release build, and a
  release build without `CHIRP_CONSOLE` keeps none, so Unity can still leave them out.
- An assembly that declares the attribute itself gets no second one.
- The console's own key assembly has no entries and carries the attribute by hand, so backquote and hotkeys work with no code of yours referring to it.

The attribute keeps the assembly, not everything in it: code that nothing calls is still stripped. No `link.xml` and no `[Preserve]` was needed.

## Which performance figures a player has

| Figure | Development player | Release player |
| --- | --- | --- |
| FPS, frame times, lows | yes | yes |
| Memory: *System Used*, *Total Used*, *GC Used*, *GC Reserved* | yes | yes |
| Draw calls, SetPass calls, main thread | yes | yes |
| GC per frame | yes | `n/a` |
| CPU and GPU time | yes, with *Frame Timing Stats* off | `n/a` with *Frame Timing Stats* off |

A release player with *Frame Timing Stats* on has not been tried. In the development player, at 0.29 ms a frame, CPU time read 0.25 ms and GPU time
0.30 ms.

## Size

The app of a release build with one scene, in one project that has other packages too. Only the difference between the rows means anything.

| Release build | Bytes | Against the first |
| --- | --- | --- |
| Without `CHIRP_CONSOLE` | 136,026,630 | |
| With `CHIRP_CONSOLE` | 136,068,742 | +42,112 (41 KiB) |
| Without `CHIRP_CONSOLE`, the package's `Resources` folder taken out | 135,317,922 | -708,708 (692 KiB) |

So the `Resources` folder (the panel settings, the style sheet, and the UI Toolkit theme and font data they bring along) adds about **0.7 MB** to a release
build that has no console. The package does not take it out. What the package's code adds to such a build has not been measured.
