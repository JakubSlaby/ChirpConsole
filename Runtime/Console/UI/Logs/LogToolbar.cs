using System;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Above the log: a button for each level with its count, the channel menu's button, the search field and <i>Clear</i>. It writes to the
	/// <see cref="LogFilter"/> and shows what the filter holds, whoever changed it.
	/// </summary>
	/// <remarks>
	/// The counts change with every line, so this element and everything above it keeps the rule of <see cref="LogsTab"/>: no
	/// <c>ChangeEvent</c> callback. The search field has its own, on itself.
	/// </remarks>
	internal sealed class LogToolbar : VisualElement
	{
		private const string c_OnClass = "chirp-log-toolbar__button--on";
		private const int c_CountCapacity = 12;

		private readonly LogStore m_Store;
		private readonly LogFilter m_Filter;
		private readonly LevelButton[] m_Levels;
		private readonly TextField m_Search;
		private int m_Version = -1;
		private int m_Revision = -1;

		public LogToolbar(LogStore store, LogFilter filter, ChannelMenu channels)
		{
			m_Store = store;
			m_Filter = filter;
			AddToClassList("chirp-log-toolbar");

			m_Levels = new[]
			{
				new LevelButton(this, "Debug", LogLevel.Debug, LogLevel.Debug),
				new LevelButton(this, "Log", LogLevel.Log, LogLevel.Log),
				new LevelButton(this, "Info", LogLevel.Info, LogLevel.Info),
				new LevelButton(this, "Warning", LogLevel.Warning, LogLevel.Warning),
				new LevelButton(this, "Error", LogLevel.Assert, LogLevel.Exception),
			};

			ChannelsButton = AddButton("chirp-console-channels", "Channels");
			ChannelsButton.clicked += () => channels.Toggle(ChannelsButton);

			m_Search = new TextField { name = "chirp-console-search", maxLength = LogFilter.c_MaxSearchLength };
			m_Search.AddToClassList("chirp-log-toolbar__search");
			m_Search.textEdition.placeholder = "Search";
			m_Search.RegisterValueChangedCallback(evt => m_Filter.Search = evt.newValue);
			Add(m_Search);

			Button clear = AddButton("chirp-console-clear", "Clear");
			clear.tooltip = "Forget every line";
			clear.clicked += m_Store.Clear;
		}

		public Button ChannelsButton { get; }

		/// <summary>Gives the search field the keys, with what is in it selected.</summary>
		public void FocusSearch()
		{
			m_Search.Focus();
			m_Search.SelectAll();
		}

		/// <summary>Empties the search. False when it was empty.</summary>
		public bool ClearSearch()
		{
			if (string.IsNullOrEmpty(m_Search.value) && m_Filter.Search.Length == 0)
				return false;

			m_Search.SetValueWithoutNotify("");
			m_Filter.Search = "";
			return true;
		}

		/// <summary>Called once a frame while the tab is on screen.</summary>
		public void Tick()
		{
			if (m_Filter.Revision != m_Revision)
			{
				m_Revision = m_Filter.Revision;
				foreach (LevelButton level in m_Levels)
					level.Button.EnableInClassList(c_OnClass, (m_Filter.LevelMask & level.Mask) != 0);
				ChannelsButton.EnableInClassList(c_OnClass, !m_Filter.ShowsAllChannels);
				if (m_Search.value != m_Filter.Search)
					m_Search.SetValueWithoutNotify(m_Filter.Search);
			}

			int version = m_Store.Version;
			if (version == m_Version)
				return;

			m_Version = version;
			foreach (LevelButton level in m_Levels)
				level.Show(m_Store);
		}

		private Button AddButton(string buttonName, string text)
		{
			var button = new Button
			{
				name = buttonName,
				text = text,
				focusable = false,
			};
			button.AddToClassList("chirp-console__button");
			Add(button);
			return button;
		}

		/// <summary>One button for the levels from one to another, with their count.</summary>
		private sealed class LevelButton
		{
			private readonly LogLevel m_From;
			private readonly LogLevel m_To;
			private readonly Label m_Count;
			private int m_Shown = -1;

			public LevelButton(LogToolbar toolbar, string title, LogLevel from, LogLevel to)
			{
				m_From = from;
				m_To = to;
				for (LogLevel level = from; level <= to; level++)
					Mask |= 1 << (int)level;

				Button = toolbar.AddButton("chirp-console-level-" + title.ToLowerInvariant(), "");
				Button.AddToClassList("chirp-log-toolbar__level");
				Button.tooltip = "Show or hide. Alt and a click shows only these.";

				var bar = new VisualElement { pickingMode = PickingMode.Ignore };
				bar.AddToClassList("chirp-log-row__level");
				bar.style.backgroundColor = LogRow.LevelColor((byte)to == (byte)LogLevel.Exception ? (byte)LogLevel.Error : (byte)to);
				Button.Add(bar);
				Button.Add(new Label(title) { pickingMode = PickingMode.Ignore });

				var count = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
				count.AddToClassList("chirp-log-toolbar__count");
				count.RegisterCallback<AttachToPanelEvent>(_ => count.EnsureTextCapacity(c_CountCapacity));
				Button.Add(count);
				m_Count = count;

				// Not Button.clicked, which does not fire with Alt held.
				Button.RegisterCallback<ClickEvent>(evt => toolbar.OnLevelClicked(Mask, evt.altKey));
			}

			public Button Button { get; }

			/// <summary>The bits of the levels this button stands for.</summary>
			public int Mask { get; }

			public void Show(LogStore store)
			{
				int count = 0;
				for (LogLevel level = m_From; level <= m_To; level++)
					count += store.GetLevelCount(level);
				if (count == m_Shown)
					return;

				m_Shown = count;
				m_Count.SetText(count);
			}
		}

		private void OnLevelClicked(int mask, bool only) => m_Filter.LevelMask = only ? mask : m_Filter.LevelMask ^ mask;
	}
}
