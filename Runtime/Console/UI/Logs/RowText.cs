using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Turns a stored message into plain UTF-8: without rich-text tags and, for a markdown line, without the marks Chirp's markdown would act on.
	/// Allocates nothing.
	/// </summary>
	internal static class RowText
	{
		private const int c_MaxTagBytes = 128;
		private const int c_MaxOpenMarks = 8;

		private static readonly string[] s_Tags =
		{
			"a",
			"align",
			"allcaps",
			"alpha",
			"b",
			"br",
			"color",
			"cspace",
			"font",
			"font-weight",
			"gradient",
			"i",
			"indent",
			"line-height",
			"line-indent",
			"link",
			"lowercase",
			"margin",
			"mark",
			"material",
			"mspace",
			"nobr",
			"noparse",
			"pos",
			"quad",
			"rotate",
			"s",
			"size",
			"smallcaps",
			"space",
			"sprite",
			"strikethrough",
			"style",
			"sub",
			"sup",
			"u",
			"uppercase",
			"voffset",
			"width",
		};

		/// <summary>Writes the first line that has anything to show, and returns the bytes written. A character that does not fit whole is left out.</summary>
		public static int WriteFirstLine(ReadOnlySpan<byte> message, bool markdown, Span<byte> target)
		{
			bool code = false;
			while (NextLine(ref message, out ReadOnlySpan<byte> line))
			{
				int written = WriteLine(line, markdown, ref code, target);
				if (HasInk(target.Slice(0, written)))
					return written;
			}

			return 0;
		}

		/// <summary>Writes every line, and returns the bytes written. Plain text is never longer than the message.</summary>
		public static int WriteAll(ReadOnlySpan<byte> message, bool markdown, Span<byte> target)
		{
			bool code = false;
			bool first = true;
			int written = 0;
			while (NextLine(ref message, out ReadOnlySpan<byte> line))
			{
				if (!first && written < target.Length)
					target[written++] = (byte)'\n';
				first = false;
				written += WriteLine(line, markdown, ref code, target.Slice(written));
			}

			return written;
		}

		private static bool NextLine(ref ReadOnlySpan<byte> rest, out ReadOnlySpan<byte> line)
		{
			if (rest.IsEmpty)
			{
				line = default;
				return false;
			}

			int end = rest.IndexOf((byte)'\n');
			line = end < 0 ? rest : rest.Slice(0, end);
			rest = end < 0 ? default : rest.Slice(end + 1);
			return true;
		}

		private static int WriteLine(ReadOnlySpan<byte> line, bool markdown, ref bool code, Span<byte> target)
		{
			int i = 0;
			if (markdown)
			{
				if (RunLength(line, 0, (byte)'`') == 3)
				{
					// A fence. What follows the opening one is the block's title.
					code = !code;
					i = 3;
				}
				else if (!code)
				{
					i = RunLength(line, 0, (byte)'#');
					while (i > 0 && i < line.Length && line[i] == ' ')
						i++;
				}
			}

			bool marks = markdown && !code;
			Span<int> closing = stackalloc int[c_MaxOpenMarks];
			Span<int> closingLength = stackalloc int[c_MaxOpenMarks];
			int open = 0;
			int written = 0;

			while (i < line.Length)
			{
				byte value = line[i];

				if (value == '<')
				{
					int tag = TagLength(line.Slice(i));
					if (tag > 0)
					{
						i += tag;
						continue;
					}
				}

				if (marks)
				{
					if (open > 0 && i == closing[open - 1])
					{
						i += closingLength[--open];
						continue;
					}

					if (value == '[')
					{
						int mark = BracketMarkLength(line.Slice(i));
						if (mark > 0)
						{
							i += mark;
							continue;
						}
					}

					if (value == '*' || value == '_' || value == '`')
					{
						int run = RunLength(line, i, value);
						int limit = open > 0 ? closing[open - 1] : line.Length;
						int close = run <= (value == '`' ? 1 : 3) ? FindClosing(line, i + run, limit, value, run) : -1;
						if (close > 0 && value == '`')
						{
							// Marks inside inline code are text.
							if (!Copy(line.Slice(i + 1, close - i - 1), target, ref written))
								break;
							i = close + 1;
							continue;
						}

						if (close > 0 && open < c_MaxOpenMarks)
						{
							closing[open] = close;
							closingLength[open] = run;
							open++;
							i += run;
							continue;
						}

						if (!Copy(line.Slice(i, run), target, ref written))
							break;
						i += run;
						continue;
					}
				}

				i++;
				if (value == '\t')
					value = (byte)' ';
				else if (value < 0x20)
					continue;

				if (written == target.Length)
					break;
				target[written++] = value;
			}

			return WholeCharacters(target.Slice(0, written));
		}

		private static bool Copy(ReadOnlySpan<byte> source, Span<byte> target, ref int written)
		{
			int count = Math.Min(source.Length, target.Length - written);
			source.Slice(0, count).CopyTo(target.Slice(written));
			written += count;
			return count == source.Length;
		}

		private static int RunLength(ReadOnlySpan<byte> line, int start, byte value)
		{
			int end = start;
			while (end < line.Length && line[end] == value)
				end++;
			return end - start;
		}

		/// <summary>The start of the next run of exactly <paramref name="length"/> marks with something before it, or -1.</summary>
		private static int FindClosing(ReadOnlySpan<byte> line, int start, int limit, byte mark, int length)
		{
			for (int i = start; i < limit; )
			{
				if (line[i] != mark)
				{
					i++;
					continue;
				}

				int run = RunLength(line, i, mark);
				if (run == length && i > start && i + run <= limit)
					return i;
				i += run;
			}

			return -1;
		}

		/// <summary>The length of Chirp's <c>[c:red]</c>, <c>[/c]</c>, <c>[s:12]</c> or <c>[/s]</c> at the start of the text, or 0.</summary>
		private static int BracketMarkLength(ReadOnlySpan<byte> text)
		{
			if (text.Length >= 4 && text[1] == '/' && (text[2] == 'c' || text[2] == 's') && text[3] == ']')
				return 4;
			if (text.Length < 5 || (text[1] != 'c' && text[1] != 's') || text[2] != ':')
				return 0;

			for (int i = 3; i < text.Length; i++)
			{
				if (text[i] == ']')
					return i > 3 ? i + 1 : 0;
				if (!IsLetterOrDigit(text[i]) && text[i] != '#')
					return 0;
			}

			return 0;
		}

		/// <summary>The length of the rich-text tag at the start of the text, or 0 when this <c>&lt;</c> does not start one.</summary>
		private static int TagLength(ReadOnlySpan<byte> text)
		{
			int end = text.Slice(0, Math.Min(text.Length, c_MaxTagBytes)).IndexOf((byte)'>');
			if (end < 2)
				return 0;

			ReadOnlySpan<byte> body = text.Slice(1, end - 1);
			if (body[0] == '#')
				return IsHexColor(body.Slice(1)) ? end + 1 : 0;
			if (body[0] == '/' || body[body.Length - 1] == '/')
				body = body[0] == '/' ? body.Slice(1) : body.Slice(0, body.Length - 1);

			int name = 0;
			while (name < body.Length && (IsLetterOrDigit(body[name]) || body[name] == '-'))
				name++;

			// "<b>" and "<color=red>" are tags, and so is "<a href=x>". "<b and c>" is somebody's comparison.
			bool ends = name == body.Length || body[name] == '=' || (body[name] == ' ' && body.IndexOf((byte)'=') > 0);
			return ends && IsTagName(body.Slice(0, name)) ? end + 1 : 0;
		}

		private static bool IsTagName(ReadOnlySpan<byte> name)
		{
			foreach (string tag in s_Tags)
			{
				if (tag.Length != name.Length)
					continue;

				int i = 0;
				while (i < tag.Length && (name[i] == tag[i] || (name[i] | 0x20) == tag[i]))
					i++;
				if (i == tag.Length)
					return true;
			}

			return false;
		}

		private static bool IsHexColor(ReadOnlySpan<byte> digits)
		{
			if (digits.Length != 3 && digits.Length != 4 && digits.Length != 6 && digits.Length != 8)
				return false;

			foreach (byte digit in digits)
			{
				if (!(digit >= '0' && digit <= '9') && !((digit | 0x20) >= 'a' && (digit | 0x20) <= 'f'))
					return false;
			}

			return true;
		}

		private static bool IsLetterOrDigit(byte value) => (value >= '0' && value <= '9') || ((value | 0x20) >= 'a' && (value | 0x20) <= 'z');

		private static bool HasInk(ReadOnlySpan<byte> text)
		{
			foreach (byte value in text)
			{
				if (value != ' ')
					return true;
			}

			return false;
		}

		/// <summary>The length without a last character that is cut short, whether by the target or already in the source.</summary>
		private static int WholeCharacters(ReadOnlySpan<byte> text)
		{
			int start = text.Length - 1;
			while (start >= 0 && text.Length - start < 4 && (text[start] & 0xC0) == 0x80)
				start--;
			if (start < 0)
				return text.Length;

			byte lead = text[start];
			int length =
				lead >= 0xF0 ? 4
				: lead >= 0xE0 ? 3
				: lead >= 0xC0 ? 2
				: 1;
			return text.Length - start < length ? start : text.Length;
		}
	}
}
