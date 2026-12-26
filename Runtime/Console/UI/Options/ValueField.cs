using System;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The control for one value of each <see cref="ConsoleValueKind"/>, for an option's row and for a command's parameter. Numbers and texts are
	/// typed into a text field and read as the command line reads them; a number with both limits has a slider beside it.
	/// </summary>
	/// <remarks>Every control listens on itself: see <see cref="LogsTab"/>.</remarks>
	internal sealed class ValueField : VisualElement
	{
		private readonly ConsoleParameter m_Parameter;
		private Toggle m_Toggle;
		private TextField m_Text;
		private Slider m_Slider;
		private SliderInt m_SliderInt;
		private DropdownField m_Dropdown;
		private Button m_Pick;

		/// <param name="parameter">What it takes.</param>
		/// <param name="value">What it shows first.</param>
		/// <param name="delayed">Whether text counts on Enter or on leaving the field, and not with every key.</param>
		public ValueField(ConsoleParameter parameter, in ConsoleValue value, bool delayed)
		{
			m_Parameter = parameter;
			AddToClassList("chirp-value");
			switch (parameter.Kind)
			{
				case ConsoleValueKind.Bool:
					AddToggle();
					break;
				case ConsoleValueKind.Enum:
					AddDropdown();
					break;
				case ConsoleValueKind.Object:
					AddPick();
					break;
				default:
					AddText(delayed);
					break;
			}

			Show(value);
		}

		/// <summary>Raised when a person changes the value. The second argument is true while a slider is dragged, and more changes follow.</summary>
		public event Action<ConsoleValue, bool> Changed;

		/// <summary>Raised when the slider is let go after it changed the value.</summary>
		public event Action Released;

		/// <summary>Raised when the field of a scene object is clicked.</summary>
		public event Action PickRequested;

		/// <summary>The value shown. A scene object's is null for none.</summary>
		public ConsoleValue Value { get; private set; }

		/// <summary>Why the typed text is no value, or null.</summary>
		public string Problem { get; private set; }

		/// <summary>Whether it has the keys, and so must not be overwritten.</summary>
		public bool HasFocus
		{
			get
			{
				for (var focused = focusController?.focusedElement as VisualElement; focused != null; focused = focused.parent)
				{
					if (focused == this)
						return true;
				}

				return false;
			}
		}

		/// <summary>Shows a value, without <see cref="Changed"/>.</summary>
		public void Show(in ConsoleValue value)
		{
			Value = value;
			Problem = null;
			switch (m_Parameter.Kind)
			{
				case ConsoleValueKind.Bool:
					m_Toggle.SetValueWithoutNotify(value.AsBool);
					break;
				case ConsoleValueKind.Enum:
					m_Dropdown.SetValueWithoutNotify(m_Parameter.ToText(value));
					break;
				case ConsoleValueKind.Object:
					Object target = value.AsObject;
					m_Pick.text = target != null ? target.name : m_Parameter.IsOptional ? "None" : "Pick…";
					break;
				case ConsoleValueKind.String:
					m_Text.SetValueWithoutNotify(value.AsString ?? "");
					break;
				default:
					m_Text.SetValueWithoutNotify(value.ToString());
					ShowOnSlider(value);
					break;
			}
		}

		/// <summary>Sets a scene object that was picked, as if a person had chosen it.</summary>
		public void Choose(Object target)
		{
			Show(ConsoleValue.From(target));
			Changed?.Invoke(Value, false);
		}

		private void AddToggle()
		{
			m_Toggle = new Toggle { focusable = false };
			m_Toggle.RegisterValueChangedCallback(evt => Change(ConsoleValue.From(evt.newValue)));
			Add(m_Toggle);
		}

		private void AddDropdown()
		{
			var choices = new System.Collections.Generic.List<string>(m_Parameter.EnumNames.Count);
			for (int i = 0; i < m_Parameter.EnumNames.Count; i++)
				choices.Add(m_Parameter.EnumNames[i]);
			// Shown as words, as labels are; the value stays the name.
			m_Dropdown = new DropdownField
			{
				choices = choices,
				formatListItemCallback = Words,
				formatSelectedValueCallback = Words,
			};
			m_Dropdown.AddToClassList("chirp-value__dropdown");
			m_Dropdown.RegisterValueChangedCallback(evt =>
			{
				int index = choices.IndexOf(evt.newValue);
				if (index >= 0)
					Change(ConsoleValue.FromEnum(m_Parameter.EnumValues[index]));
			});
			Add(m_Dropdown);
		}

		// The dropdown also asks before it has a value.
		private static string Words(string name) => string.IsNullOrEmpty(name) ? "" : ConsoleNames.ToWords(name);

		private void AddPick()
		{
			m_Pick = new Button(() => PickRequested?.Invoke()) { focusable = false };
			m_Pick.AddToClassList("chirp-console__button");
			m_Pick.AddToClassList("chirp-value__pick");
			Add(m_Pick);
		}

		private void AddText(bool delayed)
		{
			if (m_Parameter.Kind != ConsoleValueKind.String && !double.IsInfinity(m_Parameter.Min) && !double.IsInfinity(m_Parameter.Max))
				AddSlider();

			m_Text = new TextField { isDelayed = delayed };
			m_Text.AddToClassList(m_Parameter.Kind == ConsoleValueKind.String ? "chirp-value__text" : "chirp-value__number");
			m_Text.RegisterValueChangedCallback(evt => OnTyped(evt.newValue));
			Add(m_Text);
		}

		private void AddSlider()
		{
			VisualElement slider;
			if (m_Parameter.Kind == ConsoleValueKind.Int)
			{
				m_SliderInt = new SliderInt((int)Math.Ceiling(m_Parameter.Min), (int)Math.Floor(m_Parameter.Max)) { focusable = false };
				m_SliderInt.RegisterValueChangedCallback(evt => Slide(ConsoleValue.From(evt.newValue)));
				slider = m_SliderInt;
			}
			else
			{
				m_Slider = new Slider((float)m_Parameter.Min, (float)m_Parameter.Max) { focusable = false };
				m_Slider.RegisterValueChangedCallback(evt => Slide(ConsoleValue.From(evt.newValue)));
				slider = m_Slider;
			}

			slider.AddToClassList("chirp-value__slider");
			// The drag captures the pointer, on an element inside the slider.
			slider.RegisterCallback<PointerCaptureOutEvent>(_ => Released?.Invoke(), TrickleDown.TrickleDown);
			Add(slider);
		}

		private void ShowOnSlider(in ConsoleValue value)
		{
			if (m_SliderInt != null)
				m_SliderInt.SetValueWithoutNotify(value.AsInt);
			m_Slider?.SetValueWithoutNotify(value.AsFloat);
		}

		private void OnTyped(string text)
		{
			if (CommandParser.TryParse(m_Parameter, text, out ConsoleValue value, out string error))
			{
				Problem = null;
				ShowOnSlider(value);
				Change(value);
			}
			else
			{
				// The parser checks the limits too. The value stays what it was.
				Problem = error;
				Changed?.Invoke(Value, false);
			}
		}

		private void Slide(in ConsoleValue value)
		{
			Value = value;
			Problem = null;
			m_Text.SetValueWithoutNotify(value.ToString());
			Changed?.Invoke(value, true);
		}

		private void Change(in ConsoleValue value)
		{
			Value = value;
			Changed?.Invoke(value, false);
		}
	}
}
