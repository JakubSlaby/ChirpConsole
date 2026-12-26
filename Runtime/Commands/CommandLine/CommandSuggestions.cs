using System;
using System.Collections.Generic;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>One thing that can be taken into the line.</summary>
	internal readonly struct CommandSuggestion
	{
		public CommandSuggestion(string text, string signature, string description, string line, Object target = null)
		{
			Text = text;
			Signature = signature;
			Description = description;
			Line = line;
			Target = target;
		}

		/// <summary>The name, the value or the object's path.</summary>
		public string Text { get; }

		/// <summary>A name's parameters; empty for a value.</summary>
		public string Signature { get; }

		/// <summary>A name's description, or null.</summary>
		public string Description { get; }

		/// <summary>The line once it is taken.</summary>
		public string Line { get; }

		/// <summary>The scene object, or null.</summary>
		public Object Target { get; }
	}

	/// <summary>
	/// What could come next in a line that starts with a slash: names while the name is typed, and then the command's signature with the values of the
	/// argument at the end. The scene is looked through only when <see cref="Search"/> asks for it.
	/// </summary>
	internal sealed class CommandSuggestions
	{
		private const int c_Ranks = 3;

		private readonly List<CommandSuggestion> m_Items = new List<CommandSuggestion>();
		private readonly List<CommandToken> m_Tokens = new List<CommandToken>();
		private readonly List<ConsoleEntry> m_Entries = new List<ConsoleEntry>();

		// What the search found, for as long as the same argument is typed.
		private readonly List<SceneObject> m_Objects = new List<SceneObject>();

		/// <summary>Everything that fits, the best first.</summary>
		public IReadOnlyList<CommandSuggestion> Items => m_Items;

		/// <summary>The command whose arguments are typed, with its parameters; null while the name is.</summary>
		public string Header => HeaderStart == null ? null : Join(Join(HeaderStart, HeaderCurrent), HeaderEnd);

		/// <summary>The part of <see cref="Header"/> before the parameter that is typed: all of it when there is none.</summary>
		public string HeaderStart { get; private set; }

		/// <summary>The parameter that is typed, as in <see cref="Header"/>; empty when there is none.</summary>
		public string HeaderCurrent { get; private set; } = "";

		/// <summary>The part of <see cref="Header"/> after the parameter that is typed.</summary>
		public string HeaderEnd { get; private set; } = "";

		/// <summary>Whether the items are the scene objects that <see cref="Search"/> found, narrowed by what is typed.</summary>
		public bool IsSearching { get; private set; }

		/// <summary>Whether the items are scene objects for a parameter that cannot be left out.</summary>
		public bool AsksForTarget => IsSearching && !ObjectParameter.IsOptional && m_Items.Count > 0;

		/// <summary>Whether what is typed of that parameter names a found object as it is.</summary>
		public bool NamesTarget { get; private set; }

		/// <summary>Whether a picked object leaves nothing that still has to be typed, apart from other objects.</summary>
		public bool PickRuns { get; private set; }

		/// <summary>The scene object parameter at the end of the line, or null.</summary>
		public ConsoleParameter ObjectParameter { get; private set; }

		/// <summary>The line up to what is typed of the argument at its end.</summary>
		public string Before { get; private set; }

		/// <summary>What is typed of the argument at the end of the line, without its quotes.</summary>
		public string Typed { get; private set; } = "";

		/// <summary>Forgets the line, and with it the objects of the scene.</summary>
		public void Clear()
		{
			ClearLine();
			IsSearching = false;
			m_Objects.Clear();
		}

		private void ClearLine()
		{
			m_Items.Clear();
			ObjectParameter = null;
			Before = null;
			Typed = "";
			HeaderStart = null;
			HeaderCurrent = "";
			HeaderEnd = "";
			NamesTarget = false;
			PickRuns = false;
		}

		/// <summary>
		/// Finds the suggestions for a line, with the caret at its end. A search goes on, over the objects it found, while its argument is typed.
		/// </summary>
		public void Update(string line)
		{
			ConsoleParameter searched = IsSearching ? ObjectParameter : null;
			string searchedBefore = Before;
			ClearLine();
			Read(line);

			IsSearching = searched != null && searched == ObjectParameter && searchedBefore == Before;
			if (IsSearching)
				AddObjects();
			else
				m_Objects.Clear();
		}

		/// <summary>Looks through the loaded scenes for objects that fit <see cref="ObjectParameter"/> and what is typed of it. False when there is none.</summary>
		public bool Search()
		{
			if (ObjectParameter == null)
				return false;

			SceneObjects.Find(ObjectParameter.Type, m_Objects);
			IsSearching = true;
			AddObjects();
			return true;
		}

		private void Read(string line)
		{
			CommandTokenizer.Split(line, m_Tokens);
			if (m_Tokens.Count == 0 || !CommandRunner.HasSlash(m_Tokens[0].Text))
				return;

			string name = CommandRunner.WithoutSlash(m_Tokens[0].Text);
			// A space at the end that no quote holds starts the next argument.
			bool starts = char.IsWhiteSpace(line[line.Length - 1]) && !m_Tokens[m_Tokens.Count - 1].IsUnclosed;
			if (m_Tokens.Count == 1 && !starts)
			{
				AddNames(name);
				return;
			}

			if (!ConsoleRegistry.TryGet(name, out ConsoleEntry entry))
				return;

			int argument = starts ? m_Tokens.Count - 1 : m_Tokens.Count - 2;
			ConsoleParameter parameter = entry.IsOption
				? argument == 0 && entry.CanSet
					? entry.Value
					: null
				: argument < entry.Parameters.Count
					? entry.Parameters[argument]
					: null;
			SetHeader(entry, parameter == null ? -1 : argument);
			if (parameter == null)
				return;

			Typed = starts ? "" : m_Tokens[m_Tokens.Count - 1].Text;
			Before = starts ? line : line.Substring(0, m_Tokens[m_Tokens.Count - 1].Start);
			if (parameter.Kind != ConsoleValueKind.Object)
			{
				AddValues(parameter);
				return;
			}

			ObjectParameter = parameter;
			PickRuns = true;
			for (int i = argument + 1; i < entry.Parameters.Count; i++)
				PickRuns &= entry.Parameters[i].IsOptional || entry.Parameters[i].Kind == ConsoleValueKind.Object;
		}

		private void SetHeader(ConsoleEntry entry, int current)
		{
			HeaderStart = CommandRunner.c_Slash + entry.TypedName;
			if (entry.IsOption)
			{
				if (current < 0)
					HeaderStart = Join(HeaderStart, Signature(entry));
				else
					HeaderCurrent = Signature(entry);
				return;
			}

			for (int i = 0; i < entry.Parameters.Count; i++)
			{
				string text = Signature(entry.Parameters[i]);
				if (i == current)
					HeaderCurrent = text;
				else if (current < 0 || i < current)
					HeaderStart = Join(HeaderStart, text);
				else
					HeaderEnd = Join(HeaderEnd, text);
			}
		}

		private static string Join(string left, string right) =>
			left.Length == 0 ? right
			: right.Length == 0 ? left
			: left + " " + right;

		/// <summary>An entry's parameters as shown: <c>&lt;target: Grunt&gt; &lt;amount: float = 10&gt;</c>.</summary>
		public static string Signature(ConsoleEntry entry)
		{
			if (entry.IsOption)
				return entry.CanSet ? $"<value: {entry.Value.TypeName}>" : "(read only)";

			string text = "";
			foreach (ConsoleParameter parameter in entry.Parameters)
				text = Join(text, Signature(parameter));
			return text;
		}

		private static string Signature(ConsoleParameter parameter) =>
			parameter.IsOptional ? $"<{parameter.Name}: {parameter.TypeName} = {DefaultText(parameter)}>" : $"<{parameter.Name}: {parameter.TypeName}>";

		private static string DefaultText(ConsoleParameter parameter)
		{
			if (parameter.Kind == ConsoleValueKind.String)
				return parameter.Default.AsString == null ? "null" : "\"" + parameter.Default.AsString + "\"";
			return parameter.ToText(parameter.Default);
		}

		// Names that start with the text, then names with a part that does, then names that only contain it. By name within each.
		private void AddNames(string typed)
		{
			ConsoleRegistry.GetEntries(m_Entries);
			m_Entries.Sort((left, right) => string.CompareOrdinal(left.TypedName, right.TypedName));
			for (int rank = 0; rank < c_Ranks; rank++)
			{
				foreach (ConsoleEntry entry in m_Entries)
				{
					if (Rank(entry.TypedName, typed) != rank)
						continue;

					string name = CommandRunner.c_Slash + entry.TypedName;
					m_Items.Add(new CommandSuggestion(name, Signature(entry), entry.Description, name + " "));
				}
			}
		}

		// 0 for the start of the text, 1 for the start of a part, 2 anywhere, and -1 for not at all.
		private static int Rank(string text, string typed)
		{
			int at = text.IndexOf(typed, StringComparison.OrdinalIgnoreCase);
			if (at <= 0)
				return at;

			for (; at >= 0; at = text.IndexOf(typed, at + 1, StringComparison.OrdinalIgnoreCase))
			{
				if (text[at - 1] == '.' || text[at - 1] == '-')
					return 1;
			}

			return 2;
		}

		private void AddValues(ConsoleParameter parameter)
		{
			for (int rank = 0; rank < c_Ranks; rank++)
			{
				switch (parameter.Kind)
				{
					case ConsoleValueKind.Enum:
						foreach (string name in parameter.EnumNames)
							Add(rank, Rank(name, Typed), name);
						break;
					case ConsoleValueKind.Bool:
						Add(rank, Rank("true", Typed), "true");
						Add(rank, Rank("false", Typed), "false");
						break;
				}
			}
		}

		private void AddObjects()
		{
			m_Items.Clear();
			NamesTarget = false;
			// Destroyed since the search.
			m_Objects.RemoveAll(found => found.Target == null);
			for (int rank = 0; rank < c_Ranks; rank++)
			{
				foreach (SceneObject found in m_Objects)
				{
					// By the start of the name as well as of the path.
					int name = Rank(found.Name, Typed);
					int path = Rank(found.Path, Typed);
					int best =
						name < 0 ? path
						: path < 0 ? name
						: Math.Min(name, path);
					Add(rank, best, found.Path, found.Target);
					NamesTarget |= IsTyped(found.Name) || IsTyped(found.Path);
				}
			}
		}

		private bool IsTyped(string text) => string.Equals(text, Typed, StringComparison.OrdinalIgnoreCase);

		private void Add(int wanted, int rank, string text, Object target = null)
		{
			if (rank == wanted)
				m_Items.Add(new CommandSuggestion(text, "", null, Before + CommandTokenizer.Quote(text) + " ", target));
		}
	}
}
