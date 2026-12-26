using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The channels seen so far, by name, each with a box that is filled while it is shown, under <i>All</i> and <i>None</i>. It stays open while
	/// boxes are ticked. Unity's <c>GenericDropdownMenu</c> closes on every choice and takes its look from outside the console.
	/// </summary>
	internal sealed class ChannelMenu : VisualElement
	{
		private const string c_DefaultName = "Default";

		private readonly LogStore m_Store;
		private readonly LogFilter m_Filter;
		private readonly ScrollView m_Items;
		private readonly List<(ushort Number, VisualElement Item)> m_Channels = new List<(ushort, VisualElement)>();
		private int m_ChannelCount;
		private bool m_HasOther;
		private int m_Revision;

		public ChannelMenu(LogStore store, LogFilter filter)
		{
			m_Store = store;
			m_Filter = filter;
			name = "chirp-console-channel-menu";
			AddToClassList("chirp-channel-menu");

			var bar = new VisualElement();
			bar.AddToClassList("chirp-channel-menu__bar");
			Add(bar);
			bar.Add(AddButton("chirp-console-channels-all", "All", m_Filter.ShowAllChannels));
			bar.Add(AddButton("chirp-console-channels-none", "None", m_Filter.HideAllChannels));

			m_Items = new ScrollView(ScrollViewMode.Vertical);
			Add(m_Items);
			style.display = DisplayStyle.None;
		}

		public bool IsOpen { get; private set; }

		/// <summary>Opens the menu under <paramref name="button"/>, or closes it when it is open.</summary>
		public void Toggle(VisualElement button)
		{
			if (Close())
				return;

			IsOpen = true;
			style.display = DisplayStyle.Flex;
			style.left = parent.WorldToLocal(button.worldBound).xMin;
			style.top = parent.WorldToLocal(button.worldBound).yMax;
			Fill();
		}

		/// <summary>False when it was not open.</summary>
		public bool Close()
		{
			if (!IsOpen)
				return false;

			IsOpen = false;
			style.display = DisplayStyle.None;
			return true;
		}

		/// <summary>Called once a frame while the tab is on screen.</summary>
		public void Tick()
		{
			if (!IsOpen)
				return;

			if (m_Store.Channels.Count != m_ChannelCount || m_Store.Channels.HasOther != m_HasOther)
				Fill();
			else if (m_Filter.Revision != m_Revision)
				ShowTicks();
		}

		private void Fill()
		{
			ChannelTable channels = m_Store.Channels;
			m_ChannelCount = channels.Count;
			m_HasOther = channels.HasOther;

			var seen = new List<(ushort Number, string Name)>();
			for (int i = 1; i < m_ChannelCount; i++)
				seen.Add(((ushort)i, channels.GetName((ushort)i)));
			seen.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
			// The lines of no channel have no name to sort by.
			seen.Insert(0, (ChannelTable.c_Default, c_DefaultName));
			if (m_HasOther)
				seen.Add((ChannelTable.c_Other, channels.GetName(ChannelTable.c_Other)));

			m_Items.Clear();
			m_Channels.Clear();
			foreach ((ushort number, string channel) in seen)
			{
				Button item = AddButton(null, "", () => m_Filter.SetChannelShown(number, !m_Filter.IsChannelShown(number)));
				item.AddToClassList("chirp-channel-menu__item");
				var box = new VisualElement { pickingMode = PickingMode.Ignore };
				box.AddToClassList("chirp-channel-menu__box");
				item.Add(box);
				var label = new Label(channel) { pickingMode = PickingMode.Ignore, enableRichText = false };
				if (number != ChannelTable.c_Default && number != ChannelTable.c_Other)
					label.style.color = LogRow.Readable(channels.GetColor(number));
				item.Add(label);
				m_Items.Add(item);
				m_Channels.Add((number, item));
			}

			ShowTicks();
		}

		private void ShowTicks()
		{
			m_Revision = m_Filter.Revision;
			foreach ((ushort number, VisualElement item) in m_Channels)
				item.EnableInClassList("chirp-channel-menu__item--on", m_Filter.IsChannelShown(number));
		}

		private static Button AddButton(string buttonName, string text, Action clicked)
		{
			var button = new Button(clicked)
			{
				name = buttonName,
				text = text,
				focusable = false,
			};
			button.AddToClassList("chirp-console__button");
			return button;
		}
	}
}
