using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>How a run ended.</summary>
	internal enum CommandStatus
	{
		/// <summary>It ran. The text is its result, and null when there is none.</summary>
		Done,

		/// <summary>It did not run. The text says why.</summary>
		Failed,

		/// <summary>It did not run for want of a scene object, which the caller can ask for. The text says so.</summary>
		NeedsTarget,

		/// <summary>The member threw. The exception is logged already, and the text only names it.</summary>
		Threw,
	}

	/// <summary>What a run gave.</summary>
	internal readonly struct CommandResult
	{
		public CommandResult(CommandStatus status, string text, ConsoleParameter parameter = null, Exception exception = null)
		{
			Status = status;
			Text = text;
			Parameter = parameter;
			Exception = exception;
		}

		/// <summary>What the member threw, for <see cref="CommandStatus.Threw"/>.</summary>
		public Exception Exception { get; }

		public CommandStatus Status { get; }

		/// <summary>The result, or what is wrong.</summary>
		public string Text { get; }

		/// <summary>The missing parameter, for <see cref="CommandStatus.NeedsTarget"/>.</summary>
		public ConsoleParameter Parameter { get; }
	}

	/// <summary>Runs commands and reads and sets options, from a typed line or from values. Writes nothing itself. Main thread only.</summary>
	internal static class CommandRunner
	{
		/// <summary>What a typed command starts with.</summary>
		public const string c_Slash = "/";

		/// <summary>Whether the first part of a line starts with the slash.</summary>
		public static bool HasSlash(string name) => name.StartsWith(c_Slash, StringComparison.Ordinal);

		/// <summary>The first part of a line, or a name given to a command, without the slash it may start with.</summary>
		public static string WithoutSlash(string name) => HasSlash(name) ? name.Substring(c_Slash.Length) : name;

		/// <summary>Runs a line: <c>/name argument argument</c>.</summary>
		/// <param name="line">The line. Case is ignored in the name, and the slash can be left out.</param>
		/// <param name="target">A picked scene object, for the first object parameter the line has no argument for; or null.</param>
		public static CommandResult Run(string line, Object target = null)
		{
			var tokens = new List<CommandToken>();
			if (!CommandTokenizer.Split(line, tokens))
				return Failed("A quote is not closed.");
			string name = tokens.Count == 0 ? "" : WithoutSlash(tokens[0].Text);
			if (name.Length == 0)
				return Failed("There is nothing to run.");
			if (!ConsoleRegistry.TryGet(name, out ConsoleEntry entry))
				return Failed(DescribeUnknown(name));

			var arguments = new string[tokens.Count - 1];
			for (int i = 0; i < arguments.Length; i++)
				arguments[i] = tokens[i + 1].Text;

			if (CommandParser.TryParseArguments(entry, arguments, target, out ConsoleValue[] values, out ConsoleParameter needsTarget, out string error))
				return Run(entry, values);
			if (needsTarget == null)
				return Failed(error);

			var fitting = new List<SceneObject>();
			SceneObjects.Find(needsTarget.Type, fitting);
			return fitting.Count == 0
				? Failed($"'{entry.TypedName}' needs a {needsTarget.TypeName}, and there is none in the loaded scenes.")
				: new CommandResult(CommandStatus.NeedsTarget, $"'{entry.TypedName}' needs a target: {needsTarget.Name} ({needsTarget.TypeName}).", needsTarget);
		}

		/// <summary>
		/// Runs an entry with values. For an option, no value reads it and one sets it, and the result is <c>Label = value</c> either way. What the member
		/// throws is passed to <see cref="Debug.LogException(Exception)"/>.
		/// </summary>
		public static CommandResult Run(ConsoleEntry entry, params ConsoleValue[] arguments) => Run(entry, arguments, true);

		/// <summary>Sets an option without writing it to its storage: for the steps of a drag, which ends with <see cref="Run(ConsoleEntry, ConsoleValue[])"/>.</summary>
		public static CommandResult Preview(ConsoleEntry entry, ConsoleValue value) => Run(entry, new[] { value }, false);

		/// <summary>Sets a stored option to its default and deletes what is stored for it.</summary>
		public static CommandResult Reset(ConsoleEntry entry)
		{
			if (!OptionPersistence.IsStored(entry))
				return Failed($"'{entry.TypedName}' is not stored, so there is nothing to reset.");
			if (!OptionPersistence.Remember(entry) || !OptionPersistence.TryGetDefault(entry, out ConsoleValue value))
				return Failed($"'{entry.TypedName}' has no default to go back to.");

			try
			{
				entry.Set(value);
				OptionPersistence.Delete(entry);
				return new CommandResult(CommandStatus.Done, $"{entry.Label} = {entry.Value.ToText(entry.Get())}");
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				return new CommandResult(CommandStatus.Threw, $"'{entry.TypedName}' threw {exception.GetType().Name}.", exception: exception);
			}
		}

		private static CommandResult Run(ConsoleEntry entry, ConsoleValue[] arguments, bool store)
		{
			string problem = Check(entry, arguments);
			if (problem != null)
				return Failed(problem);

			try
			{
				if (!entry.IsOption)
					return new CommandResult(CommandStatus.Done, entry.Invoke(arguments));

				if (arguments.Length == 1)
				{
					// Before the first change, or the changed value would pass for the default.
					if (OptionPersistence.IsStored(entry))
						OptionPersistence.Remember(entry);
					entry.Set(arguments[0]);
					if (store)
						OptionPersistence.Write(entry);
				}

				return new CommandResult(CommandStatus.Done, $"{entry.Label} = {entry.Value.ToText(entry.Get())}");
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				return new CommandResult(CommandStatus.Threw, $"'{entry.TypedName}' threw {exception.GetType().Name}.", exception: exception);
			}
		}

		/// <summary>The line that would run an entry with these values. Trailing values that are the default are left out.</summary>
		public static string Describe(ConsoleEntry entry, params ConsoleValue[] arguments)
		{
			int count = arguments.Length;
			while (!entry.IsOption && count > 0 && count <= entry.Parameters.Count && entry.Parameters[count - 1].IsOptional && arguments[count - 1].Equals(entry.Parameters[count - 1].Default))
				count--;

			var line = new StringBuilder(c_Slash + entry.TypedName);
			for (int i = 0; i < count; i++)
			{
				ConsoleParameter parameter = entry.IsOption ? entry.Value : entry.Parameters[i];
				line.Append(' ').Append(CommandTokenizer.Quote(TextOf(parameter, arguments[i])));
			}

			return line.ToString();
		}

		private static string TextOf(ConsoleParameter parameter, in ConsoleValue value)
		{
			if (value.Kind != ConsoleValueKind.Object)
				return parameter.ToText(value);

			Object target = value.AsObject;
			if (target == null)
				return "null";
			Transform transform = target is Component component ? component.transform : ((GameObject)target).transform;
			return SceneObjects.PathOf(transform);
		}

		// Before the member is called, so that an exception out of the call is always the member's own.
		private static string Check(ConsoleEntry entry, ConsoleValue[] arguments)
		{
			if (entry.IsOption && arguments.Length == 1 && !entry.CanSet)
				return $"'{entry.TypedName}' can only be read.";

			int most = entry.IsOption ? 1 : entry.Parameters.Count;
			if (arguments.Length > most)
				return $"'{entry.TypedName}' takes at most {most} arguments, not {arguments.Length}.";

			for (int i = 0; i < most; i++)
			{
				ConsoleParameter parameter = entry.IsOption ? entry.Value : entry.Parameters[i];
				if (i >= arguments.Length)
				{
					if (!entry.IsOption && !parameter.IsOptional)
						return $"'{entry.TypedName}' needs a value for '{parameter.Name}': {CommandParser.Takes(parameter)}.";
				}
				else if (arguments[i].Kind != parameter.Kind || !parameter.IsInRange(arguments[i]))
				{
					return $"'{parameter.Name}' takes {CommandParser.Takes(parameter)}, not '{parameter.ToText(arguments[i])}'.";
				}
			}

			return null;
		}

		private static CommandResult Failed(string text) => new CommandResult(CommandStatus.Failed, text);

		/// <summary>What to say about a name that is not there, with the nearest one when one is near.</summary>
		public static string DescribeUnknown(string name)
		{
			var entries = new List<ConsoleEntry>();
			ConsoleRegistry.GetEntries(entries);
			string typed = name.ToLowerInvariant();
			string nearest = null;
			// A third of the name may be wrong, and two characters of a short one.
			int best = Math.Max(2, typed.Length / 3) + 1;
			foreach (ConsoleEntry entry in entries)
			{
				int distance = Distance(typed, entry.TypedName);
				if (distance < best || (distance == best && nearest != null && string.CompareOrdinal(entry.TypedName, nearest) < 0))
				{
					best = distance;
					nearest = entry.TypedName;
				}
			}

			return nearest == null ? $"There is no command '{name}'." : $"There is no command '{name}'. Did you mean '{nearest}'?";
		}

		// How many characters must be added, removed or changed to make one text the other.
		private static int Distance(string from, string to)
		{
			var row = new int[to.Length + 1];
			for (int j = 0; j <= to.Length; j++)
				row[j] = j;

			for (int i = 1; i <= from.Length; i++)
			{
				int diagonal = row[0];
				row[0] = i;
				for (int j = 1; j <= to.Length; j++)
				{
					int above = row[j];
					row[j] = Math.Min(Math.Min(above, row[j - 1]) + 1, diagonal + (from[i - 1] == to[j - 1] ? 0 : 1));
					diagonal = above;
				}
			}

			return row[to.Length];
		}
	}
}
