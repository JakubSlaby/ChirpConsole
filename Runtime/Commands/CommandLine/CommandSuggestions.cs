using System;
using System.Collections.Generic;
using System.Text;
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
	/// What could come next in a line: names while the name is typed, and then the command's signature with the values of the argument at the end.
	/// </summary>
	internal sealed class CommandSuggestions
	{
		/// <summary>The most suggestions at a time.</summary>
		public const int c_Max = 8;

		private const int c_Ranks = 3;

		private readonly List<CommandSuggestion> m_Items = new List<CommandSuggestion>();
		private readonly List<CommandToken> m_Tokens = new List<CommandToken>();
		private readonly List<ConsoleEntry> m_Entries = new List<ConsoleEntry>();
		private readonly List<SceneObject> m_Objects = new List<SceneObject>();

		/// <summary>At most <see cref="c_Max"/>, the best first.</summary>
		public IReadOnlyList<CommandSuggestion> Items => m_Items;

		/// <summary>The command whose arguments are typed, with its parameters; null while the name is.</summary>
		public string Header { get; private set; }

		/// <summary>Whether the items are scene objects for a parameter that cannot be left out.</summary>
		public bool AsksForTarget { get; private set; }

		/// <summary>Whether what is typed of that parameter names an object as it is.</summary>
		public bool NamesTarget { get; private set; }

		/// <summary>Whether a picked object leaves nothing that still has to be typed, apart from other objects.</summary>
		public bool PickRuns { get; private set; }

		/// <summary>The scene object parameter at the end of the line, or null.</summary>
		public ConsoleParameter ObjectParameter { get; private set; }

		/// <summary>The line up to what is typed of <see cref="ObjectParameter"/>.</summary>
		public string Before { get; private set; }

		public void Clear()
		{
			m_Items.Clear();
			ObjectParameter = null;
			Before = null;
			Header = null;
			AsksForTarget = false;
			NamesTarget = false;
			PickRuns = false;
		}

		/// <summary>Finds the suggestions for a line, with the caret at its end.</summary>
		public void Update(string line)
		{
			Clear();
			CommandTokenizer.Split(line, m_Tokens);
			if (m_Tokens.Count == 0)
				return;

			// A space at the end that no quote holds starts the next argument.
			bool starts = char.IsWhiteSpace(line[line.Length - 1]) && !m_Tokens[m_Tokens.Count - 1].IsUnclosed;
			if (m_Tokens.Count == 1 && !starts)
			{
				AddNames(m_Tokens[0].Text);
				return;
			}

			if (!ConsoleRegistry.TryGet(m_Tokens[0].Text, out ConsoleEntry entry))
				return;

			Header = entry.TypedName + " " + Signature(entry);
			int argument = starts ? m_Tokens.Count - 1 : m_Tokens.Count - 2;
			ConsoleParameter parameter = entry.IsOption
				? argument == 0 && entry.CanSet
					? entry.Value
					: null
				: argument < entry.Parameters.Count
					? entry.Parameters[argument]
					: null;
			if (parameter == null)
				return;

			string typed = starts ? "" : m_Tokens[m_Tokens.Count - 1].Text;
			string before = starts ? line : line.Substring(0, m_Tokens[m_Tokens.Count - 1].Start);
			AddValues(parameter, typed, before);

			if (parameter.Kind != ConsoleValueKind.Object)
				return;

			ObjectParameter = parameter;
			Before = before;
			PickRuns = true;
			for (int i = argument + 1; i < entry.Parameters.Count; i++)
				PickRuns &= entry.Parameters[i].IsOptional || entry.Parameters[i].Kind == ConsoleValueKind.Object;
			AsksForTarget = !parameter.IsOptional && m_Items.Count > 0;
		}

		/// <summary>An entry's parameters as shown: <c>&lt;target: Grunt&gt; &lt;amount: float = 10&gt;</c>.</summary>
		public static string Signature(ConsoleEntry entry)
		{
			if (entry.IsOption)
				return entry.CanSet ? $"<value: {entry.Value.TypeName}>" : "(read only)";

			var text = new StringBuilder();
			foreach (ConsoleParameter parameter in entry.Parameters)
			{
				if (text.Length > 0)
					text.Append(' ');
				text.Append('<').Append(parameter.Name).Append(": ").Append(parameter.TypeName);
				if (parameter.IsOptional)
					text.Append(" = ").Append(DefaultText(parameter));
				text.Append('>');
			}

			return text.ToString();
		}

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
					if (m_Items.Count == c_Max)
						return;
					if (Rank(entry.TypedName, typed) == rank)
						m_Items.Add(new CommandSuggestion(entry.TypedName, Signature(entry), entry.Description, entry.TypedName + " "));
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

		private void AddValues(ConsoleParameter parameter, string typed, string before)
		{
			if (parameter.Kind == ConsoleValueKind.Object)
			{
				SceneObjects.Match(parameter.Type, typed, m_Objects);
				NamesTarget = typed.Length > 0 && m_Objects.Count > 0;
				SceneObjects.Find(parameter.Type, m_Objects);
			}

			for (int rank = 0; rank < c_Ranks; rank++)
			{
				switch (parameter.Kind)
				{
					case ConsoleValueKind.Enum:
						foreach (string name in parameter.EnumNames)
							Add(rank, Rank(name, typed), name, before);
						break;
					case ConsoleValueKind.Bool:
						Add(rank, Rank("true", typed), "true", before);
						Add(rank, Rank("false", typed), "false", before);
						break;
					case ConsoleValueKind.Object:
						foreach (SceneObject found in m_Objects)
						{
							// By the start of the name as well as of the path.
							int name = Rank(found.Name, typed);
							int path = Rank(found.Path, typed);
							int best =
								name < 0 ? path
								: path < 0 ? name
								: Math.Min(name, path);
							Add(rank, best, found.Path, before, found.Target);
						}

						break;
				}
			}
		}

		private void Add(int wanted, int rank, string text, string before, Object target = null)
		{
			if (rank == wanted && m_Items.Count < c_Max)
				m_Items.Add(new CommandSuggestion(text, "", null, before + CommandTokenizer.Quote(text) + " ", target));
		}
	}
}
