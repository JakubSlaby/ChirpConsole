using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Marks a plain class whose instance members can be console entries. They exist while an object of the class is registered with
	/// <see cref="ConsoleRegistry.Register"/>.
	/// </summary>
	/// <remarks>Never a <c>MonoBehaviour</c>: a command reaches a scene object by taking it as a parameter.</remarks>
	[AttributeUsage(AttributeTargets.Class, Inherited = false)]
	public sealed class ConsoleOptionsAttribute : Attribute
	{
		/// <summary>Marks it, with what the console shows it as.</summary>
		/// <param name="group">The group its entries are in. Null for the class's name without a trailing <c>Options</c> or <c>Commands</c>.</param>
		public ConsoleOptionsAttribute(string group = null) => Group = group;

		/// <summary>The group its entries are in, or null for the class's name.</summary>
		public string Group { get; }
	}
}
