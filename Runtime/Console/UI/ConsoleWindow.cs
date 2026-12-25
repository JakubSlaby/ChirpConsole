using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The console's window: a title bar with the tab strip and the close button, and the open tab below it.</summary>
	internal sealed class ConsoleWindow : VisualElement
	{
		private const string c_OpenClass = "chirp-console__tab--open";

		private readonly VisualElement m_TabButtons;
		private readonly Dictionary<ConsoleTab, Button> m_Buttons = new Dictionary<ConsoleTab, Button>();

		public ConsoleWindow(LogStore store)
		{
			name = "chirp-console";
			AddToClassList("chirp-console");
			RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

			var title = new VisualElement();
			title.AddToClassList("chirp-console__title");
			Add(title);

			m_TabButtons = new VisualElement();
			m_TabButtons.AddToClassList("chirp-console__tabs");
			title.Add(m_TabButtons);

			var close = new Button(ChirpConsole.Close)
			{
				name = "chirp-console-close",
				text = "×",
				tooltip = "Close",
				focusable = false,
			};
			close.AddToClassList("chirp-console__button");
			title.Add(close);

			Picker = new ObjectPicker();
			Logs = new LogsTab(store, Picker);
			Options = new OptionsTab(Picker);
			AddTab(Logs);
			AddTab(Options);
			// Last, so that it is drawn over the tabs.
			Add(Picker);
		}

		public LogsTab Logs { get; }

		public OptionsTab Options { get; }

		/// <summary>The list of scene objects, over the window.</summary>
		public ObjectPicker Picker { get; }

		public CommandLineField CommandLine => Logs.CommandLine;

		/// <summary>The tab on screen. It stays for the rest of the Play session.</summary>
		public ConsoleTab Current { get; private set; }

		/// <summary>Puts a tab on screen.</summary>
		public void Show(ConsoleTab tab)
		{
			if (tab != Current)
			{
				Picker.Close();
				Current.OnHidden();
				// Or a field of the hidden tab would keep the keys, and no hotkey would work.
				(panel?.focusController.focusedElement as VisualElement)?.Blur();
				Current.style.display = DisplayStyle.None;
				m_Buttons[Current].RemoveFromClassList(c_OpenClass);
				Current = tab;
				Current.style.display = DisplayStyle.Flex;
				m_Buttons[Current].AddToClassList(c_OpenClass);
			}

			Current.OnShown();
		}

		/// <summary>Called each time the window is put on screen.</summary>
		public void OnOpened() => Current.OnShown();

		/// <summary>
		/// Called before the window is taken off the screen. It lets go of the focus: an element that is taken off its panel while focused loses the
		/// focus again as soon as it next gets it.
		/// </summary>
		public void OnClosing()
		{
			Picker.Close();
			Current.OnHidden();
			(panel?.focusController.focusedElement as VisualElement)?.Blur();
		}

		/// <summary>Called once a frame while the window is on screen.</summary>
		public void Tick() => Current.Tick();

		private void AddTab(ConsoleTab tab)
		{
			var button = new Button(() => Show(tab))
			{
				name = "chirp-console-tab-" + tab.Title.ToLowerInvariant(),
				text = tab.Title,
				focusable = false,
			};
			button.AddToClassList("chirp-console__tab");
			m_TabButtons.Add(button);
			m_Buttons.Add(tab, button);
			Add(tab);
			if (Current == null)
			{
				Current = tab;
				button.AddToClassList(c_OpenClass);
			}
			else
			{
				tab.style.display = DisplayStyle.None;
			}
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
				{
					if (Picker.IsOpen)
						Picker.FocusSearch();
					else
						Current.FocusSearch();
				}
				Swallow(evt);
				return;
			}

			if (evt.keyCode == KeyCode.Escape)
			{
				// One thing at a time: the picker, what the tab has open, then the console.
				if (!Picker.Close() && !Current.HandleEscape())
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
