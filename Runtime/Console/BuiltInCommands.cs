using System.Collections.Generic;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The console's own commands, there in every build that has the console.</summary>
	internal static class BuiltInCommands
	{
		[ConsoleCommand("Help", Release = true, Description = "Lists the commands and options, or describes one.")]
		internal static void Help(string name = null)
		{
			if (name == null)
			{
				var entries = new List<ConsoleEntry>();
				ConsoleRegistry.GetEntries(entries);
				entries.Sort((left, right) => string.CompareOrdinal(left.TypedName, right.TypedName));
				// A line each, because a row of the log shows one.
				foreach (ConsoleEntry each in entries)
					Write(Summary(each));
				return;
			}

			name = CommandRunner.WithoutSlash(name);
			if (!ConsoleRegistry.TryGet(name, out ConsoleEntry entry))
			{
				ChirpConsole.Write(LogLevel.Error, "  " + CommandRunner.DescribeUnknown(name));
				return;
			}

			Write(Summary(entry));
			if (entry.IsOption)
			{
				if (entry.CanSet)
					Write("takes " + CommandParser.Takes(entry.Value));
				Write("is " + entry.Value.ToText(entry.Get()));
				return;
			}

			foreach (ConsoleParameter parameter in entry.Parameters)
				Write($"{parameter.Name}: {CommandParser.Takes(parameter)}{(parameter.IsOptional ? ", can be left out" : "")}");
		}

		[ConsoleCommand("Clear", Release = true, Description = "Forgets every line of the log.")]
		internal static void Clear() => ChirpConsole.Store?.Clear();

		[ConsoleCommand("Reset", Release = true, Description = "Sets a stored option to its default and forgets the stored value.")]
		internal static void Reset(string name)
		{
			name = CommandRunner.WithoutSlash(name);
			if (ConsoleRegistry.TryGet(name, out ConsoleEntry entry))
				ChirpConsole.Report(CommandRunner.Reset(entry));
			else
				ChirpConsole.Write(LogLevel.Error, "  " + CommandRunner.DescribeUnknown(name));
		}

		private static string Summary(ConsoleEntry entry)
		{
			string signature = CommandSuggestions.Signature(entry);
			string summary = CommandRunner.c_Slash + entry.TypedName + (signature.Length == 0 ? "" : " " + signature);
			return string.IsNullOrEmpty(entry.Description) ? summary : summary + "  " + entry.Description;
		}

		private static void Write(string text) => ChirpConsole.Write(LogLevel.Info, "  " + text);
	}
}
