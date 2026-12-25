using System.Collections.Generic;
using System.Text;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>One part of a command line: the name, or an argument.</summary>
	internal readonly struct CommandToken
	{
		public CommandToken(string text, int start, bool isUnclosed)
		{
			Text = text;
			Start = start;
			IsUnclosed = isUnclosed;
		}

		/// <summary>The part without its quotes.</summary>
		public string Text { get; }

		/// <summary>Where it starts in the line, at its opening quote when it has one.</summary>
		public int Start { get; }

		/// <summary>Whether a quote in it was never closed.</summary>
		public bool IsUnclosed { get; }
	}

	/// <summary>
	/// Splits a line at its spaces. Quotes hold a part with spaces and are not part of it; <c>\"</c> is a quote as text. Any other backslash is
	/// text too.
	/// </summary>
	internal struct CommandTokenizer
	{
		private readonly string m_Line;
		private int m_At;

		public CommandTokenizer(string line)
		{
			m_Line = line ?? "";
			m_At = 0;
		}

		/// <summary>The next part; false when there is none. <c>""</c> is a part with no text.</summary>
		public bool Next(out CommandToken token)
		{
			while (m_At < m_Line.Length && char.IsWhiteSpace(m_Line[m_At]))
				m_At++;

			if (m_At == m_Line.Length)
			{
				token = default;
				return false;
			}

			int start = m_At;
			var text = new StringBuilder();
			bool quoted = false;
			for (; m_At < m_Line.Length; m_At++)
			{
				char c = m_Line[m_At];
				if (c == '\\' && m_At + 1 < m_Line.Length && m_Line[m_At + 1] == '"')
					text.Append(m_Line[++m_At]);
				else if (c == '"')
					quoted = !quoted;
				else if (!quoted && char.IsWhiteSpace(c))
					break;
				else
					text.Append(c);
			}

			token = new CommandToken(text.ToString(), start, quoted);
			return true;
		}

		/// <summary>Clears <paramref name="target"/> and fills it with the parts of the line. False when a quote is not closed.</summary>
		public static bool Split(string line, List<CommandToken> target)
		{
			target.Clear();
			var tokenizer = new CommandTokenizer(line);
			bool closed = true;
			while (tokenizer.Next(out CommandToken token))
			{
				target.Add(token);
				closed &= !token.IsUnclosed;
			}

			return closed;
		}

		/// <summary>The text as it is typed to be one part: quoted when it is empty or has a space or a quote.</summary>
		public static string Quote(string text)
		{
			bool quotes = string.IsNullOrEmpty(text);
			bool spaces = quotes;
			foreach (char c in text ?? "")
				spaces |= char.IsWhiteSpace(c);

			string escaped = (text ?? "").Replace("\"", "\\\"");
			return spaces ? "\"" + escaped + "\"" : escaped;
		}
	}
}
