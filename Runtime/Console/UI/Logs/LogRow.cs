using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>One line of the log on screen. It is reused for other lines, and remembers which one it shows.</summary>
	internal sealed class LogRow : VisualElement
	{
		/// <summary>The most bytes of a message a row shows.</summary>
		public const int c_MaxMessageBytes = 512;

		private const float c_HiddenY = -1000;
		private const float c_MinLuminance = 0.42f;

		private static readonly Color[] s_LevelColors =
		{
			new Color32(0x8A, 0x90, 0x99, 0xFF), // Debug
			new Color32(0xD6, 0xDA, 0xE0, 0xFF), // Log
			new Color32(0x7C, 0xC4, 0xF5, 0xFF), // Info
			new Color32(0xF2, 0xC1, 0x4E, 0xFF), // Warning
			new Color32(0xFF, 0x9A, 0x6B, 0xFF), // Assert
			new Color32(0xFF, 0x7B, 0x72, 0xFF), // Error
			new Color32(0xFF, 0x6B, 0x9A, 0xFF), // Exception
		};

		private readonly Label m_Time;
		private readonly VisualElement m_Level;
		private readonly Label m_Channel;
		private readonly Label m_Message;
		private readonly Label m_Count;
		private float m_Y;
		private bool m_Selected;
		private bool m_CountShown = true;

		public LogRow()
		{
			AddToClassList("chirp-log-row");
			pickingMode = PickingMode.Ignore;
			// The rows move with every new line. This moves their geometry on the GPU instead of building it again.
			usageHints = UsageHints.DynamicTransform;

			m_Time = AddLabel("chirp-log-row__time", TimeText.c_MaxLength);
			m_Level = new VisualElement { pickingMode = PickingMode.Ignore };
			m_Level.AddToClassList("chirp-log-row__level");
			Add(m_Level);
			m_Channel = AddLabel("chirp-log-row__channel", 0);
			m_Message = AddLabel("chirp-log-row__message", c_MaxMessageBytes);
			m_Count = AddLabel("chirp-log-row__count", 16);
			ShowCount(false);
			Hide();
		}

		/// <summary>The line this row shows, or -1.</summary>
		public long Sequence { get; private set; } = -1;

		/// <summary>The repeat count this row shows.</summary>
		public int RepeatCount { get; private set; }

		/// <summary>The message as shown. Makes a string, so for tests only.</summary>
		internal string MessageText => m_Message.text;

		/// <summary>The time as shown. Makes a string, so for tests only.</summary>
		internal string TimeLabelText => m_Time.text;

		/// <summary>The count as shown, empty for a line seen once. Makes a string, so for tests only.</summary>
		internal string CountText => m_CountShown ? m_Count.text : "";

		/// <summary>The channel as shown.</summary>
		internal string ChannelText => m_Channel.text;

		/// <summary>The colour a level's bar and text have.</summary>
		public static Color LevelColor(byte level) => s_LevelColors[Math.Min(level, (byte)(s_LevelColors.Length - 1))];

		/// <summary>The colour, mixed with white until it can be read on the dark window. Chirp picks channel colours without a background in mind.</summary>
		public static Color Readable(Color color)
		{
			float luminance = 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b;
			if (luminance >= c_MinLuminance)
				return color;

			color = Color.Lerp(color, Color.white, (c_MinLuminance - luminance) / (1 - luminance));
			color.a = 1;
			return color;
		}

		/// <summary>Shows a line. Allocates nothing once the labels have grown to the texts they get.</summary>
		public void Bind(long sequence, in LogEntry entry, string channel, Color channelColor, ReadOnlySpan<char> time, ReadOnlySpan<byte> message)
		{
			Sequence = sequence;
			RepeatCount = entry.RepeatCount;

			Color color = LevelColor(entry.Level);
			m_Level.style.backgroundColor = color;
			m_Time.SetText(time);
			m_Channel.text = channel ?? "";
			m_Channel.style.color = Readable(channelColor);
			m_Message.SetTextUtf8(message);
			m_Message.style.color = color;

			ShowCount(entry.RepeatCount > 1);
			if (entry.RepeatCount > 1)
			{
				Span<char> count = stackalloc char[12];
				count[0] = 'x';
				entry.RepeatCount.TryFormat(count.Slice(1), out int digits);
				m_Count.SetText(count.Slice(0, digits + 1));
			}
		}

		/// <summary>Puts the row at this height in the list.</summary>
		public void MoveTo(float y)
		{
			if (y == m_Y)
				return;

			m_Y = y;
			style.translate = new Translate(0, y);
		}

		/// <summary>Takes the row out of view and forgets its line.</summary>
		public void Hide()
		{
			Sequence = -1;
			MoveTo(c_HiddenY);
		}

		/// <summary>Makes the next bind happen even for the same line.</summary>
		public void Invalidate() => Sequence = -1;

		public void SetSelected(bool selected)
		{
			if (selected == m_Selected)
				return;

			m_Selected = selected;
			EnableInClassList("chirp-log-row--selected", selected);
		}

		private void ShowCount(bool shown)
		{
			if (shown == m_CountShown)
				return;

			m_CountShown = shown;
			m_Count.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private Label AddLabel(string className, int capacity)
		{
			var label = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
			label.AddToClassList(className);
			// Unity ignores the request, with a warning, while the label is on no panel.
			if (capacity > 0)
				label.RegisterCallback<AttachToPanelEvent>(_ => label.EnsureTextCapacity(capacity));
			Add(label);
			return label;
		}
	}
}
