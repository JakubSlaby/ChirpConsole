using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The log: the toolbar, the list, the selected line in full below it with a divider to drag between those two, and the command line.</summary>
	/// <remarks>
	/// <b>Never register a <c>ChangeEvent&lt;string&gt;</c> callback on this element, on anything above it, or on anything else above the rows.</b>
	/// When something up the tree listens for one, every row that gets a new text makes a string for the event, and the log allocates with every line.
	/// A text field registers on itself, beside the list.
	/// </remarks>
	internal sealed class LogsTab : ConsoleTab
	{
		private const float c_DetailHeight = 96;

		private readonly LogStore m_Store;
		private bool m_FocusList;

		public LogsTab(LogStore store, ObjectPicker picker)
		{
			m_Store = store;
			AddToClassList("chirp-logs");

			var filter = new LogFilter(store);
			Channels = new ChannelMenu(store, filter);
			Toolbar = new LogToolbar(store, filter, Channels);
			Add(Toolbar);

			List = new LogListView(store, filter);
			Detail = new LogDetail();
			List.SelectionChanged += OnSelectionChanged;

			var split = new TwoPaneSplitView(1, c_DetailHeight, TwoPaneSplitViewOrientation.Vertical);
			split.AddToClassList("chirp-logs__split");
			split.Add(List);
			split.Add(Detail);
			Add(split);

			// Beside the rows, never around them: the field's change events must pass no ancestor of theirs that listens.
			CommandLine = new CommandLineField(picker);
			CommandLine.Submitted += List.ScrollToEnd;
			CommandLine.RegisterCallback<FocusInEvent>(_ => Channels.Close());
			Add(CommandLine);
			// Last, so that it is drawn over the list.
			Add(Channels);

			// Clicking anything that takes no focus, such as Copy or the divider, drops the one there is.
			RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
		}

		public override string Title => "Logs";

		/// <summary>The command line takes the keys.</summary>
		public override void OnShown() => CommandLine.OnOpened();

		public override void OnHidden() => CommandLine.OnClosing();

		public override void FocusSearch() => Toolbar.FocusSearch();

		// One thing at a time: the suggestions, the channel menu, then the search text.
		public override bool HandleEscape() => CommandLine.CloseSuggestions() || Channels.Close() || Toolbar.ClearSearch();

		public CommandLineField CommandLine { get; }
		public LogToolbar Toolbar { get; }
		public ChannelMenu Channels { get; }

		public LogListView List { get; }
		public LogDetail Detail { get; }

		/// <summary>What the time column shows.</summary>
		public LogTimeMode TimeMode
		{
			get => List.TimeMode;
			set => List.TimeMode = value;
		}

		public override void Tick()
		{
			// First, so that the field has the keys before the list is given them.
			CommandLine.Tick();

			// After a click that left nothing with the keys, the list has them. When the console opens, the command line takes them.
			if (m_FocusList)
			{
				m_FocusList = false;
				if (panel?.focusController.focusedElement == null)
					List.Focus();
			}

			Toolbar.Tick();
			Channels.Tick();
			List.Tick();
			Detail.Tick(m_Store);
		}

		private void OnPointerDown(PointerDownEvent evt)
		{
			m_FocusList = true;
			// A press anywhere else closes the channel menu. Its own button closes it on the click.
			if (evt.target is VisualElement target && !IsWithin(target, Channels) && !IsWithin(target, Toolbar.ChannelsButton))
				Channels.Close();
		}

		// Not VisualElement.Contains, which does not count the element itself.
		private static bool IsWithin(VisualElement element, VisualElement ancestor) => element == ancestor || ancestor.Contains(element);

		private void OnSelectionChanged(long sequence)
		{
			if (sequence < 0)
				Detail.ShowNothing();
			else
				Detail.Show(m_Store, sequence);
		}
	}
}
