using System;
using System.Collections.Generic;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>What one parameter of a command, or the value of an option, can be.</summary>
	public sealed class ConsoleParameter
	{
		/// <summary>Called by generated code.</summary>
		public ConsoleParameter(
			string name,
			ConsoleValueKind kind,
			Type type = null,
			string[] enumNames = null,
			long[] enumValues = null,
			double min = double.NegativeInfinity,
			double max = double.PositiveInfinity,
			bool isOptional = false,
			ConsoleValue defaultValue = default
		)
		{
			Name = name;
			Kind = kind;
			Type = type;
			EnumNames = enumNames ?? Array.Empty<string>();
			EnumValues = enumValues ?? Array.Empty<long>();
			Min = min;
			Max = max;
			IsOptional = isOptional;
			Default = defaultValue;
		}

		/// <summary>The parameter's name in the code; for an option's value, the option's label.</summary>
		public string Name { get; }

		/// <summary>The kind of value it takes.</summary>
		public ConsoleValueKind Kind { get; }

		/// <summary>The enum's type, or the type a scene object must have. Null for the other kinds.</summary>
		public Type Type { get; }

		/// <summary>The type as shown to a person: <c>int</c>, <c>HealthBehaviour</c>.</summary>
		public string TypeName => Type != null ? Type.Name : Kind.ToString().ToLowerInvariant();

		/// <summary>An enum's names, in the order they are declared; empty for the other kinds.</summary>
		public IReadOnlyList<string> EnumNames { get; }

		/// <summary>The number of each of <see cref="EnumNames"/>.</summary>
		public IReadOnlyList<long> EnumValues { get; }

		/// <summary>Whether <see cref="Min"/> and <see cref="Max"/> are set.</summary>
		public bool HasRange => !double.IsInfinity(Min) || !double.IsInfinity(Max);

		/// <summary>The lowest number allowed; negative infinity without a range.</summary>
		public double Min { get; }

		/// <summary>The highest number allowed; positive infinity without a range.</summary>
		public double Max { get; }

		/// <summary>Whether a command can be run without it. Never for an option's value.</summary>
		public bool IsOptional { get; }

		/// <summary>What it is when left out, if <see cref="IsOptional"/>.</summary>
		public ConsoleValue Default { get; }

		/// <summary>Whether a number is within the limits. Always true without a range.</summary>
		public bool IsInRange(in ConsoleValue value)
		{
			if (!HasRange)
				return true;

			// A float is compared with the limits as floats: 0.1f is over 0.1.
			return Kind == ConsoleValueKind.Float ? value.AsFloat >= (float)Min && value.AsFloat <= (float)Max : value.AsInt >= Min && value.AsInt <= Max;
		}

		/// <summary>The value as text, an enum's by its name when it has one.</summary>
		public string ToText(in ConsoleValue value)
		{
			if (value.Kind == ConsoleValueKind.Enum)
			{
				for (int i = 0; i < EnumValues.Count; i++)
				{
					if (EnumValues[i] == value.AsEnum)
						return EnumNames[i];
				}
			}

			return value.ToString();
		}
	}
}
