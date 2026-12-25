using System;
using System.Collections.Generic;
using System.Globalization;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Turns typed arguments into the <see cref="ConsoleValue"/>s of an entry, or into an error that names the parameter and what it takes. Numbers use
	/// a point whatever the system's language, and <see cref="ConsoleRangeAttribute"/> limits are checked here: the registry does not.
	/// </summary>
	internal static class CommandParser
	{
		private const int c_MaxListedMatches = 5;

		/// <summary>One argument as a value of this parameter.</summary>
		public static bool TryParse(ConsoleParameter parameter, string text, out ConsoleValue value, out string error)
		{
			value = default;
			error = null;
			switch (parameter.Kind)
			{
				case ConsoleValueKind.Int:
					if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
						value = ConsoleValue.From(number);
					break;
				case ConsoleValueKind.Float:
					// NaN and Infinity parse, and so does a number too large for a float.
					if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float real) && !float.IsNaN(real) && !float.IsInfinity(real))
						value = ConsoleValue.From(real);
					break;
				case ConsoleValueKind.Bool:
					if (Is(text, "true") || Is(text, "on") || text == "1")
						value = ConsoleValue.From(true);
					else if (Is(text, "false") || Is(text, "off") || text == "0")
						value = ConsoleValue.From(false);
					break;
				case ConsoleValueKind.String:
					value = ConsoleValue.From(text);
					break;
				case ConsoleValueKind.Enum:
					int index = EnumIndex(parameter, text);
					if (index >= 0)
						value = ConsoleValue.FromEnum(parameter.EnumValues[index]);
					break;
				case ConsoleValueKind.Object:
					return TryFind(parameter, text, out value, out error);
			}

			if (value.Kind != ConsoleValueKind.None && parameter.IsInRange(value))
				return true;

			value = default;
			error = $"'{parameter.Name}' takes {Takes(parameter)}, not '{text}'.";
			return false;
		}

		/// <summary>
		/// The values for a line's arguments. Optional ones at the end are left for <see cref="ConsoleEntry.Invoke"/> to fill in. For an option: none reads
		/// it, one sets it.
		/// </summary>
		/// <param name="entry">The command or option.</param>
		/// <param name="arguments">The line's parts after the name.</param>
		/// <param name="target">A picked scene object, for the first object parameter the line has no argument for; or null.</param>
		/// <param name="values">The values, when this returns true.</param>
		/// <param name="needsTarget">
		/// The scene object parameter that is missing, when that is the first thing wrong. <paramref name="error"/> is null then.
		/// </param>
		/// <param name="error">What is wrong, or null.</param>
		public static bool TryParseArguments(ConsoleEntry entry, IReadOnlyList<string> arguments, Object target, out ConsoleValue[] values, out ConsoleParameter needsTarget, out string error)
		{
			values = Array.Empty<ConsoleValue>();
			needsTarget = null;
			error = null;

			int count = entry.IsOption ? 1 : entry.Parameters.Count;
			if (arguments.Count > count)
			{
				string takes =
					entry.IsOption ? "one value"
					: count == 0 ? "no arguments"
					: count == 1 ? "one argument"
					: $"{count} arguments";
				error = $"'{entry.TypedName}' takes {takes}; '{arguments[count]}' is too many.";
				return false;
			}

			if (entry.IsOption)
			{
				if (arguments.Count == 0)
					return true;
				if (!entry.CanSet)
				{
					error = $"'{entry.TypedName}' can only be read.";
					return false;
				}

				values = new ConsoleValue[1];
				return TryParse(entry.Value, arguments[0], out values[0], out error);
			}

			var parsed = new List<ConsoleValue>(count);
			for (int i = 0; i < count; i++)
			{
				ConsoleParameter parameter = entry.Parameters[i];
				ConsoleValue value;
				if (i < arguments.Count)
				{
					if (!TryParse(parameter, arguments[i], out value, out error))
						return false;
				}
				else if (target != null && parameter.Kind == ConsoleValueKind.Object && parameter.Type.IsInstanceOfType(target))
				{
					value = ConsoleValue.From(target);
					target = null;
				}
				else if (parameter.IsOptional)
				{
					break;
				}
				else
				{
					if (parameter.Kind == ConsoleValueKind.Object)
						needsTarget = parameter;
					else
						error = $"'{entry.TypedName}' needs a value for '{parameter.Name}': {Takes(parameter)}.";
					return false;
				}

				parsed.Add(value);
			}

			values = parsed.ToArray();
			return true;
		}

		/// <summary>What a parameter takes, in words: <c>a float from 0 to 10</c>.</summary>
		public static string Takes(ConsoleParameter parameter)
		{
			switch (parameter.Kind)
			{
				case ConsoleValueKind.Int:
					return "an int" + Range(parameter);
				case ConsoleValueKind.Float:
					return "a float" + Range(parameter);
				case ConsoleValueKind.Bool:
					return "true or false";
				case ConsoleValueKind.Enum:
					return "one of " + string.Join(", ", parameter.EnumNames);
				case ConsoleValueKind.Object:
					return $"a {parameter.TypeName} in the scene, by name or path";
				default:
					return "a text";
			}
		}

		private static string Range(ConsoleParameter parameter)
		{
			if (!parameter.HasRange)
				return "";

			string min = parameter.Min.ToString(CultureInfo.InvariantCulture);
			string max = parameter.Max.ToString(CultureInfo.InvariantCulture);
			if (double.IsInfinity(parameter.Min))
				return " of at most " + max;
			return double.IsInfinity(parameter.Max) ? " of at least " + min : $" from {min} to {max}";
		}

		private static bool Is(string text, string word) => string.Equals(text, word, StringComparison.OrdinalIgnoreCase);

		// The exact name first: an enum may have two that differ only in case.
		private static int EnumIndex(ConsoleParameter parameter, string text)
		{
			for (int i = 0; i < parameter.EnumNames.Count; i++)
			{
				if (parameter.EnumNames[i] == text)
					return i;
			}

			for (int i = 0; i < parameter.EnumNames.Count; i++)
			{
				if (Is(parameter.EnumNames[i], text))
					return i;
			}

			return -1;
		}

		private static bool TryFind(ConsoleParameter parameter, string text, out ConsoleValue value, out string error)
		{
			var matches = new List<SceneObject>();
			SceneObjects.Match(parameter.Type, text, matches);
			value = default;
			error = null;
			if (matches.Count == 1)
			{
				value = ConsoleValue.From(matches[0].Target);
				return true;
			}

			if (matches.Count == 0)
			{
				error = $"'{parameter.Name}' takes {Takes(parameter)}; nothing is called '{text}'.";
				return false;
			}

			var listed = new List<string>();
			for (int i = 0; i < matches.Count && i < c_MaxListedMatches; i++)
				listed.Add(matches[i].Path);
			string rest = matches.Count > c_MaxListedMatches ? $" and {matches.Count - c_MaxListedMatches} more" : "";
			error = $"'{parameter.Name}': {matches.Count} objects are called '{text}': {string.Join(", ", listed)}{rest}.";
			return false;
		}
	}
}
