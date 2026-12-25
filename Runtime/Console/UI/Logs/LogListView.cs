using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The lines of a <see cref="LogStore"/> that pass a <see cref="LogFilter"/>, one row each. It has only as many rows as fit, and a row belongs to
	/// a line by the line's number modulo the number of rows: a new line changes the text of one row and moves the others. The number is the sequence
	/// number while nothing is filtered, and the filter's own otherwise, which has no gaps either.
	/// </summary>
	/// <remarks>
	/// Unity's <c>ListView</c> is keyed by index. Once the store is full each new line moves every index, so it would rebind every visible row.
	/// </remarks>
	internal sealed class LogListView : VisualElement
	{
		/// <summary>The height of a row. <c>.chirp-log-row</c> in the style sheet has the same.</summary>
		public const int c_RowHeight = 16;

		// More than a row shows, because tags and marks are taken out of it.
		private const int c_SourceBytes = 2 * LogRow.c_MaxMessageBytes;

		private readonly LogStore m_Store;
		private readonly VisualElement m_Empty;
		private readonly VisualElement m_Viewport;
		private readonly Scroller m_Scroller;
		private readonly byte[] m_Source = new byte[c_SourceBytes];
		private readonly byte[] m_Text = new byte[LogRow.c_MaxMessageBytes];
		private LogRow[] m_Rows = Array.Empty<LogRow>();
		private LogTimeMode m_TimeMode = LogTimeMode.Clock;
		private float m_Height;

		// The place in the log: the first line in view and how much of it is above the edge. It survives the store dropping older lines.
		private long m_Anchor;
		private float m_AnchorOffset;
		// Where the selected line was when it was last in the list, so that a change of the filter can put it back there.
		private bool m_SelectedInView;
		private double m_SelectedY;
		private bool m_Following = true;

		// The lines listed, as of the last refresh: all of the store's from m_First, or the filter's.
		private bool m_Filtered;
		private long m_First;
		private int m_Count;
		private int m_Revision;
		private double m_Top;
		private int m_Version = -1;
		private int m_Generation;
		private bool m_Dirty = true;
		private bool m_Scrolled;
		private bool m_SyncingScroller;
		private long m_Selected = -1;

		/// <param name="filter">A filter over the same store; null for one of the list's own, which lets everything pass until it is changed.</param>
		public LogListView(LogStore store, LogFilter filter = null)
		{
			m_Store = store;
			Filter = filter ?? new LogFilter(store);
			m_Revision = Filter.Revision;
			m_Generation = store.Generation;
			AddToClassList("chirp-log-list");
			focusable = true;

			m_Viewport = new VisualElement();
			m_Viewport.AddToClassList("chirp-log-list__viewport");
			Add(m_Viewport);

			m_Scroller = new Scroller(0, 0, OnScrollerMoved, SliderDirection.Vertical);
			m_Scroller.AddToClassList("chirp-log-list__scroller");
			Add(m_Scroller);

			m_Empty = new VisualElement { pickingMode = PickingMode.Ignore };
			m_Empty.AddToClassList("chirp-log-list__empty");
			m_Empty.style.display = DisplayStyle.None;
			Add(m_Empty);
			var emptyText = new Label("No lines match") { pickingMode = PickingMode.Ignore };
			m_Empty.Add(emptyText);
			var reset = new Button(() => Filter.Reset())
			{
				name = "chirp-console-reset-filters",
				text = "Reset filters",
				focusable = false,
			};
			reset.AddToClassList("chirp-console__button");
			m_Empty.Add(reset);

			m_Viewport.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
			m_Viewport.RegisterCallback<PointerDownEvent>(OnPointerDown);
			RegisterCallback<WheelEvent>(OnWheel);
			RegisterCallback<KeyDownEvent>(OnKeyDown);
			RegisterCallback<NavigationMoveEvent>(OnNavigationMove);
		}

		/// <summary>Raised when another line is selected, with its sequence number, or -1 when the log was cleared.</summary>
		public event Action<long> SelectionChanged;

		/// <summary>What the list shows of the store.</summary>
		public LogFilter Filter { get; }

		/// <summary>The selected line, or -1. It stays selected when the store drops it or the filter hides it.</summary>
		public long Selected => m_Selected;

		/// <summary>Whether the newest line is kept in view.</summary>
		public bool Following => m_Following;

		public LogTimeMode TimeMode
		{
			get => m_TimeMode;
			set
			{
				if (value == m_TimeMode)
					return;

				m_TimeMode = value;
				EnableInClassList("chirp-log-list--no-time", value == LogTimeMode.Off);
				foreach (LogRow row in m_Rows)
					row.Invalidate();
				m_Dirty = true;
			}
		}

		/// <summary>The rows, in no order. For tests.</summary>
		internal ReadOnlySpan<LogRow> Rows => m_Rows;

		/// <summary>How many times a row was given a line. For tests.</summary>
		internal int BindCount { get; private set; }

		/// <summary>Whether the list says that no line passes the filter. For tests.</summary>
		internal bool ShowsNoMatch => m_Empty.style.display == DisplayStyle.Flex;

		/// <summary>Brings the rows up to date, if the store or the filter changed or the list was moved since the last call.</summary>
		public void Tick()
		{
			// Read before the range: a line that arrives in between changes the version again, and the next frame sees it.
			int version = m_Store.Version;
			if (version == m_Version && !m_Dirty && Filter.Revision == m_Revision)
				return;

			m_Version = version;
			Refresh();
		}

		/// <summary>Moves the view down by this many pixels, or up when negative. Reaching the end follows the newest line again.</summary>
		public void ScrollBy(double pixels) => ScrollTo(m_Top + pixels);

		/// <summary>Moves the view to the newest line and keeps it there.</summary>
		public void ScrollToEnd()
		{
			m_Following = true;
			m_Dirty = true;
		}

		/// <summary>Selects a line and raises <see cref="SelectionChanged"/>.</summary>
		public void Select(long sequence)
		{
			if (sequence == m_Selected)
				return;

			m_Selected = sequence;
			m_SelectedInView = false;
			m_Dirty = true;
			foreach (LogRow row in m_Rows)
				row.SetSelected(row.Sequence >= 0 && row.Sequence == sequence);
			SelectionChanged?.Invoke(sequence);
		}

		private long SequenceAt(int index) => m_Filtered ? Filter.SequenceAt(index) : m_First + index;

		private int IndexAtOrAfter(long sequence) => m_Filtered ? Filter.IndexAtOrAfter(sequence) : (int)Math.Min(Math.Max(sequence - m_First, 0), m_Count);

		private bool TryIndexOf(long sequence, out int index)
		{
			index = sequence < 0 ? m_Count : IndexAtOrAfter(sequence);
			return index < m_Count && SequenceAt(index) == sequence;
		}

		private void ScrollTo(double top)
		{
			// The positions below are those of the filter as it is now.
			if (Filter.Revision != m_Revision)
				Refresh();

			m_Top = Math.Max(0, top);
			long index = (long)(m_Top / c_RowHeight);
			// Past the end the refresh brings the view back, whatever line it is.
			m_Anchor = index < m_Count ? SequenceAt((int)index) : long.MaxValue;
			m_AnchorOffset = (float)(m_Top % c_RowHeight);
			m_Following = false;
			m_Scrolled = true;
			m_Dirty = true;
		}

		private void Refresh()
		{
			int generation = m_Store.Generation;
			if (generation != m_Generation)
			{
				m_Generation = generation;
				m_Following = true;
				Select(-1);
			}

			m_Dirty = false;
			bool changed = Filter.Revision != m_Revision;
			m_Revision = Filter.Revision;
			m_Filtered = Filter.IsActive;
			m_Store.GetRange(out m_First, out int stored);
			if (m_Filtered)
			{
				Filter.Update();
				m_Count = Filter.Count;
			}
			else
			{
				m_Count = stored;
			}

			ShowNoMatch(m_Count == 0 && stored > 0);

			double last = Math.Max(0, (double)m_Count * c_RowHeight - m_Height);
			if (changed && m_SelectedInView && TryIndexOf(m_Selected, out int selected))
			{
				m_Following = false;
				m_Top = (double)selected * c_RowHeight - m_SelectedY;
			}
			else if (m_Following)
			{
				m_Top = last;
			}
			else
			{
				// The line that was at the top, or else the next one that is listed.
				int index = IndexAtOrAfter(m_Anchor);
				float offset = index < m_Count && SequenceAt(index) == m_Anchor ? m_AnchorOffset : 0;
				m_Top = (double)index * c_RowHeight + offset;
			}

			if (m_Top >= last)
			{
				m_Top = last;
				// Only when somebody scrolled there or changed the filter. A view that stands still on old lines must not start to follow by itself.
				m_Following |= m_Scrolled || changed;
			}

			m_Top = Math.Max(0, m_Top);
			m_Scrolled = false;

			int firstIndex = (int)(m_Top / c_RowHeight);
			float y = (float)(firstIndex * (double)c_RowHeight - m_Top);
			if (firstIndex < m_Count)
			{
				m_Anchor = SequenceAt(firstIndex);
				m_AnchorOffset = -y;
			}

			long number = m_Filtered ? Filter.NumberAt(firstIndex) : m_First + firstIndex;
			for (int i = 0; i < m_Rows.Length; i++, y += c_RowHeight)
			{
				LogRow row = m_Rows[(int)((number + i) % m_Rows.Length)];
				long sequence = firstIndex + i < m_Count ? SequenceAt(firstIndex + i) : -1;
				if (sequence < 0 || !m_Store.TryGetEntry(sequence, out LogEntry entry))
				{
					row.Hide();
					row.SetSelected(false);
					continue;
				}

				if (row.Sequence != sequence || row.RepeatCount != entry.RepeatCount)
					Bind(row, sequence, entry);
				row.MoveTo(y);
			}

			if (TryIndexOf(m_Selected, out int at))
			{
				m_SelectedY = (double)at * c_RowHeight - m_Top;
				m_SelectedInView = m_SelectedY > -c_RowHeight && m_SelectedY < m_Height;
			}

			SyncScroller(last);
		}

		private void ShowNoMatch(bool shown)
		{
			if (shown != ShowsNoMatch)
				m_Empty.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private void Bind(LogRow row, long sequence, in LogEntry entry)
		{
			BindCount++;

			Span<char> time = stackalloc char[TimeText.c_MaxLength];
			int timeLength = 0;
			if (m_TimeMode == LogTimeMode.Clock)
				timeLength = TimeText.WriteClock(entry.FirstTicks, TimeZoneInfo.Local.GetUtcOffset(new DateTime(entry.FirstTicks, DateTimeKind.Utc)).Ticks, time);
			else if (m_TimeMode == LogTimeMode.SinceLaunch)
				timeLength = TimeText.WriteSinceLaunch(entry.FirstTicks, ChirpConsole.LaunchTicks, time);

			int source = Math.Max(0, m_Store.CopyMessage(sequence, m_Source));
			int text = RowText.WriteFirstLine(m_Source.AsSpan(0, source), (entry.Flags & LogFlags.Markdown) != 0, m_Text);

			row.Bind(sequence, entry, m_Store.Channels.GetName(entry.Channel), ChannelColor(entry.Channel), time.Slice(0, timeLength), m_Text.AsSpan(0, text));
			row.SetSelected(sequence == m_Selected);
		}

		private Color ChannelColor(ushort channel) => channel == ChannelTable.c_Other ? Color.gray : m_Store.Channels.GetColor(channel);

		private void SyncScroller(double last)
		{
			m_SyncingScroller = true;
			m_Scroller.highValue = (float)last;
			m_Scroller.value = (float)m_Top;
			m_Scroller.Adjust(last > 0 ? (float)(m_Height / (m_Count * (double)c_RowHeight)) : 1);
			m_SyncingScroller = false;
		}

		private void OnScrollerMoved(float value)
		{
			if (!m_SyncingScroller)
				ScrollTo(value);
		}

		private void OnGeometryChanged(GeometryChangedEvent evt)
		{
			float height = evt.newRect.height;
			if (height == m_Height)
				return;

			m_Height = height;
			int needed = height > 0 ? Mathf.CeilToInt(height / c_RowHeight) + 1 : 0;
			if (needed != m_Rows.Length)
				ResizeRows(needed);

			// Now and not in the next frame, which would show new rows empty for one.
			Refresh();
		}

		private void ResizeRows(int needed)
		{
			int kept = Math.Min(needed, m_Rows.Length);
			for (int i = needed; i < m_Rows.Length; i++)
				m_Rows[i].RemoveFromHierarchy();

			Array.Resize(ref m_Rows, needed);
			for (int i = kept; i < needed; i++)
			{
				m_Rows[i] = new LogRow();
				m_Viewport.Add(m_Rows[i]);
			}
		}

		private void OnPointerDown(PointerDownEvent evt)
		{
			if (evt.button != 0)
				return;

			if (Filter.Revision != m_Revision)
				Refresh();

			long index = (long)((m_Top + evt.localPosition.y) / c_RowHeight);
			if (index >= 0 && index < m_Count)
				Select(SequenceAt((int)index));
		}

		private void OnWheel(WheelEvent evt)
		{
			ScrollBy(evt.delta.y * c_RowHeight);
			evt.StopPropagation();
		}

		private void OnKeyDown(KeyDownEvent evt)
		{
			switch (evt.keyCode)
			{
				case KeyCode.UpArrow:
					ScrollBy(-c_RowHeight);
					break;
				case KeyCode.DownArrow:
					ScrollBy(c_RowHeight);
					break;
				case KeyCode.PageUp:
					ScrollBy(c_RowHeight - m_Height);
					break;
				case KeyCode.PageDown:
					ScrollBy(m_Height - c_RowHeight);
					break;
				case KeyCode.Home:
					ScrollTo(0);
					break;
				case KeyCode.End:
					ScrollToEnd();
					break;
				default:
					return;
			}

			evt.StopPropagation();
		}

		// The arrow keys scroll. Without this they would also move the focus away.
		private void OnNavigationMove(NavigationMoveEvent evt)
		{
			evt.StopPropagation();
			focusController?.IgnoreEvent(evt);
		}
	}
}
