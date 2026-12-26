using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The scene objects that fit a parameter, over the window: by name with the path, with a search field and a switch for the inactive ones. Up,
	/// Down and Enter work from the search field, and Escape closes it.
	/// </summary>
	/// <remarks>It is a child of the window, beside the tabs and never around the log: its fields listen for their own changes.</remarks>
	internal sealed class ObjectPicker : VisualElement
	{
		private const int c_RowHeight = 16;
		private const string c_MarkedClass = "chirp-picker__item--marked";

		private readonly Label m_Title;
		private readonly TextField m_Search;
		private readonly Toggle m_Inactive;
		private readonly ListView m_List;
		private readonly Label m_Empty;
		private readonly List<SceneObject> m_All = new List<SceneObject>();
		private readonly List<SceneObject> m_Shown = new List<SceneObject>();
		private ConsoleParameter m_Parameter;
		private Action<SceneObject> m_Picked;
		private VisualElement m_Return;
		private int m_Marked;

		public ObjectPicker()
		{
			name = "chirp-console-picker";
			AddToClassList("chirp-picker");
			style.display = DisplayStyle.None;

			var bar = new VisualElement();
			bar.AddToClassList("chirp-picker__bar");
			Add(bar);

			m_Title = new Label { enableRichText = false };
			m_Title.AddToClassList("chirp-picker__title");
			bar.Add(m_Title);

			m_Search = new TextField { name = "chirp-console-picker-search" };
			m_Search.AddToClassList("chirp-picker__search");
			m_Search.textEdition.placeholder = "Search";
			m_Search.RegisterValueChangedCallback(_ => Filter());
			bar.Add(m_Search);

			m_Inactive = new Toggle { name = "chirp-console-picker-inactive", text = "Inactive", focusable = false };
			m_Inactive.AddToClassList("chirp-picker__inactive");
			m_Inactive.RegisterValueChangedCallback(_ => Filter());
			bar.Add(m_Inactive);

			var close = new Button(() => Close())
			{
				name = "chirp-console-picker-close",
				text = "×",
				focusable = false,
			};
			close.AddToClassList("chirp-console__button");
			bar.Add(close);

			m_Empty = new Label { enableRichText = false };
			m_Empty.AddToClassList("chirp-picker__empty");
			Add(m_Empty);

			m_List = new ListView(m_Shown, c_RowHeight, MakeItem, BindItem)
			{
				selectionType = SelectionType.None,
				focusable = false,
			};
			m_List.AddToClassList("chirp-picker__list");
			Add(m_List);

			// Before the search field sees them.
			RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
			RegisterCallback<NavigationMoveEvent>(Swallow, TrickleDown.TrickleDown);
			RegisterCallback<NavigationSubmitEvent>(Swallow, TrickleDown.TrickleDown);
		}

		public bool IsOpen => m_Picked != null;

		/// <summary>The listed objects. For tests.</summary>
		internal IReadOnlyList<SceneObject> Shown => m_Shown;

		/// <summary>What it says in place of the list, or null. For tests.</summary>
		internal string EmptyText => m_Empty.style.display == DisplayStyle.Flex ? m_Empty.text : null;

		/// <summary>Lists the objects that fit <paramref name="parameter"/>.</summary>
		/// <param name="parameter">A scene object parameter.</param>
		/// <param name="picked">Called with the object, after the picker has closed.</param>
		/// <param name="returnTo">What gets the keys back when it closes without a pick.</param>
		public void Open(ConsoleParameter parameter, Action<SceneObject> picked, VisualElement returnTo)
		{
			m_Parameter = parameter;
			m_Picked = picked;
			m_Return = returnTo;
			m_Title.text = "Pick a " + parameter.TypeName;
			m_Search.SetValueWithoutNotify("");
			SceneObjects.Find(parameter.Type, m_All);
			style.display = DisplayStyle.Flex;
			Filter();
			m_Search.Focus();
		}

		/// <summary>False when it was not open.</summary>
		public bool Close()
		{
			if (!IsOpen)
				return false;

			VisualElement returnTo = m_Return;
			Hide();
			returnTo?.Focus();
			return true;
		}

		public void FocusSearch()
		{
			m_Search.Focus();
			m_Search.SelectAll();
		}

		/// <summary>Takes the object at this place in the list.</summary>
		internal void Pick(int index)
		{
			if (index < 0 || index >= m_Shown.Count)
				return;

			SceneObject found = m_Shown[index];
			// Destroyed since the list was made.
			if (found.Target == null)
			{
				SceneObjects.Find(m_Parameter.Type, m_All);
				Filter();
				return;
			}

			Action<SceneObject> picked = m_Picked;
			VisualElement returnTo = m_Return;
			Hide();
			returnTo?.Focus();
			picked?.Invoke(found);
		}

		// Nothing of the scene is kept while it is closed.
		private void Hide()
		{
			m_Picked = null;
			m_Return = null;
			m_Parameter = null;
			m_All.Clear();
			m_Shown.Clear();
			m_List.Rebuild();
			style.display = DisplayStyle.None;
		}

		private void Filter()
		{
			string search = m_Search.value;
			m_Shown.Clear();
			bool hidden = false;
			foreach (SceneObject found in m_All)
			{
				if (found.Target == null || found.Path.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
					continue;

				if (!m_Inactive.value && !IsActive(found.Target))
					hidden = true;
				else
					m_Shown.Add(found);
			}

			m_Marked = 0;
			m_Empty.style.display = m_Shown.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
			if (m_Shown.Count == 0)
			{
				m_Empty.text =
					m_All.Count == 0 ? $"No {m_Parameter.TypeName} in the loaded scenes"
					: hidden ? "Only inactive ones fit: turn on Inactive"
					: "No object matches";
			}

			m_List.style.display = m_Shown.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
			m_List.RefreshItems();
		}

		private static bool IsActive(Object target) => (target is Component component ? component.gameObject : (GameObject)target).activeInHierarchy;

		private VisualElement MakeItem()
		{
			var item = new VisualElement();
			item.AddToClassList("chirp-picker__item");
			var itemName = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
			itemName.AddToClassList("chirp-picker__name");
			item.Add(itemName);
			var path = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
			path.AddToClassList("chirp-picker__path");
			item.Add(path);
			item.RegisterCallback<ClickEvent>(_ => Pick((int)item.userData));
			return item;
		}

		private void BindItem(VisualElement item, int index)
		{
			item.userData = index;
			((Label)item[0]).text = m_Shown[index].Name;
			((Label)item[1]).text = m_Shown[index].Path;
			item.EnableInClassList(c_MarkedClass, index == m_Marked);
		}

		private void OnKeyDown(KeyDownEvent evt)
		{
			switch (evt.keyCode)
			{
				case KeyCode.UpArrow:
				case KeyCode.DownArrow:
					m_Marked = Mathf.Clamp(m_Marked + (evt.keyCode == KeyCode.UpArrow ? -1 : 1), 0, Mathf.Max(0, m_Shown.Count - 1));
					m_List.RefreshItems();
					if (m_Shown.Count > 0)
						m_List.ScrollToItem(m_Marked);
					break;
				case KeyCode.Return:
				case KeyCode.KeypadEnter:
					Pick(m_Marked);
					break;
				default:
					if (evt.character != '\t' && evt.character != '\n' && evt.character != '\r')
						return;
					break;
			}

			Swallow(evt);
		}

		private void Swallow(EventBase evt)
		{
			evt.StopImmediatePropagation();
			focusController?.IgnoreEvent(evt);
		}
	}
}
