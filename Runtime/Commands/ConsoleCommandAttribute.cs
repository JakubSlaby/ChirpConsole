using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Makes a method a console command. A static method is always there; an instance method is there while an object of its
	/// <see cref="ConsoleOptionsAttribute"/> class is registered. The method must be <c>internal</c> or <c>public</c>.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method, Inherited = false)]
	public sealed class ConsoleCommandAttribute : Attribute
	{
		/// <summary>Marks it, with what the console shows it as.</summary>
		/// <param name="path">
		/// Group and label, as in <c>Hits/Draw Casts</c>. In an options object, the part after the class's group. Null to make it from the class's and
		/// the member's name.
		/// </param>
		public ConsoleCommandAttribute(string path = null) => Path = path;

		/// <summary>Group and label, or null for the names of the class and the member.</summary>
		public string Path { get; }

		/// <summary>One sentence on what it does.</summary>
		public string Description { get; set; }

		/// <summary>A key that runs it, as in <c>Ctrl+Shift+K</c>. Only for a command that needs no argument.</summary>
		public string Hotkey { get; set; }

		/// <summary>Whether it is also in release builds that have the console. Otherwise only in the Editor and development builds.</summary>
		public bool Release { get; set; }
	}
}
