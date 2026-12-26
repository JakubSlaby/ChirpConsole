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

		/// <summary>The most suggestions on screen at a time.</summary>
		public const int c_Rows = 8;

		private const string c_MarkedClass = "chirp-suggestion--marked";
		private const int c_MaxLength = 1024;
		private const char c_KeypadEnter = '\u0003';

		private readonly TextField m_Field;
		private readonly VisualElement m_Popup;
		private readonly VisualElement m_List;
		private readonly VisualElement m_Tip;
		private readonly Label m_TipStart;
		private readonly Label m_TipCurrent;
		private readonly Label m_TipEnd;
		private readonly Label m_TipHint;
		private readonly Label m_All;
		private readonly ObjectPicker m_Picker;
		private readonly Row[] m_Rows = new Row[c_Rows];
		private readonly CommandSuggestions m_Suggestions = new CommandSuggestions();
		private readonly List<string> m_History = new List<string>();
		private string m_Draft = "";
		private int m_HistoryAt;
		private int m_Marked;

		// The suggestion in the first row.
		private int m_First;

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
			m_Field.textEdition.placeholder = "Type / for commands";
			m_Field.textSelection.selectAllOnFocus = false;
			m_Field.textSelection.selectAllOnMouseUp = false;
			m_Field.RegisterValueChangedCallback(evt => OnTyped(evt.newValue));
			m_Field.RegisterCallback<FocusOutEvent>(OnFocusOut);
			Add(m_Field);

			m_Popup = new VisualElement { name = "chirp-console-popup", pickingMode = PickingMode.Ignore };
			m_Popup.AddToClassList("chirp-command-line__popup");
			m_Popup.style.display = DisplayStyle.None;
			Add(m_Popup);

			m_List = new VisualElement { name = "chirp-console-suggestions" };
			m_List.AddToClassList("chirp-suggestions");
			// A press on the list leaves the focus, and so the list, where it is.
			m_List.RegisterCallback<PointerDownEvent>(Swallow);
			m_List.RegisterCallback<WheelEvent>(OnWheel);
			m_Popup.Add(m_List);

			for (int i = 0; i < m_Rows.Length; i++)
			{
				int index = i;
				m_Rows[i] = new Row();
				m_Rows[i]
					.RegisterCallback<PointerDownEvent>(evt =>
					{
						if (evt.button == 0)
							Choose(m_First + index);
						Swallow(evt);
					});
				m_List.Add(m_Rows[i]);
			}

			m_All = AddLabel(m_List, "chirp-suggestions__all");
			m_All.text = "Object picker…  (F1)";
			m_All.pickingMode = PickingMode.Position;
			m_All.RegisterCallback<PointerDownEvent>(evt =>
			{
				if (evt.button == 0)
					OpenPicker();
				Swallow(evt);
			});

			m_Tip = new VisualElement { name = "chirp-console-tip" };
			m_Tip.AddToClassList("chirp-tip");
			m_Tip.RegisterCallback<PointerDownEvent>(Swallow);
			m_Popup.Add(m_Tip);
			m_TipStart = AddLabel(m_Tip, "chirp-tip__text");
			m_TipCurrent = AddLabel(m_Tip, "chirp-tip__current");
			m_TipEnd = AddLabel(m_Tip, "chirp-tip__text");
			m_TipHint = AddLabel(m_Tip, "chirp-tip__hint");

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

		/// <summary>Whether the list or the tip is over the field.</summary>
		public bool ShowsSuggestions => m_Popup.style.display == DisplayStyle.Flex;

		/// <summary>The texts of all suggestions, those past the rows on screen included. For tests.</summary>
		internal IEnumerable<string> ShownSuggestions
		{
			get
			{
				for (int i = 0; ShowsSuggestions && i < m_Suggestions.Items.Count; i++)
					yield return m_Suggestions.Items[i].Text;
			}
		}

		/// <summary>The signature in the tip, or null. For tests.</summary>
		internal string ShownHeader => ShowsSuggestions ? m_Suggestions.Header : null;

		/// <summary>What the tip says Tab does or the search found, or null. For tests.</summary>
		internal string ShownHint => ShowsSuggestions && m_TipHint.style.display == DisplayStyle.Flex ? m_TipHint.text : null;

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

			m_Popup.style.display = DisplayStyle.None;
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
			Refresh();
		}

		// Shows what there is for the line, from the start.
		private void Refresh()
		{
			m_Marked = 0;
			m_First = 0;
			m_Moved = false;

			bool lists = m_Suggestions.Items.Count > 0 || m_Suggestions.IsSearching;
			Show(m_Popup, lists || m_Suggestions.Header != null);
			Show(m_List, lists);
			Show(m_All, m_Suggestions.IsSearching);
			ShowRows();
			ShowTip();
		}

		private void ShowRows()
		{
			IReadOnlyList<CommandSuggestion> items = m_Suggestions.Items;
			for (int i = 0; i < m_Rows.Length; i++)
			{
				int index = m_First + i;
				m_Rows[i].Show(index < items.Count ? items[index] : default, index < items.Count);
				m_Rows[i].EnableInClassList(c_MarkedClass, index == m_Marked);
			}
		}

		// The command's parameters, with the one that is typed standing out, and what can be filled in for it.
		private void ShowTip()
		{
			SetLabel(m_TipStart, m_Suggestions.HeaderStart);
			SetLabel(m_TipCurrent, m_Suggestions.HeaderCurrent);
			SetLabel(m_TipEnd, m_Suggestions.HeaderEnd);
			SetLabel(m_TipHint, Hint());
		}

		private string Hint()
		{
			IReadOnlyList<CommandSuggestion> items = m_Suggestions.Items;
			if (items.Count > 0)
				return $"Tab: take {items[m_Marked].Text} ({m_Marked + 1}/{items.Count})";
			if (m_Suggestions.ObjectParameter == null)
				return null;

			string type = m_Suggestions.ObjectParameter.TypeName;
			string typed = m_Suggestions.Typed;
			if (m_Suggestions.IsSearching)
				return typed.Length == 0 ? $"No {type} in the loaded scenes" : $"No {type} matches '{typed}'";
			return typed.Length == 0 ? $"Tab: search the scene for {type}" : $"Tab: search the scene for {type} matching '{typed}'";
		}

		private static void SetLabel(Label label, string text)
		{
			label.text = text ?? "";
			Show(label, !string.IsNullOrEmpty(text));
		}

		private static void Show(VisualElement element, bool shown) => element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

		private void Mark(int index)
		{
			m_Marked = Mathf.Clamp(index, 0, m_Suggestions.Items.Count - 1);
			m_First = Mathf.Clamp(m_First, m_Marked - m_Rows.Length + 1, m_Marked);
			m_Moved = true;
			ShowRows();
			ShowTip();
		}

		// Moves the rows and leaves the mark.
		private void OnWheel(WheelEvent evt)
		{
			int last = Mathf.Max(0, m_Suggestions.Items.Count - m_Rows.Length);
			m_First = Mathf.Clamp(m_First + Math.Sign(evt.delta.y), 0, last);
			ShowRows();
			evt.StopPropagation();
		}

		// Tab: takes the marked one, or looks through the scene when an object is expected and that was not done yet.
		private void Complete()
		{
			if (HasItems)
			{
				Text = m_Suggestions.Items[m_Marked].Line;
				return;
			}

			// Closed with Escape, or a line out of the history.
			if (!ShowsSuggestions)
				ShowSuggestions(m_Field.value);
			Search();
		}

		private void Search()
		{
			if (m_Suggestions.Search())
				Refresh();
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
			if (HasItems && (m_Moved || (m_Suggestions.IsSearching && !m_Suggestions.NamesTarget)))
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
			// The line with a space after it expects the object, and what fits is listed without a Tab.
			if (result.Status == CommandStatus.NeedsTarget)
			{
				Text = (CommandRunner.HasSlash(typed) ? typed : CommandRunner.c_Slash + typed) + " ";
				Search();
			}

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
					if (!evt.shiftKey)
						Complete();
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
