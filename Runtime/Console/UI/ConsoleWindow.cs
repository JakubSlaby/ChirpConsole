using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The console's window: a title bar with the tab strip and the close button, and the open tab below it.</summary>
	internal sealed class ConsoleWindow : VisualElement
	{
		public ConsoleWindow(LogStore store)
		{
			name = "chirp-console";
			AddToClassList("chirp-console");
			RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

			var title = new VisualElement();
			title.AddToClassList("chirp-console__title");
			Add(title);

			var tabs = new VisualElement();
			tabs.AddToClassList("chirp-console__tabs");
			title.Add(tabs);

			var logsButton = new Label("Logs");
			logsButton.AddToClassList("chirp-console__tab");
			logsButton.AddToClassList("chirp-console__tab--open");
			tabs.Add(logsButton);

			var close = new Button(ChirpConsole.Close)
			{
				name = "chirp-console-close",
				text = "×",
				tooltip = "Close",
				focusable = false,
			};
			close.AddToClassList("chirp-console__button");
			title.Add(close);

			Logs = new LogsTab(store);
			Add(Logs);
		}

		public LogsTab Logs { get; }

		/// <summary>Called each time the window is put on screen.</summary>
		public void OnOpened() => Logs.OnOpened();

		/// <summary>
		/// Called before the window is taken off the screen. It lets go of the focus: an element that is taken off its panel while focused loses the
		/// focus again as soon as it next gets it.
		/// </summary>
		public void OnClosing() => (panel?.focusController.focusedElement as VisualElement)?.Blur();

		/// <summary>Called once a frame while the window is on screen.</summary>
		public void Tick() => Logs.Tick();

		// The key's text event reaches the panel before the key trigger closes the console, so a field in here would type it.
		private static void OnKeyDown(KeyDownEvent evt)
		{
			char toggle = ChirpConsole.ToggleCharacter;
			if (toggle != 0 && char.ToUpperInvariant(evt.character) == char.ToUpperInvariant(toggle))
				evt.StopImmediatePropagation();
		}
	}
}
