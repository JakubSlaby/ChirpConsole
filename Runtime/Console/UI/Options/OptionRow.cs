using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>One option: a toggle, a number, a text or a dropdown, or for one that can only be read, its value.</summary>
	internal sealed class OptionRow : EntryRow
	{
		private readonly ValueField m_Field;
		private readonly Label m_ReadOut;
		private ConsoleValue m_Shown;
		private bool m_HasShown;
		private bool m_Broken;
		private bool m_Logged;
		private bool m_Dragged;

		public OptionRow(OptionsTab tab, ConsoleEntry entry)
			: base(tab, entry)
		{
			if (entry.CanSet)
			{
				m_Field = new ValueField(entry.Value, Initial(entry.Value), true);
				m_Field.Changed += OnChanged;
				m_Field.Released += OnReleased;
				Controls.Add(m_Field);
				if (OptionPersistence.IsStored(entry))
				{
					var reset = new Button(OnReset) { text = "Reset", focusable = false };
					reset.AddToClassList("chirp-console__button");
					reset.AddToClassList("chirp-option__reset");
					Controls.Add(reset);
				}
			}
			else
			{
				m_ReadOut = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
				m_ReadOut.AddToClassList("chirp-option__readout");
				Controls.Add(m_ReadOut);
			}
		}

		/// <summary>What a read-only option shows. For tests.</summary>
		internal string ReadOut => m_ReadOut?.text;

		/// <summary>A value of this parameter before there is a better one.</summary>
		internal static ConsoleValue Initial(ConsoleParameter parameter)
		{
			if (parameter.IsOptional)
				return parameter.Default;

			double number = Math.Max(parameter.Min, Math.Min(parameter.Max, 0));
			switch (parameter.Kind)
			{
				case ConsoleValueKind.Int:
					return ConsoleValue.From((int)number);
				case ConsoleValueKind.Float:
					return ConsoleValue.From((float)number);
				case ConsoleValueKind.Bool:
					return ConsoleValue.From(false);
				case ConsoleValueKind.String:
					return ConsoleValue.From("");
				case ConsoleValueKind.Enum:
					return ConsoleValue.FromEnum(parameter.EnumValues.Count > 0 ? parameter.EnumValues[0] : 0);
				default:
					return ConsoleValue.From((UnityEngine.Object)null);
			}
		}

		public override void Read(float time)
		{
			base.Read(time);
			// A getter that threw is left alone until the tab is shown again.
			if (m_Broken || (m_Field != null && m_Field.HasFocus))
				return;

			ConsoleValue value;
			try
			{
				value = Entry.Get();
			}
			catch (Exception exception)
			{
				m_Broken = true;
				ShowError(exception.Message);
				if (!m_Logged)
					Debug.LogException(exception);
				m_Logged = true;
				return;
			}

			if (m_HasShown && value.Equals(m_Shown))
				return;

			m_Shown = value;
			m_HasShown = true;
			if (m_Field != null)
				m_Field.Show(value);
			else
				m_ReadOut.text = Entry.Value.ToText(value);
		}

		public override void OnShown()
		{
			if (!m_Broken)
				return;

			m_Broken = false;
			m_HasShown = false;
			ShowError(null);
		}

		public override void OnHidden() => OnReleased();

		private void OnReset()
		{
			m_Dragged = false;
			CommandResult result = ChirpConsole.Reset(Entry);
			if (result.Status == CommandStatus.Done)
				ShowError(null);
			else
				ShowResult(result);
			Restore();
		}

		private void OnChanged(ConsoleValue value, bool dragged)
		{
			if (m_Field.Problem != null)
			{
				ShowResult(m_Field.Problem, true);
				Restore();
				return;
			}

			// While a slider is dragged the value is set without a line in the log, and is not stored; letting go does both.
			CommandResult result = dragged ? CommandRunner.Preview(Entry, value) : ChirpConsole.Run(Entry, value);
			m_Dragged = dragged;
			if (result.Status == CommandStatus.Done)
			{
				m_Shown = value;
				m_HasShown = true;
				ShowError(null);
				return;
			}

			ShowResult(result);
			if (result.Status == CommandStatus.Threw)
				ShowError(result.Exception.Message);
			Restore();
		}

		private void OnReleased()
		{
			if (!m_Dragged)
				return;

			m_Dragged = false;
			ChirpConsole.Run(Entry, m_Field.Value);
		}

		// The control goes back to what the member holds.
		private void Restore()
		{
			m_HasShown = false;
			try
			{
				m_Shown = Entry.Get();
				m_HasShown = true;
				m_Field.Show(m_Shown);
			}
			catch (Exception)
			{
				// The next read marks the row.
			}
		}
	}
}
