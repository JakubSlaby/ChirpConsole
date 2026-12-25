using UnityEngine;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The console's object in the scene: a <see cref="UIDocument"/> that outlives scene loads. Made on first open and disabled while the console is
	/// closed, so a closed console draws and updates nothing.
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

		private UIDocument m_Document;
		private PanelSettings m_Panel;

		/// <summary>The window. It is kept while closed; the document makes a new root each time it is enabled.</summary>
		public ConsoleWindow Window { get; private set; }

		/// <summary>Makes the object, still disabled.</summary>
		public static ConsoleBehaviour Create(LogStore store, float sortingOrder)
		{
			var target = new GameObject("Chirp Console");
			target.SetActive(false);
			DontDestroyOnLoad(target);

			ConsoleBehaviour behaviour = target.AddComponent<ConsoleBehaviour>();
			behaviour.Window = new ConsoleWindow(store);
			// A copy: writing the scale or the order to the asset itself would change it on disk in the Editor.
			behaviour.m_Panel = Instantiate(Resources.Load<PanelSettings>(c_PanelPath));
			behaviour.m_Panel.name = target.name;
			behaviour.m_Panel.sortingOrder = sortingOrder;
			behaviour.m_Document = target.GetComponent<UIDocument>();
			behaviour.m_Document.panelSettings = behaviour.m_Panel;
			behaviour.ApplyScale();
			return behaviour;
		}

		/// <summary>The panel scale for a screen density: 1 at 96 dpi, in quarter steps, between 1 and 3. A density of 0 means it is not known.</summary>
		public static float ScaleForDpi(float dpi) => Mathf.Clamp(Mathf.Round(dpi / c_ReferenceDpi / c_ScaleStep) * c_ScaleStep, c_MinScale, c_MaxScale);

		private void OnEnable()
		{
			ApplyScale();
			m_Document.rootVisualElement.Add(Window);
			Window.OnOpened();
		}

		// Late, so that what the game logged in this frame is on screen in this frame.
		private void LateUpdate()
		{
			ApplyScale();
			Window.Tick();
		}

		private void OnDisable() => ChirpConsole.OnWindowDisabled();

		private void OnDestroy()
		{
			if (m_Panel != null)
				Destroy(m_Panel);
		}

		private void ApplyScale()
		{
			float scale = ChirpConsole.ScaleOverride > 0 ? ChirpConsole.ScaleOverride : ScaleForDpi(Screen.dpi);
			if (!Mathf.Approximately(m_Panel.scale, scale))
				m_Panel.scale = scale;
		}
	}
}
