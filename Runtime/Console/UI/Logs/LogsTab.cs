using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The log: the list above, the selected line in full below, and a divider to drag between them.</summary>
	/// <remarks>
	/// <b>Never register a <c>ChangeEvent&lt;string&gt;</c> callback on this element, on anything above it, or on anything else above the rows.</b>
	/// When something up the tree listens for one, every row that gets a new text makes a string for the event, and the log allocates with every line.
	/// A text field registers on itself, beside the list.
	/// </remarks>
	internal sealed class LogsTab : VisualElement
	{
		private const float c_DetailHeight = 96;

		private readonly LogStore m_Store;
		private bool m_FocusList;

		public LogsTab(LogStore store)
		{
			m_Store = store;
			AddToClassList("chirp-logs");

			List = new LogListView(store);
			Detail = new LogDetail();
			List.SelectionChanged += OnSelectionChanged;

			var split = new TwoPaneSplitView(1, c_DetailHeight, TwoPaneSplitViewOrientation.Vertical);
			split.AddToClassList("chirp-logs__split");
			split.Add(List);
			split.Add(Detail);
			Add(split);

			// Clicking anything that takes no focus, such as Copy or the divider, drops the one there is.
			RegisterCallback<PointerDownEvent>(_ => m_FocusList = true, TrickleDown.TrickleDown);
		}

		public LogListView List { get; }
		public LogDetail Detail { get; }

		/// <summary>What the time column shows.</summary>
		public LogTimeMode TimeMode
		{
			get => List.TimeMode;
			set => List.TimeMode = value;
		}

		/// <summary>Called each time the console opens.</summary>
		public void OnOpened() => m_FocusList = true;

		/// <summary>Called once a frame while the tab is on screen.</summary>
		public void Tick()
		{
			// The list has the keys when nothing else does. Not in OnOpened, where the panel has no layout yet.
			if (m_FocusList)
			{
				m_FocusList = false;
				if (panel?.focusController.focusedElement == null)
					List.Focus();
			}

			List.Tick();
			Detail.Tick(m_Store);
		}

		private void OnSelectionChanged(long sequence)
		{
			if (sequence < 0)
				Detail.ShowNothing();
			else
				Detail.Show(m_Store, sequence);
		}
	}
}
