using Unity.Scripting.LifecycleManagement;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The figures, and the graph of frame times, in a corner over the game, with the console open or closed. It takes no pointer and no keys, and is
	/// drawn under the console's window.
	/// </summary>
	internal sealed class PerformanceOverlay : VisualElement
	{
		private const string c_CornerClass = "chirp-overlay--";

		[NoAutoStaticsCleanup]
		private static readonly string[] s_CornerClasses =
		{
			c_CornerClass + "top-left",
			c_CornerClass + "top-right",
			c_CornerClass + "bottom-left",
			c_CornerClass + "bottom-right",
		};

		private readonly PerformanceMonitor m_Monitor;
		private readonly FigureText m_Text = new FigureText();
		private readonly Figure m_Fps = new Figure("FPS", 44);
		private readonly Figure m_FrameMs = new Figure("", 56);
		private readonly Figure m_Average = new Figure("avg", 30);
		private readonly Figure m_OnePercent = new Figure("1%", 30);
		private readonly Figure m_TenthPercent = new Figure("0.1%", 30);
		private readonly Figure m_Memory = new Figure("Memory", 60);
		private readonly Figure m_Gc = new Figure("GC", 52);
		private int m_Revision = -1;
		private OverlayCorner? m_Corner;

		public PerformanceOverlay(PerformanceMonitor monitor)
		{
			m_Monitor = monitor;
			name = "chirp-performance-overlay";
			AddToClassList("chirp-overlay");
			AddRow(m_Fps, m_FrameMs);
			AddRow(m_Average, m_OnePercent, m_TenthPercent);
			AddRow(m_Memory, m_Gc);
			Graph = new GraphElement(monitor.Frames.Frames, true);
			Add(Graph);
			this.Query<VisualElement>().ForEach(element => element.pickingMode = PickingMode.Ignore);
		}

		public GraphElement Graph { get; }

		/// <summary>Called once a frame while it is on screen.</summary>
		public void Tick()
		{
			OverlayCorner corner = ConsoleSettings.OverlayCorner;
			if (corner != m_Corner)
			{
				m_Corner = corner;
				for (int i = 0; i < s_CornerClasses.Length; i++)
					EnableInClassList(s_CornerClasses[i], i == (int)corner);
			}

			bool graph = ConsoleSettings.PerformanceOverlay == OverlayMode.FiguresAndGraph;
			Graph.style.display = graph ? DisplayStyle.Flex : DisplayStyle.None;
			if (graph)
				Graph.MarkDirtyRepaint();

			if (m_Revision == m_Monitor.Revision)
				return;

			m_Revision = m_Monitor.Revision;
			PerformanceFigures figures = m_Monitor.Figures;
			m_Fps.Set(m_Text.Clear().Rounded(figures.Fps));
			m_FrameMs.Set(m_Text.Clear().Tenths(figures.FrameMs, " ms"));
			m_Average.Set(m_Text.Clear().Rounded(figures.AverageFps));
			m_OnePercent.Set(m_Text.Clear().Rounded(figures.OnePercentLow));
			m_TenthPercent.Set(m_Text.Clear().Rounded(figures.TenthPercentLow));
			m_Memory.Set(m_Text.Clear().Megabytes(figures.TotalBytes));
			m_Gc.Set(m_Text.Clear().Megabytes(figures.GcUsedBytes));
		}

		private void AddRow(params Figure[] figures)
		{
			var row = new VisualElement();
			row.AddToClassList("chirp-overlay__row");
			foreach (Figure figure in figures)
				row.Add(figure);
			Add(row);
		}
	}
}
