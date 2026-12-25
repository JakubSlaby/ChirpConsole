using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The line under the log that runs commands: the field, the list of suggestions over the log, and the lines typed in this Play session.
	/// </summary>
	/// <remarks>It sits beside the log and never around it, and the field listens for its own changes only: see <see cref="LogsTab"/>.</remarks>
	internal sealed class CommandLineField : VisualElement
	{
		/// <summary>The most lines Up can bring back.</summary>
		public const int c_HistoryLength = 32;

		private const string c_MarkedClass = "chirp-suggestion--marked";
		private const int c_MaxLength = 1024;
		private const char c_KeypadEnter = '\u0003';

		private readonly TextField m_Field;
		private readonly VisualElement m_List;
		private readonly Label m_Header;
		private readonly Label m_All;
		private readonly ObjectPicker m_Picker;
		private readonly Row[] m_Rows = new Row[CommandSuggestions.c_Max];
		private readonly CommandSuggestions m_Suggestions = new CommandSuggestions();
		private readonly List<string> m_History = new List<string>();
		private string m_Draft = "";
		private int m_HistoryAt;
		private int m_Marked;

		// Whether the arrows chose the marked one, which Enter then takes.
		private bool m_Moved;
		private bool m_TakeFocus;

		public CommandLineField(ObjectPicker picker)
		{
			m_Picker = picker;
			name = "chirp-console-command-line";
			AddToClassList("chirp-command-line");

			var prompt = new Label(">") { pickingMode = PickingMode.Ignore };
			prompt.AddToClassList("chirp-command-line__prompt");
			Add(prompt);

			m_Field = new TextField { name = "chirp-console-command", maxLength = c_MaxLength };
			m_Field.AddToClassList("chirp-command-line__field");
			m_Field.textEdition.placeholder = "Command";
			m_Field.textSelection.selectAllOnFocus = false;
			m_Field.textSelection.selectAllOnMouseUp = false;
			m_Field.RegisterValueChangedCallback(evt => OnTyped(evt.newValue));
			m_Field.RegisterCallback<FocusOutEvent>(OnFocusOut);
			Add(m_Field);

			m_List = new VisualElement { name = "chirp-console-suggestions" };
			m_List.AddToClassList("chirp-suggestions");
			m_List.style.display = DisplayStyle.None;
			// A press on the list leaves the focus, and so the list, where it is.
			m_List.RegisterCallback<PointerDownEvent>(Swallow);
			Add(m_List);

			m_Header = AddLabel(m_List, "chirp-suggestions__header");
			for (int i = 0; i < m_Rows.Length; i++)
			{
				int index = i;
				m_Rows[i] = new Row();
				m_Rows[i]
					.RegisterCallback<PointerDownEvent>(evt =>
					{
						if (evt.button == 0)
							Choose(index);
						Swallow(evt);
					});
				m_List.Add(m_Rows[i]);
			}

			m_All = AddLabel(m_List, "chirp-suggestions__all");
			m_All.text = "All objects…  (F1)";
			m_All.pickingMode = PickingMode.Position;
			m_All.RegisterCallback<PointerDownEvent>(evt =>
			{
				if (evt.button == 0)
					OpenPicker();
				Swallow(evt);
			});

			// Before the field sees them: it would move the focus on Tab and leave it on Enter.
			RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
			RegisterCallback<NavigationMoveEvent>(Swallow, TrickleDown.TrickleDown);
			RegisterCallback<NavigationSubmitEvent>(Swallow, TrickleDown.TrickleDown);
		}

		/// <summary>Raised after a line was run.</summary>
		public event Action Submitted;

		/// <summary>What is in the field. Setting it is as typing it.</summary>
		internal string Text
		{
			get => m_Field.value;
			set
			{
				SetText(value);
				OnTyped(value);
			}
		}

		public bool ShowsSuggestions => m_List.style.display == DisplayStyle.Flex;

		/// <summary>The listed suggestions' texts, as shown. For tests.</summary>
		internal IEnumerable<string> ShownSuggestions
		{
			get
			{
				for (int i = 0; ShowsSuggestions && i < m_Suggestions.Items.Count; i++)
					yield return m_Suggestions.Items[i].Text;
			}
		}

		/// <summary>The signature over the suggestions, or null. For tests.</summary>
		internal string ShownHeader => ShowsSuggestions ? m_Suggestions.Header : null;

		/// <summary>The marked suggestion. For tests.</summary>
		internal int Marked => m_Marked;

		/// <summary>Called each time the console opens. The field takes the keys on the next tick, once the panel has a layout.</summary>
		public void OnOpened() => m_TakeFocus = true;

		/// <summary>Called before the console closes.</summary>
		public void OnClosing() => CloseSuggestions();

		/// <summary>Called once a frame while the console is on screen.</summary>
		public void Tick()
		{
			if (!m_TakeFocus)
				return;

			m_TakeFocus = false;
			m_Field.Focus();
			MoveCaretToEnd();
		}

		/// <summary>False when the list was not open.</summary>
		public bool CloseSuggestions()
		{
			if (!ShowsSuggestions)
				return false;

			m_List.style.display = DisplayStyle.None;
			m_Suggestions.Clear();
			return true;
		}

		private void OnTyped(string text)
		{
			m_HistoryAt = m_History.Count;
			ShowSuggestions(text);
		}

		private void ShowSuggestions(string text)
		{
			m_Suggestions.Update(text);
			m_Marked = 0;
			m_Moved = false;

			IReadOnlyList<CommandSuggestion> items = m_Suggestions.Items;
			bool open = items.Count > 0 || m_Suggestions.Header != null;
			m_List.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
			m_Header.text = m_Suggestions.Header ?? "";
			m_Header.style.display = m_Suggestions.Header != null ? DisplayStyle.Flex : DisplayStyle.None;
			m_All.style.display = m_Suggestions.ObjectParameter != null ? DisplayStyle.Flex : DisplayStyle.None;
			for (int i = 0; i < m_Rows.Length; i++)
			{
				m_Rows[i].Show(i < items.Count ? items[i] : default, i < items.Count);
				m_Rows[i].EnableInClassList(c_MarkedClass, i == m_Marked);
			}
		}

		private void Mark(int index)
		{
			m_Rows[m_Marked].RemoveFromClassList(c_MarkedClass);
			m_Marked = Mathf.Clamp(index, 0, m_Suggestions.Items.Count - 1);
			m_Rows[m_Marked].AddToClassList(c_MarkedClass);
			m_Moved = true;
		}

		private bool HasItems => ShowsSuggestions && m_Suggestions.Items.Count > 0;

		// Enter on a suggestion, or a click: an object that was asked for runs the command, and anything else goes into the line.
		private void Choose(int index)
		{
			if (index >= m_Suggestions.Items.Count)
				return;

			CommandSuggestion item = m_Suggestions.Items[index];
			if (m_Suggestions.AsksForTarget && m_Suggestions.PickRuns && item.Target != null)
			{
				// The object itself, not its path, which another object may have too. The line before the path is what was typed.
				string before = item.Line.Substring(0, item.Line.Length - CommandTokenizer.Quote(item.Text).Length - 1);
				Run(item.Line.TrimEnd(), before, item.Target);
			}
			else
			{
				Text = item.Line;
			}
		}

		// The full list in place of the short one. The field loses the keys, and with them the suggestions, so what they said is kept here.
		private void OpenPicker()
		{
			if (!ShowsSuggestions || m_Suggestions.ObjectParameter == null)
				return;

			ConsoleParameter parameter = m_Suggestions.ObjectParameter;
			string before = m_Suggestions.Before;
			bool runs = m_Suggestions.PickRuns && !parameter.IsOptional;
			CloseSuggestions();
			m_Picker.Open(parameter, picked =>
			{
				// First, so that the caret can be put at the end.
				m_Field.Focus();
				if (runs)
					Run(before + CommandTokenizer.Quote(picked.Path), before, picked.Target);
				else
					Text = before + CommandTokenizer.Quote(picked.Path) + " ";
			}, m_Field);
		}

		private void Enter()
		{
			if (HasItems && (m_Moved || (m_Suggestions.AsksForTarget && !m_Suggestions.NamesTarget)))
				Choose(m_Marked);
			else
				Run(m_Field.value, m_Field.value, null);
		}

		// What was typed goes into the log and the history; what runs is the same unless an object was picked.
		private void Run(string typed, string line, Object target)
		{
			typed = typed.Trim();
			if (typed.Length == 0)
				return;

			if (m_History.Count == 0 || m_History[m_History.Count - 1] != typed)
				m_History.Add(typed);
			if (m_History.Count > c_HistoryLength)
				m_History.RemoveAt(0);
			m_HistoryAt = m_History.Count;
			CloseSuggestions();
			SetText("");

			ChirpConsole.Write(LogLevel.Log, "> " + typed);
			CommandResult result = CommandRunner.Run(line, target);
			ChirpConsole.Report(result);
			// The line with a space after it lists the fitting objects.
			if (result.Status == CommandStatus.NeedsTarget)
				Text = typed + " ";

			Submitted?.Invoke();
		}

		private void Recall(int step)
		{
			int at = Mathf.Clamp(m_HistoryAt + step, 0, m_History.Count);
			if (at == m_HistoryAt)
				return;

			if (m_HistoryAt == m_History.Count)
				m_Draft = m_Field.value;
			m_HistoryAt = at;
			// No suggestions, so that the arrows go on through the history.
			CloseSuggestions();
			SetText(at == m_History.Count ? m_Draft : m_History[at]);
		}

		private void SetText(string text)
		{
			m_Field.SetValueWithoutNotify(text);
			MoveCaretToEnd();
		}

		private void MoveCaretToEnd()
		{
			int length = m_Field.value.Length;
			m_Field.textSelection.SelectRange(length, length);
		}

		// A key comes as a key code and then as a character, and neither may reach the field.
		private void OnKeyDown(KeyDownEvent evt)
		{
			switch (evt.keyCode)
			{
				case KeyCode.UpArrow:
				case KeyCode.DownArrow:
					int step = evt.keyCode == KeyCode.UpArrow ? -1 : 1;
					if (HasItems)
						Mark(m_Marked + step);
					else
						Recall(step);
					break;
				case KeyCode.Tab:
					if (HasItems && !evt.shiftKey)
						Text = m_Suggestions.Items[m_Marked].Line;
					break;
				case KeyCode.F1:
					OpenPicker();
					break;
				case KeyCode.Return:
				case KeyCode.KeypadEnter:
					Enter();
					break;
				default:
					if (evt.character != '\t' && evt.character != '\n' && evt.character != '\r' && evt.character != c_KeypadEnter)
						return;
					break;
			}

			Swallow(evt);
		}

		private void OnFocusOut(FocusOutEvent evt)
		{
			// The focus also moves between the field and the text inside it.
			if (evt.relatedTarget is VisualElement next && (next == m_Field || m_Field.Contains(next)))
				return;

			CloseSuggestions();
		}

		private void Swallow(EventBase evt)
		{
			evt.StopImmediatePropagation();
			focusController?.IgnoreEvent(evt);
		}

		private static Label AddLabel(VisualElement parent, string className)
		{
			var label = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
			label.AddToClassList(className);
			parent.Add(label);
			return label;
		}

		/// <summary>One suggestion on screen.</summary>
		private sealed class Row : VisualElement
		{
			private readonly Label m_Text;
			private readonly Label m_Signature;
			private readonly Label m_Description;

			public Row()
			{
				AddToClassList("chirp-suggestion");
				m_Text = AddLabel(this, "chirp-suggestion__text");
				m_Signature = AddLabel(this, "chirp-suggestion__signature");
				m_Description = AddLabel(this, "chirp-suggestion__description");
			}

			public void Show(in CommandSuggestion item, bool shown)
			{
				style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
				m_Text.text = item.Text ?? "";
				m_Signature.text = item.Signature ?? "";
				m_Description.text = item.Description ?? "";
			}
		}
	}
}
