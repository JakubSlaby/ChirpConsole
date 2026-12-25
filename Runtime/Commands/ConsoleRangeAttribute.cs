using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The limits of an <c>int</c> or <c>float</c> option or command parameter, both ends included.</summary>
	/// <remarks>Unity's own <c>[Range]</c> is allowed on fields only. The limits hold for what is entered in the console, not for the game's code.</remarks>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, Inherited = false)]
	public sealed class ConsoleRangeAttribute : Attribute
	{
		/// <summary>Limits the value to <paramref name="min"/> up to <paramref name="max"/>.</summary>
		public ConsoleRangeAttribute(double min, double max)
		{
			Min = min;
			Max = max;
		}

		/// <summary>The lowest value allowed.</summary>
		public double Min { get; }

		/// <summary>The highest value allowed.</summary>
		public double Max { get; }
	}
}
