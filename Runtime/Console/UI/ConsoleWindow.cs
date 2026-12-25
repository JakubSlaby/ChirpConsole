using UnityEngine;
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

			// Below the tab and beside it: the log's rows must have no ancestor that the field's change events reach.
			CommandLine = new CommandLineField();
			CommandLine.Submitted += Logs.List.ScrollToEnd;
			CommandLine.RegisterCallback<FocusInEvent>(_ => Logs.Channels.Close());
			Add(CommandLine);
		}

		public LogsTab Logs { get; }

		public CommandLineField CommandLine { get; }

		/// <summary>Called each time the window is put on screen.</summary>
		public void OnOpened() => CommandLine.OnOpened();

		/// <summary>
		/// Called before the window is taken off the screen. It lets go of the focus: an element that is taken off its panel while focused loses the
		/// focus again as soon as it next gets it.
		/// </summary>
		public void OnClosing()
		{
			CommandLine.OnClosing();
			(panel?.focusController.focusedElement as VisualElement)?.Blur();
		}

		/// <summary>Called once a frame while the window is on screen.</summary>
		public void Tick()
		{
			CommandLine.Tick();
			Logs.Tick();
		}

		private void OnKeyDown(KeyDownEvent evt)
		{
			// The key's text event reaches the panel before the key trigger closes the console, so a field in here would type it.
			char toggle = ChirpConsole.ToggleCharacter;
			if (toggle != 0 && char.ToUpperInvariant(evt.character) == char.ToUpperInvariant(toggle))
			{
				evt.StopImmediatePropagation();
				return;
			}

			// Ctrl or Cmd with F. A press comes as a key and then as a character, and neither may be typed.
			if ((evt.ctrlKey || evt.commandKey) && (evt.keyCode == KeyCode.F || evt.character == 'f' || evt.character == 'F'))
			{
				if (evt.keyCode == KeyCode.F)
					Logs.Toolbar.FocusSearch();
				Swallow(evt);
				return;
			}

			if (evt.keyCode == KeyCode.Escape)
			{
				// One thing at a time: the suggestions, the channel menu, the search text, then the console.
				if (!CommandLine.CloseSuggestions() && !Logs.Channels.Close() && !Logs.Toolbar.ClearSearch())
					ChirpConsole.Close();
				Swallow(evt);
			}
		}

		private void Swallow(KeyDownEvent evt)
		{
			evt.StopImmediatePropagation();
			focusController?.IgnoreEvent(evt);
		}
	}
}
