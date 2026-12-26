using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>A name and a value. The value's label has a fixed width, so that changing digits move nothing.</summary>
	internal sealed class Figure : VisualElement
	{
		private readonly Label m_Value;

		/// <param name="title">What it is; empty for a value alone.</param>
		/// <param name="width">The width of the value, in panel units.</param>
		public Figure(string title, float width)
		{
			AddToClassList("chirp-figure");
			pickingMode = PickingMode.Ignore;
			if (title.Length > 0)
			{
				var label = new Label(title) { enableRichText = false, pickingMode = PickingMode.Ignore };
				label.AddToClassList("chirp-figure__title");
				Add(label);
			}

			m_Value = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
			m_Value.AddToClassList("chirp-figure__value");
			m_Value.style.width = width;
			m_Value.RegisterCallback<AttachToPanelEvent>(_ => m_Value.EnsureTextCapacity(FigureText.c_Capacity));
			Add(m_Value);
		}

		public void Set(FigureText text) => m_Value.SetText(text.Text);

		/// <summary>What it shows. For tests.</summary>
		internal string Text => m_Value.text;
	}
}
