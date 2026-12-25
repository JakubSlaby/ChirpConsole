// The generator compiles this file too, with nullable references on.
#nullable disable
using System;
using System.Text;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>How the names of classes and members become paths, and paths become the names that are typed.</summary>
	/// <remarks>Also compiled into the generator, which finds two entries with one name by the same rules. Only what netstandard2.0 has, and nothing of Unity's.</remarks>
	internal static class ConsoleNames
	{
		/// <summary>A member's name as words: <c>DrawCasts</c> to <c>Draw Casts</c>, <c>NPCSpawner</c> to <c>NPC Spawner</c>. A field's prefix is dropped.</summary>
		public static string ToWords(string name)
		{
			int start = 0;
			if (name.Length > 2 && name[1] == '_' && (name[0] == 'm' || name[0] == 's' || name[0] == 'c'))
				start = 2;

			var words = new StringBuilder(name.Length + 4);
			for (int i = start; i < name.Length; i++)
			{
				char c = name[i];
				if (c == '_')
				{
					if (words.Length > 0 && words[words.Length - 1] != ' ')
						words.Append(' ');
					continue;
				}

				if (words.Length == 0)
				{
					words.Append(char.ToUpperInvariant(c));
					continue;
				}

				if (words[words.Length - 1] != ' ' && StartsWord(name, i))
					words.Append(' ');
				words.Append(c);
			}

			return words.Length == 0 ? name : words.ToString().TrimEnd();
		}

		/// <summary>A class's name as a group: words, without a trailing <c>Options</c> or <c>Commands</c>.</summary>
		public static string ToGroup(string className) => ToWords(WithoutEnding(WithoutEnding(className, "Options"), "Commands"));

		/// <summary>The path with spaces around its parts and empty parts taken out; null when nothing in it can be typed.</summary>
		public static string NormalizePath(string path)
		{
			if (path == null || ToTypedName(path).Length == 0)
				return null;

			var normalized = new StringBuilder(path.Length);
			foreach (string part in path.Split('/'))
			{
				string trimmed = part.Trim();
				if (trimmed.Length == 0)
					continue;

				if (normalized.Length > 0)
					normalized.Append('/');
				normalized.Append(trimmed);
			}

			return normalized.ToString();
		}

		/// <summary>The name that is typed for a path: <c>Hits/Draw Casts</c> to <c>hits.draw-casts</c>.</summary>
		public static string ToTypedName(string path)
		{
			var typed = new StringBuilder(path.Length);
			char pending = '\0';
			foreach (char c in path)
			{
				if (char.IsLetterOrDigit(c))
				{
					if (pending != '\0' && typed.Length > 0)
						typed.Append(pending);
					pending = '\0';
					typed.Append(char.ToLowerInvariant(c));
				}
				else if (c == '/')
				{
					pending = '.';
				}
				else if (pending == '\0')
				{
					pending = '-';
				}
			}

			return typed.ToString();
		}

		/// <summary>The part of a path before its last slash, or an empty string.</summary>
		public static string GroupOf(string path)
		{
			int slash = path.LastIndexOf('/');
			return slash < 0 ? string.Empty : path.Substring(0, slash);
		}

		/// <summary>The part of a path after its last slash.</summary>
		public static string LabelOf(string path) => path.Substring(path.LastIndexOf('/') + 1);

		private static bool StartsWord(string name, int i)
		{
			if (!char.IsUpper(name[i]))
				return false;

			char before = name[i - 1];
			if (char.IsLower(before))
				return true;

			// The last capital of a run belongs to the word after it: NPCSpawner, 2DMode, Grunt3Kill.
			return i + 1 < name.Length && char.IsLower(name[i + 1]);
		}

		private static string WithoutEnding(string name, string ending) =>
			name.Length > ending.Length && name.EndsWith(ending, StringComparison.Ordinal) ? name.Substring(0, name.Length - ending.Length) : name;
	}
}
