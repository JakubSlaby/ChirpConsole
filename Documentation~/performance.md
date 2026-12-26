[Back to the README](../README.md)

# Performance

The *Performance* tab shows the figures with a graph of frame times and one of managed memory, the number of lines, dropped lines and text in use of
the log, and the lines at each level. The same frame figures can stay over the game in a small overlay, with the console closed: set
[`Console/Performance Overlay`](console.md#the-consoles-settings), from the tab, the options tab or the command line
(`/console.performance-overlay figures`). The overlay takes no pointer and no keys, blocks no input, does not count as the console being open, and is
drawn under the console's window. With the setting stored as on, it is there as soon as the console is installed, without ever being opened.

| Figure | Meaning |
| --- | --- |
| FPS, ms | The frames of the last quarter second, divided by their time. |
| avg | The same over the last 1,024 frames. |
| 1%, 0.1% | The same over the slowest 1% (and 0.1%) of the last 1,024 frames, and at least one frame. |
| Memory | *System Used*, *Total Used*, *GC Used* and *GC Reserved* of the profiler. |
| GC per frame, Main thread | The mean over the last quarter second. In the Editor the Editor's own allocations are in the first. |
| CPU, GPU | From `FrameTimingManager`, when the player has it: the Editor and a development player did with *Frame Timing Stats* off, a release player did not. |

A figure the player does not have shows `n/a`; [which those are](builds.md#which-performance-figures-a-player-has).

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
told from the noise of about 0.05 ms.

In a release player on the same Mac (1280 x 720, no frame limit, about 2,100 frames a second), the overlay with its graph could not be told from no
overlay: three rounds of 1,200 frames each gave 0.469 to 0.472 ms a frame without it and 0.460 to 0.463 ms with it.

The overlay sits 4 units from its corner and does not look at `Screen.safeArea`.
