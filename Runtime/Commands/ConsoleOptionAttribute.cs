using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Makes a property or field a console option. A static one is always there; an instance one is there while an object of its
	/// <see cref="ConsoleOptionsAttribute"/> class is registered. The member must be <c>internal</c> or <c>public</c>; without a setter that is, it is
	/// shown but cannot be changed.
	/// </summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = false)]
	public sealed class ConsoleOptionAttribute : Attribute
	{
		/// <summary>Marks it, with what the console shows it as.</summary>
		/// <param name="path">
		/// Group and label, as in <c>Hits/Draw Casts</c>. In an options object, the part after the class's group. Null to make it from the class's and
		/// the member's name.
		/// </param>
		public ConsoleOptionAttribute(string path = null) => Path = path;

		/// <summary>Group and label, or null for the names of the class and the member.</summary>
		public string Path { get; }

		/// <summary>One sentence on what it changes.</summary>
		public string Description { get; set; }

		/// <summary>A key that flips it, as in <c>Ctrl+Shift+K</c>. Only for a <c>bool</c> that can be set.</summary>
		public string Hotkey { get; set; }

		/// <summary>Whether it is also in release builds that have the console. Otherwise only in the Editor and development builds.</summary>
		public bool Release { get; set; }

		/// <summary>The id of the storage that keeps the value between sessions, or null to keep none.</summary>
		public string Storage { get; set; }

		/// <summary>Whether a stored value waits until the first scene has loaded, instead of being applied before it.</summary>
		public bool ApplyAfterSceneLoad { get; set; }
	}
}
