using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Every command and option of the <see cref="ConsoleRegistry"/> as rows: a search field, then the groups as foldouts, both in alphabetical order.
	/// The groups are listed when it is first shown, and again when the registry changes. A group's rows are made when it is first unfolded, and while
	/// the tab is on screen the options of the rows are read four times a second.
	/// </summary>
	/// <remarks>
	/// It lives as long as the window, which is one Play session, so nothing here outlives a session. It is beside the log and never around it:
	/// every control listens for its own changes only.
	/// </remarks>
	internal sealed class OptionsTab : ConsoleTab
	{
		/// <summary>Seconds between two reads of the options.</summary>
		public const float c_ReadInterval = 0.25f;

		/// <summary>
		/// Groups start unfolded, from the top, while their rows together are no more than this: about what fits. Laying out a row costs about a
		/// millisecond the first time.
		/// </summary>
		public const int c_RowsUnfoldedAtFirst = 30;

		private const string c_NoGroup = "General";

		private readonly TextField m_Search;
		private readonly ScrollView m_Scroll;
		private readonly Label m_Tip;
		private readonly List<ConsoleEntry> m_Entries = new List<ConsoleEntry>();
		private readonly List<Group> m_Groups = new List<Group>();
		private readonly Dictionary<ConsoleEntry, EntryRow> m_Rows = new Dictionary<ConsoleEntry, EntryRow>();
		private readonly Dictionary<Hotkey, ConsoleEntry> m_Hotkeys = new Dictionary<Hotkey, ConsoleEntry>();
		private readonly Dictionary<ConsoleEntry, string> m_HotkeyTexts = new Dictionary<ConsoleEntry, string>();
		// Whether each group is unfolded: as it was decided when first listed, or as a person left it.
		private readonly Dictionary<string, bool> m_Open = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
		private EntryRow m_TipRow;
		private int m_Version = -1;
		private string m_ToggleKeyName;
		private float m_NextRead;
		private bool m_TakeFocus;
		private Foldout m_Reveal;
		private int m_RevealIn;

		public OptionsTab(ObjectPicker picker)
		{
			Picker = picker;
			name = "chirp-console-options";
			AddToClassList("chirp-options");
			// It takes the keys, so that Escape and Ctrl+F reach the window. No text field does, so that hotkeys work.
			focusable = true;

			m_Search = new TextField { name = "chirp-console-options-search" };
			m_Search.AddToClassList("chirp-options__search");
			m_Search.textEdition.placeholder = "Search options";
			m_Search.RegisterValueChangedCallback(_ => Refresh());
			Add(m_Search);

			m_Scroll = new ScrollView(ScrollViewMode.Vertical) { focusable = false };
			m_Scroll.AddToClassList("chirp-options__scroll");
			Add(m_Scroll);

			// A panel in the game shows no tooltips of its own.
			m_Tip = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
			m_Tip.AddToClassList("chirp-options__tip");
			m_Tip.style.display = DisplayStyle.None;
			Add(m_Tip);

			RegisterCallback<NavigationMoveEvent>(OnNavigationMove);
		}

		public override string Title => "Options";

		/// <summary>The list of scene objects the rows pick from.</summary>
		public ObjectPicker Picker { get; }

		/// <summary>How many times the options were read. For tests.</summary>
		internal int Reads { get; private set; }

		/// <summary>The rows made so far, in no order. For tests.</summary>
		internal IReadOnlyCollection<EntryRow> Rows => m_Rows.Values;

		/// <summary>The groups' names as listed. For tests.</summary>
		internal IEnumerable<string> GroupNames
		{
			get
			{
				foreach (Group group in m_Groups)
					yield return group.Title;
			}
		}

		public override void OnShown()
		{
			m_TakeFocus = true;
			Build();
			foreach (EntryRow row in m_Rows.Values)
				row.OnShown();
			m_NextRead = 0;
		}

		public override void OnHidden()
		{
			HideTip(m_TipRow);
			foreach (EntryRow row in m_Rows.Values)
				row.OnHidden();
		}

		/// <summary>Unfolds a group and scrolls it into view, without a search.</summary>
		public void Reveal(string title)
		{
			m_Search.value = "";
			Build();
			Group group = m_Groups.Find(each => string.Equals(each.Title, title, StringComparison.OrdinalIgnoreCase));
			if (group == null)
				return;

			m_Open[group.Title] = true;
			Refresh();
			m_Reveal = group.Foldout;
			// The rows just made have no place until the panel has laid them out.
			m_RevealIn = 3;
		}

		public override void Tick()
		{
			if (m_TakeFocus)
			{
				m_TakeFocus = false;
				Focus();
			}

			Build();
			if (m_Reveal != null && --m_RevealIn <= 0)
			{
				m_Scroll.scrollOffset = new Vector2(0, m_Reveal.layout.y);
				m_Reveal = null;
			}

			if (Time.unscaledTime >= m_NextRead)
				ReadNow();
		}

		/// <summary>Reads every option whose row is on screen.</summary>
		internal void ReadNow()
		{
			float time = Time.unscaledTime;
			m_NextRead = time + c_ReadInterval;
			Reads++;
			for (int i = 0; i < m_Groups.Count; i++)
			{
				Group group = m_Groups[i];
				if (!group.IsShown || !group.Foldout.value)
					continue;

				for (int j = 0; j < group.Rows.Count; j++)
					group.Rows[j].Read(time);
			}
		}

		public override void FocusSearch()
		{
			m_Search.Focus();
			m_Search.SelectAll();
		}

		public override bool HandleEscape()
		{
			if (m_Search.value.Length == 0)
				return false;

			m_Search.value = "";
			Focus();
			return true;
		}

		/// <summary>The row of an entry by its typed name, or null. For tests.</summary>
		internal EntryRow Row(string typedName)
		{
			foreach (EntryRow row in m_Rows.Values)
			{
				if (row.Entry.TypedName == typedName)
					return row;
			}

			return null;
		}

		public void ShowTip(EntryRow row)
		{
			m_TipRow = row;
			m_Tip.text = row.tooltip;
			m_Tip.style.display = DisplayStyle.Flex;
			// Under the row, or over it at the bottom of the tab.
			Rect bounds = this.WorldToLocal(row.worldBound);
			bool below = bounds.yMax + 34 < layout.height;
			m_Tip.style.top = below ? bounds.yMax : StyleKeyword.Auto;
			m_Tip.style.bottom = below ? StyleKeyword.Auto : layout.height - bounds.yMin;
		}

		public void HideTip(EntryRow row)
		{
			if (row == null || row != m_TipRow)
				return;

			m_TipRow = null;
			m_Tip.style.display = DisplayStyle.None;
		}

		// Lists the groups, if the registry or what reads the keys changed since. A row that stays is kept, with what is in it.
		private void Build()
		{
			if (m_Version == ConsoleRegistry.Version && m_ToggleKeyName == ChirpConsole.ToggleKeyName)
				return;

			m_Version = ConsoleRegistry.Version;
			m_ToggleKeyName = ChirpConsole.ToggleKeyName;
			ConsoleRegistry.GetEntries(m_Entries);

			m_HotkeyTexts.Clear();
			// Only when something reads the keys.
			if (m_ToggleKeyName != null)
			{
				HotkeyMap.Build(m_Entries, m_ToggleKeyName, m_Hotkeys);
				foreach (KeyValuePair<Hotkey, ConsoleEntry> pair in m_Hotkeys)
					m_HotkeyTexts.Add(pair.Value, pair.Key.ToString());
			}

			var gone = new Dictionary<ConsoleEntry, EntryRow>(m_Rows);
			foreach (ConsoleEntry entry in m_Entries)
				gone.Remove(entry);
			foreach (KeyValuePair<ConsoleEntry, EntryRow> pair in gone)
			{
				HideTip(pair.Value);
				pair.Value.RemoveFromHierarchy();
				m_Rows.Remove(pair.Key);
			}

			ListGroups();
			Refresh();
		}

		private void ListGroups()
		{
			m_Entries.Sort(Compare);
			var before = new Dictionary<string, Group>(StringComparer.OrdinalIgnoreCase);
			foreach (Group old in m_Groups)
				before.Add(old.Title, old);
			m_Groups.Clear();

			Group group = null;
			foreach (ConsoleEntry entry in m_Entries)
			{
				string title = entry.Group.Length == 0 ? c_NoGroup : entry.Group;
				if (group == null || !string.Equals(group.Title, title, StringComparison.OrdinalIgnoreCase))
				{
					if (!before.Remove(title, out group))
						group = MakeGroup(title);
					group.Entries.Clear();
					m_Groups.Add(group);
				}

				group.Entries.Add(entry);
			}

			foreach (Group old in before.Values)
				old.Foldout.RemoveFromHierarchy();

			int unfolded = 0;
			for (int i = 0; i < m_Groups.Count; i++)
			{
				group = m_Groups[i];
				if (m_Scroll.childCount <= i || m_Scroll[i] != group.Foldout)
					m_Scroll.Insert(i, group.Foldout);
				if (!m_Open.TryGetValue(group.Title, out bool open))
					m_Open.Add(group.Title, open = unfolded + group.Entries.Count <= c_RowsUnfoldedAtFirst);
				if (open)
					unfolded += group.Entries.Count;
			}
		}

		private Group MakeGroup(string title)
		{
			var group = new Group(title);
			group.Foldout.RegisterValueChangedCallback(evt => OnFolded(evt, group));
			return group;
		}

		private void OnFolded(ChangeEvent<bool> evt, Group group)
		{
			// The toggles of the rows send the same event, and it passes the foldout.
			if (evt.target != group.Foldout)
				return;

			// A search opens every group for as long as it lasts.
			if (m_Search.value.Length == 0)
			{
				m_Open[group.Title] = evt.newValue;
				Refresh();
			}

			m_NextRead = 0;
		}

		// Folds and searches: which groups and rows are on screen. Rows that are on screen for the first time are made here.
		private void Refresh()
		{
			string search = m_Search.value;
			foreach (Group group in m_Groups)
			{
				bool open = search.Length > 0 || m_Open[group.Title];
				bool any = false;
				group.Rows.Clear();
				foreach (ConsoleEntry entry in group.Entries)
				{
					bool matches =
						entry.Path.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
						|| entry.TypedName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
					any |= matches;
					if (!m_Rows.TryGetValue(entry, out EntryRow row))
					{
						if (!open || !matches)
							continue;

						row = entry.IsOption ? new OptionRow(this, entry) : (EntryRow)new CommandRow(this, entry);
						m_Rows.Add(entry, row);
					}

					row.style.display = matches ? DisplayStyle.Flex : DisplayStyle.None;
					row.HotkeyText = m_HotkeyTexts.TryGetValue(entry, out string hotkey) ? hotkey : "";
					// Only a row that is not in its place is moved, so that one with the keys keeps them.
					int at = group.Rows.Count;
					if (group.Foldout.childCount <= at || group.Foldout[at] != row)
						group.Foldout.Insert(at, row);
					group.Rows.Add(row);
				}

				group.IsShown = any;
				group.Foldout.style.display = any ? DisplayStyle.Flex : DisplayStyle.None;
				group.Foldout.SetValueWithoutNotify(open);
			}

			m_NextRead = 0;
		}

		// The arrows would move the keys from the tab into a field, where no hotkey works.
		private void OnNavigationMove(NavigationMoveEvent evt)
		{
			if (evt.target != this)
				return;

			evt.StopPropagation();
			focusController?.IgnoreEvent(evt);
		}

		private static int Compare(ConsoleEntry left, ConsoleEntry right)
		{
			int group = string.Compare(
				left.Group.Length == 0 ? c_NoGroup : left.Group,
				right.Group.Length == 0 ? c_NoGroup : right.Group,
				StringComparison.OrdinalIgnoreCase
			);
			return group != 0 ? group : string.Compare(left.Label, right.Label, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>One group on screen.</summary>
		private sealed class Group
		{
			public Group(string title)
			{
				Title = title;
				Foldout = new Foldout { text = title, focusable = false };
				Foldout.AddToClassList("chirp-options__group");
			}

			public string Title { get; }

			public Foldout Foldout { get; }

			public List<ConsoleEntry> Entries { get; } = new List<ConsoleEntry>();

			/// <summary>Those of <see cref="Entries"/> that have a row, in order.</summary>
			public List<EntryRow> Rows { get; } = new List<EntryRow>();

			/// <summary>Whether the search leaves an entry of it.</summary>
			public bool IsShown { get; set; } = true;
		}
	}
}
