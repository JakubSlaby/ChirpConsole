using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>One tab of the <see cref="ConsoleWindow"/>. Only the open one is on screen, and only it does anything each frame.</summary>
	internal abstract class ConsoleTab : VisualElement
	{
		/// <summary>The text of its button.</summary>
		public abstract string Title { get; }

		/// <summary>Called when it comes on screen: the console opens with it, or it is chosen.</summary>
		public virtual void OnShown() { }

		/// <summary>Called before it leaves the screen.</summary>
		public virtual void OnHidden() { }

		/// <summary>Called once a frame while it is on screen.</summary>
		public virtual void Tick() { }

		/// <summary>Gives its search field the keys, for Ctrl or Cmd with F.</summary>
		public virtual void FocusSearch() { }

		/// <summary>Closes or empties one thing for Escape. False when there is nothing, and the console closes.</summary>
		public virtual bool HandleEscape() => false;
	}
}
