using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// One line in full: when, where, the whole message and the stack trace, all selectable. The only part of the log that makes strings, and it does so
	/// for this line alone. It keeps them, so the line stays readable after the store has dropped it.
	/// </summary>
	internal sealed class LogDetail : VisualElement
	{
		internal const string c_NoTrace = "No stack trace: Chirp records one from Assert up";

		private readonly Label m_Header;
		private readonly Label m_Notes;
		private readonly Label m_Message;
		private readonly Label m_Trace;
		private readonly Button m_Copy;
		private readonly ScrollView m_Scroll;
		private long m_Sequence = -1;
		private int m_RepeatCount;

		public LogDetail()
		{
			AddToClassList("chirp-log-detail");

			var bar = new VisualElement();
			bar.AddToClassList("chirp-log-detail__bar");
			Add(bar);
			m_Header = AddLabel(bar, "chirp-log-detail__header");
			m_Copy = new Button(Copy)
			{
				name = "chirp-console-copy",
				text = "Copy",
				focusable = false,
			};
			m_Copy.AddToClassList("chirp-console__button");
			bar.Add(m_Copy);

			m_Scroll = new ScrollView(ScrollViewMode.Vertical);
			m_Scroll.AddToClassList("chirp-log-detail__scroll");
			Add(m_Scroll);
			m_Notes = AddLabel(m_Scroll, "chirp-log-detail__notes");
			m_Message = AddLabel(m_Scroll, "chirp-log-detail__message");
			m_Message.enableRichText = true;
			m_Message.selection.isSelectable = true;
			m_Trace = AddLabel(m_Scroll, "chirp-log-detail__trace");
			m_Trace.selection.isSelectable = true;

			ShowNothing();
		}

		/// <summary>What <see cref="Copy"/> puts on the clipboard: the message without tags and markdown marks, then the trace.</summary>
		public string PlainText { get; private set; }

		internal string HeaderText => m_Header.text;
		internal string NotesText => m_Notes.text;
		internal string MessageText => m_Message.text;
		internal string TraceText => m_Trace.text;

		/// <summary>Shows a line of the store. Shows nothing when it is gone already.</summary>
		public void Show(LogStore store, long sequence)
		{
			if (!store.TryGetEntry(sequence, out LogEntry entry))
			{
				ShowNothing();
				return;
			}

			var messageBytes = new byte[entry.MessageBytes];
			var traceBytes = new byte[entry.TraceBytes];
			if (store.CopyMessage(sequence, messageBytes) < 0 || store.CopyTrace(sequence, traceBytes) < 0)
			{
				ShowNothing();
				return;
			}

			bool markdown = (entry.Flags & LogFlags.Markdown) != 0;
			string message = Encoding.UTF8.GetString(messageBytes);
			string trace = Encoding.UTF8.GetString(traceBytes);
			if (markdown)
				message = LoggingMarkdownUtil.Parse(message, (store.Channels.GetLogger(entry.Channel) ?? Chirp.Logger).Style);

			m_Sequence = sequence;
			SetHeader(store, entry);
			SetText(m_Notes, Notes(store, entry));
			SetText(m_Message, message);
			m_Message.style.color = LogRow.LevelColor(entry.Level);
			SetText(m_Trace, trace);

			var plain = new byte[messageBytes.Length];
			string text = Encoding.UTF8.GetString(plain, 0, RowText.WriteAll(messageBytes, markdown, plain));
			PlainText = trace.Length > 0 ? text + "\n" + trace : text;

			m_Copy.SetEnabled(true);
			m_Scroll.scrollOffset = Vector2.zero;
		}

		/// <summary>Empties the pane.</summary>
		public void ShowNothing()
		{
			m_Sequence = -1;
			PlainText = "";
			m_Header.text = "Select a line to see all of it";
			SetText(m_Notes, "");
			SetText(m_Message, "");
			SetText(m_Trace, "");
			m_Copy.SetEnabled(false);
		}

		/// <summary>Keeps the times and the count right while the shown line repeats.</summary>
		public void Tick(LogStore store)
		{
			if (m_Sequence >= 0 && store.TryGetEntry(m_Sequence, out LogEntry entry) && entry.RepeatCount != m_RepeatCount)
				SetHeader(store, entry);
		}

		/// <summary>Puts <see cref="PlainText"/> on the system's clipboard.</summary>
		public void Copy() => GUIUtility.systemCopyBuffer = PlainText;

		private void SetHeader(LogStore store, in LogEntry entry)
		{
			m_RepeatCount = entry.RepeatCount;
			var header = new StringBuilder(Time(entry.FirstTicks));
			if (entry.RepeatCount > 1)
				header.Append(" to ").Append(Time(entry.LastTicks)).Append(", ").Append(entry.RepeatCount).Append(" times");

			header.Append(" | ").Append(((LogLevel)entry.Level).ToString());
			string channel = store.Channels.GetName(entry.Channel);
			if (!string.IsNullOrEmpty(channel))
				header.Append(" | ").Append(channel);
			m_Header.text = header.ToString();
		}

		private static string Time(long utcTicks) => new DateTime(utcTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);

		private static string Notes(LogStore store, in LogEntry entry)
		{
			var notes = new StringBuilder();
			if ((entry.Flags & LogFlags.MessageCut) != 0)
				notes.Append("Message cut at ").Append(store.MaxTextBytes / 1024).Append(" KiB");
			if ((entry.Flags & LogFlags.TraceCut) != 0)
				notes.Append(notes.Length > 0 ? "\n" : "").Append("Stack trace cut at ").Append(store.MaxTextBytes / 1024).Append(" KiB");
			if (entry.TraceBytes == 0)
				notes.Append(notes.Length > 0 ? "\n" : "").Append(c_NoTrace);
			return notes.ToString();
		}

		private static void SetText(Label label, string text)
		{
			label.selection.SelectNone();
			label.text = text;
			label.style.display = text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private static Label AddLabel(VisualElement parent, string className)
		{
			var label = new Label { enableRichText = false };
			label.AddToClassList(className);
			parent.Add(label);
			return label;
		}
	}
}
