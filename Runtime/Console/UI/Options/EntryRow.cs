using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>One line of the Options tab: the label, the controls, the hotkey and, for two seconds, what came of the last run.</summary>
	internal abstract class EntryRow : VisualElement
	{
		private const float c_ResultSeconds = 2;
		private const string c_ErrorClass = "chirp-option--error";
		private const string c_ResultErrorClass = "chirp-option__result--error";

		private readonly Label m_Hotkey;
		private readonly Label m_Result;
		private float m_ResultUntil;

		protected EntryRow(OptionsTab tab, ConsoleEntry entry)
		{
			Tab = tab;
			Entry = entry;
			name = "chirp-option-" + entry.TypedName;
			AddToClassList("chirp-option");

			var label = new Label(entry.Label) { enableRichText = false, pickingMode = PickingMode.Ignore };
			label.AddToClassList("chirp-option__label");
			Add(label);

			Controls = new VisualElement();
			Controls.AddToClassList("chirp-option__controls");
			Add(Controls);

			m_Hotkey = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
			m_Hotkey.AddToClassList("chirp-option__hotkey");
			Add(m_Hotkey);

			m_Result = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
			m_Result.AddToClassList("chirp-option__result");
			// It lies over the controls, which must stay clickable.
			m_Result.pickingMode = PickingMode.Ignore;
			// Hidden while it says nothing: it has a background.
			m_Result.style.display = DisplayStyle.None;
			Add(m_Result);

			ShowTooltip(null);
			RegisterCallback<PointerEnterEvent>(_ => tab.ShowTip(this));
			RegisterCallback<PointerLeaveEvent>(_ => tab.HideTip(this));
		}

		public ConsoleEntry Entry { get; }

		/// <summary>The hotkey shown; empty without one.</summary>
		public string HotkeyText
		{
			get => m_Hotkey.text;
			set => m_Hotkey.text = value;
		}

		/// <summary>What the end of the row says, or null. For tests.</summary>
		internal string ResultText => string.IsNullOrEmpty(m_Result.text) ? null : m_Result.text;

		/// <summary>Whether the row is marked as failing.</summary>
		public bool ShowsError => ClassListContains(c_ErrorClass);

		protected OptionsTab Tab { get; }

		protected VisualElement Controls { get; }

		/// <summary>Brings the row up to date with what it acts on. Called a few times a second while the row is on screen.</summary>
		public virtual void Read(float time)
		{
			if (m_ResultUntil > 0 && time >= m_ResultUntil)
			{
				m_ResultUntil = 0;
				m_Result.text = "";
				m_Result.style.display = DisplayStyle.None;
			}
		}

		/// <summary>Called each time the tab comes on screen.</summary>
		public virtual void OnShown() { }

		/// <summary>Called when the tab or the console goes off the screen.</summary>
		public virtual void OnHidden() { }

		/// <summary>Says something at the end of the row for two seconds.</summary>
		protected void ShowResult(string text, bool failed)
		{
			m_Result.text = text ?? "";
			m_Result.style.display = m_Result.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
			m_Result.EnableInClassList(c_ResultErrorClass, failed);
			m_ResultUntil = UnityEngine.Time.unscaledTime + c_ResultSeconds;
		}

		protected void ShowResult(in CommandResult result) => ShowResult(result.Text, result.Status != CommandStatus.Done);

		/// <summary>Marks the row red, with the message as its tooltip; null takes the mark off.</summary>
		protected void ShowError(string message)
		{
			EnableInClassList(c_ErrorClass, message != null);
			ShowTooltip(message);
		}

		// The description with the typed name under it, or what is wrong.
		private void ShowTooltip(string error)
		{
			string description = error ?? Entry.Description;
			tooltip = string.IsNullOrEmpty(description) ? Entry.TypedName : description + "\n" + Entry.TypedName;
		}
	}
}
