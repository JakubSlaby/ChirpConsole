using UnityEngine;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The console's object in the scene: a <see cref="UIDocument"/> that outlives scene loads, with the window and the performance overlay. Made on
	/// first use and disabled while the console is closed and the overlay off, so that it then draws, updates and measures nothing.
	/// </summary>
	[AddComponentMenu("")]
	[RequireComponent(typeof(UIDocument))]
	internal sealed class ConsoleBehaviour : MonoBehaviour
	{
		private const string c_PanelPath = "ChirpConsole/ChirpConsolePanel";
		private const float c_ReferenceDpi = 96;
		private const float c_MinScale = 1;
		private const float c_MaxScale = 3;
		private const float c_ScaleStep = 0.25f;
		private const float c_MinHeight = 360;

		private UIDocument m_Document;
		private PanelSettings m_Panel;
		private bool m_ShowsWindow;

		/// <summary>The window. It is kept while closed; the document makes a new root each time it is enabled.</summary>
		public ConsoleWindow Window { get; private set; }

		/// <summary>The figures over the game, on the panel only while the option says so.</summary>
		public PerformanceOverlay Overlay { get; private set; }

		/// <summary>What measures for the overlay and the Performance tab.</summary>
		public PerformanceMonitor Monitor { get; private set; }

		/// <summary>Makes the object, still disabled.</summary>
		public static ConsoleBehaviour Create(LogStore store, float sortingOrder)
		{
			var target = new GameObject("Chirp Console");
			target.SetActive(false);
			DontDestroyOnLoad(target);

			ConsoleBehaviour behaviour = target.AddComponent<ConsoleBehaviour>();
			behaviour.Monitor = new PerformanceMonitor();
			behaviour.Window = new ConsoleWindow(store, behaviour.Monitor);
			behaviour.Overlay = new PerformanceOverlay(behaviour.Monitor);
			// A copy: writing the scale or the order to the asset itself would change it on disk in the Editor.
			behaviour.m_Panel = Instantiate(Resources.Load<PanelSettings>(c_PanelPath));
			behaviour.m_Panel.name = target.name;
			behaviour.m_Panel.sortingOrder = sortingOrder;
			behaviour.m_Document = target.GetComponent<UIDocument>();
			behaviour.m_Document.panelSettings = behaviour.m_Panel;
			behaviour.ApplyScale();
			return behaviour;
		}

		/// <summary>Puts the window on screen.</summary>
		public void ShowWindow()
		{
			m_ShowsWindow = true;
			if (!gameObject.activeSelf)
			{
				gameObject.SetActive(true);
				return;
			}

			m_Document.rootVisualElement.Add(Window);
			Window.OnOpened();
		}

		/// <summary>Takes the window off the screen. The object stays enabled until <see cref="Apply"/>.</summary>
		public void HideWindow()
		{
			m_ShowsWindow = false;
			Window.OnClosing();
			Window.RemoveFromHierarchy();
		}

		/// <summary>Enables or disables the object, and puts the overlay on the panel or takes it off, by what is to be shown now.</summary>
		public void Apply()
		{
			gameObject.SetActive(m_ShowsWindow || WantsOverlay);
			if (isActiveAndEnabled)
				ApplyOverlay();
		}

		private static bool WantsOverlay => ConsoleSettings.PerformanceOverlay != OverlayMode.Off;

		/// <summary>
		/// The panel scale for a screen: 1 at 96 dpi, in quarter steps, between 1 and 3, and never so large that fewer than 360 units fit its height.
		/// </summary>
		/// <remarks>
		/// The height counts because a density alone says nothing about the size: a small Game view on a dense monitor reports the monitor's.
		/// </remarks>
		/// <param name="dpi">The density; 0 when it is not known.</param>
		/// <param name="height">The screen's height in pixels.</param>
		public static float ScaleFor(float dpi, int height)
		{
			float scale = Mathf.Round(dpi / c_ReferenceDpi / c_ScaleStep) * c_ScaleStep;
			return Mathf.Clamp(Mathf.Min(scale, LargestScaleFor(height)), c_MinScale, c_MaxScale);
		}

		/// <summary>The scale a stored <c>Console/Scale</c> is applied at on a screen: the same, but never so large that fewer than 360 units fit.</summary>
		/// <param name="scale">The setting, from 1 to 3.</param>
		/// <param name="height">The screen's height in pixels.</param>
		public static float LimitScale(float scale, int height) => Mathf.Max(c_MinScale, Mathf.Min(scale, LargestScaleFor(height)));

		// In quarter steps, so that the limit is a scale the setting can have.
		private static float LargestScaleFor(int height) => Mathf.Floor(height / c_MinHeight / c_ScaleStep) * c_ScaleStep;

		private void OnEnable()
		{
			ApplyScale();
			VisualElement root = m_Document.rootVisualElement;
			// Or the root itself, the size of the screen, could take the pointer from the game.
			root.pickingMode = PickingMode.Ignore;
			if (m_ShowsWindow)
			{
				root.Add(Window);
				Window.OnOpened();
			}

			ApplyOverlay();
		}

		// Late, so that what the game logged in this frame is on screen in this frame.
		private void LateUpdate()
		{
			ApplyScale();
			bool open = ChirpConsole.IsOpen;
			bool overlay = WantsOverlay;
			Monitor.SetRunning(overlay || (open && Window.Current == Window.Performance));
			Monitor.Sample(Time.unscaledDeltaTime);
			if (open)
				Window.Tick();
			if (overlay)
				Overlay.Tick();
		}

		private void OnDisable()
		{
			m_ShowsWindow = false;
			Overlay.RemoveFromHierarchy();
			Monitor.SetRunning(false);
			ChirpConsole.OnWindowDisabled();
		}

		private void ApplyOverlay()
		{
			if (!WantsOverlay)
			{
				Overlay.RemoveFromHierarchy();
				return;
			}

			if (Overlay.parent == null)
			{
				// First, so that the window is drawn over it.
				m_Document.rootVisualElement.Insert(0, Overlay);
				Overlay.Tick();
			}
		}

		private void OnDestroy()
		{
			Monitor?.Dispose();
			if (m_Panel != null)
				Destroy(m_Panel);
		}

		private bool IsDragging()
		{
			IPanel panel = Window.panel;
			if (panel == null)
				return false;

			for (int pointer = 0; pointer < PointerId.maxPointers; pointer++)
			{
				if (panel.GetCapturingElement(pointer) != null)
					return true;
			}

			return false;
		}

		private void ApplyScale()
		{
			// Not under a drag: the slider of the scale would move away from the pointer that sets it.
			if (IsDragging())
				return;

			// What tests set comes first, then Console/Scale, then the screen.
			float scale =
				ChirpConsole.ScaleOverride > 0 ? ChirpConsole.ScaleOverride
				: ConsoleSettings.Scale > 0 ? LimitScale(ConsoleSettings.Scale, Screen.height)
				: ScaleFor(Screen.dpi, Screen.height);
			if (!Mathf.Approximately(m_Panel.scale, scale))
				m_Panel.scale = scale;
		}
	}
}
