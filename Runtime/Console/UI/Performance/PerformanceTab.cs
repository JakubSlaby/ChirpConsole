using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The figures in full with a graph of frame times and one of managed memory, the figures of the log store, and the controls of the overlay.
	/// The controls run the console's own options, as the Options tab does.
	/// </summary>
	/// <remarks>It is beside the log and never around it: each field listens for its own changes only.</remarks>
	internal sealed class PerformanceTab : ConsoleTab
	{
		private const string c_OnClass = "chirp-performance__choice--on";

		[NoAutoStaticsCleanup]
		private static readonly List<string> s_Corners = new List<string> { "Top left", "Top right", "Bottom left", "Bottom right" };

		private readonly LogStore m_Store;
		private readonly PerformanceMonitor m_Monitor;
		private readonly FigureText m_Text = new FigureText();

		private readonly Figure m_Fps = new Figure("FPS", 40);
		private readonly Figure m_FrameMs = new Figure("", 56);
		private readonly Figure m_Average = new Figure("avg", 30);
		private readonly Figure m_OnePercent = new Figure("1%", 30);
		private readonly Figure m_TenthPercent = new Figure("0.1%", 30);
		private readonly Figure m_System = new Figure("Memory system", 62);
		private readonly Figure m_Total = new Figure("used", 62);
		private readonly Figure m_GcUsed = new Figure("GC used", 62);
		private readonly Figure m_GcReserved = new Figure("GC reserved", 62);
		private readonly Figure m_GcPerFrame = new Figure("GC per frame", 62);
		private readonly Figure m_DrawCalls = new Figure("Draw calls", 44);
		private readonly Figure m_SetPass = new Figure("SetPass", 36);
		private readonly Figure m_MainThread = new Figure("Main thread", 52);
		private readonly Figure m_Cpu = new Figure("CPU", 52);
		private readonly Figure m_Gpu = new Figure("GPU", 52);
		private readonly Figure m_Lines = new Figure("Log lines", 44);
		private readonly Figure m_Dropped = new Figure("dropped", 52);
		private readonly Figure m_TextUsed = new Figure("text", 36);
		private readonly Figure m_DebugLines = new Figure("debug", 44);
		private readonly Figure m_LogLines = new Figure("log", 44);
		private readonly Figure m_InfoLines = new Figure("info", 44);
		private readonly Figure m_WarningLines = new Figure("warning", 44);
		private readonly Figure m_ErrorLines = new Figure("error", 44);

		private readonly Button[] m_Modes = new Button[3];
		private readonly DropdownField m_Corner;
		private readonly IntegerField m_Green;
		private readonly IntegerField m_Red;
		private OverlayMode? m_ShownMode;
		private OverlayCorner? m_ShownCorner;
		private int m_ShownGreen;
		private int m_ShownRed;
		private int m_Revision = -1;
		private bool m_TakeFocus;

		public PerformanceTab(LogStore store, PerformanceMonitor monitor)
		{
			m_Store = store;
			m_Monitor = monitor;
			name = "chirp-console-performance";
			AddToClassList("chirp-performance");
			// It takes the keys, so that Escape reaches the window.
			focusable = true;

			var scroll = new ScrollView(ScrollViewMode.Vertical) { focusable = false };
			scroll.AddToClassList("chirp-performance__scroll");
			Add(scroll);

			AddRow(scroll, m_Fps, m_FrameMs, m_Average, m_OnePercent, m_TenthPercent);
			FrameGraph = new GraphElement(monitor.Frames.Frames, true);
			FrameGraph.AddToClassList("chirp-performance__frames");
			scroll.Add(FrameGraph);
			AddRow(scroll, m_System, m_Total, m_GcUsed, m_GcReserved);
			MemoryGraph = new GraphElement(monitor.Memory, false);
			MemoryGraph.AddToClassList("chirp-performance__memory");
			scroll.Add(MemoryGraph);
			AddRow(scroll, m_GcPerFrame, m_DrawCalls, m_SetPass);
			AddRow(scroll, m_MainThread, m_Cpu, m_Gpu);
			AddRow(scroll, m_Lines, m_Dropped, m_TextUsed);
			AddRow(scroll, m_DebugLines, m_LogLines, m_InfoLines, m_WarningLines, m_ErrorLines);

			VisualElement controls = AddRow(scroll);
			controls.AddToClassList("chirp-performance__controls");
			controls.Add(Caption("Overlay"));
			AddMode(controls, OverlayMode.Off, "Off");
			AddMode(controls, OverlayMode.Figures, "Figures");
			AddMode(controls, OverlayMode.FiguresAndGraph, "Figures and graph");

			controls.Add(Caption("Corner"));
			m_Corner = new DropdownField { name = "chirp-console-overlay-corner", choices = s_Corners };
			m_Corner.AddToClassList("chirp-performance__corner");
			m_Corner.RegisterValueChangedCallback(_ => Run("console.overlay-corner", ConsoleValue.FromEnum(m_Corner.index)));
			controls.Add(m_Corner);

			m_Green = AddThreshold(controls, "Green from", "chirp-console-green-fps", "console.green-fps");
			m_Red = AddThreshold(controls, "Red under", "chirp-console-red-fps", "console.red-fps");
		}

		public override string Title => "Performance";

		public GraphElement FrameGraph { get; }
		public GraphElement MemoryGraph { get; }

		public override void OnShown()
		{
			m_TakeFocus = true;
			m_Revision = -1;
		}

		public override void Tick()
		{
			if (m_TakeFocus)
			{
				m_TakeFocus = false;
				Focus();
			}

			ShowSettings();
			FrameGraph.MarkDirtyRepaint();
			MemoryGraph.MarkDirtyRepaint();
			if (m_Revision == m_Monitor.Revision)
				return;

			m_Revision = m_Monitor.Revision;
			ShowFigures(m_Monitor.Figures);
			ShowLog();
		}

		private void ShowFigures(in PerformanceFigures figures)
		{
			m_Fps.Set(m_Text.Clear().Rounded(figures.Fps));
			m_FrameMs.Set(m_Text.Clear().Tenths(figures.FrameMs, " ms"));
			m_Average.Set(m_Text.Clear().Rounded(figures.AverageFps));
			m_OnePercent.Set(m_Text.Clear().Rounded(figures.OnePercentLow));
			m_TenthPercent.Set(m_Text.Clear().Rounded(figures.TenthPercentLow));
			m_System.Set(m_Text.Clear().Megabytes(figures.SystemBytes));
			m_Total.Set(m_Text.Clear().Megabytes(figures.TotalBytes));
			m_GcUsed.Set(m_Text.Clear().Megabytes(figures.GcUsedBytes));
			m_GcReserved.Set(m_Text.Clear().Megabytes(figures.GcReservedBytes));
			m_GcPerFrame.Set(m_Text.Clear().Bytes(figures.GcPerFrameBytes));
			m_DrawCalls.Set(m_Text.Clear().Whole(figures.DrawCalls));
			m_SetPass.Set(m_Text.Clear().Whole(figures.SetPassCalls));
			m_MainThread.Set(m_Text.Clear().Tenths(figures.MainThreadMs, " ms"));
			m_Cpu.Set(m_Text.Clear().Tenths(figures.CpuMs, " ms"));
			m_Gpu.Set(m_Text.Clear().Tenths(figures.GpuMs, " ms"));
		}

		private void ShowLog()
		{
			m_Store.GetRange(out _, out int count);
			m_Lines.Set(m_Text.Clear().Whole(count));
			m_Dropped.Set(m_Text.Clear().Whole(m_Store.Dropped));
			m_TextUsed.Set(m_Text.Clear().Whole(m_Store.TextBytesInUse * 100L / m_Store.TextCapacity).Add(" %"));

			long errors = m_Store.GetLevelCount(LogLevel.Assert) + m_Store.GetLevelCount(LogLevel.Error) + (long)m_Store.GetLevelCount(LogLevel.Exception);
			m_DebugLines.Set(m_Text.Clear().Whole(m_Store.GetLevelCount(LogLevel.Debug)));
			m_LogLines.Set(m_Text.Clear().Whole(m_Store.GetLevelCount(LogLevel.Log)));
			m_InfoLines.Set(m_Text.Clear().Whole(m_Store.GetLevelCount(LogLevel.Info)));
			m_WarningLines.Set(m_Text.Clear().Whole(m_Store.GetLevelCount(LogLevel.Warning)));
			m_ErrorLines.Set(m_Text.Clear().Whole(errors));
		}

		// Read rather than announced, so that a change from the command line or from game code is seen too.
		private void ShowSettings()
		{
			OverlayMode mode = ConsoleSettings.PerformanceOverlay;
			if (mode != m_ShownMode)
			{
				m_ShownMode = mode;
				for (int i = 0; i < m_Modes.Length; i++)
					m_Modes[i].EnableInClassList(c_OnClass, i == (int)mode);
			}

			OverlayCorner corner = ConsoleSettings.OverlayCorner;
			if (corner != m_ShownCorner)
			{
				m_ShownCorner = corner;
				m_Corner.SetValueWithoutNotify(s_Corners[(int)corner]);
			}

			ShowThreshold(m_Green, ConsoleSettings.GreenFps, ref m_ShownGreen);
			ShowThreshold(m_Red, ConsoleSettings.RedFps, ref m_ShownRed);
		}

		private static void ShowThreshold(IntegerField field, int value, ref int shown)
		{
			if (value == shown)
				return;

			shown = value;
			field.SetValueWithoutNotify(value);
		}

		private void Run(string typedName, ConsoleValue value)
		{
			if (ConsoleRegistry.TryGet(typedName, out ConsoleEntry entry))
				ChirpConsole.Run(entry, value);
		}

		private void AddMode(VisualElement row, OverlayMode mode, string text)
		{
			var button = new Button(() => Run("console.performance-overlay", ConsoleValue.FromEnum((long)mode)))
			{
				name = "chirp-console-overlay-" + mode.ToString().ToLowerInvariant(),
				text = text,
				focusable = false,
			};
			button.AddToClassList("chirp-console__button");
			row.Add(button);
			m_Modes[(int)mode] = button;
		}

		private IntegerField AddThreshold(VisualElement row, string title, string fieldName, string typedName)
		{
			row.Add(Caption(title));
			var field = new IntegerField { name = fieldName, isDelayed = true };
			field.AddToClassList("chirp-performance__threshold");
			field.RegisterValueChangedCallback(evt =>
			{
				Run(typedName, ConsoleValue.From(evt.newValue));
				// What was typed may not be what the option took.
				m_ShownGreen = m_ShownRed = 0;
			});
			row.Add(field);
			return field;
		}

		private static Label Caption(string text)
		{
			var label = new Label(text) { enableRichText = false };
			label.AddToClassList("chirp-figure__title");
			return label;
		}

		private static VisualElement AddRow(VisualElement parent, params Figure[] figures)
		{
			var row = new VisualElement();
			row.AddToClassList("chirp-performance__row");
			foreach (Figure figure in figures)
				row.Add(figure);
			parent.Add(row);
			return row;
		}
	}
}
