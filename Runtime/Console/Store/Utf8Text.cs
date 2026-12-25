using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// UTF-16 to UTF-8 with a byte limit that never cuts a character in half. Written by hand so that nothing about it depends on which
	/// <c>Encoding</c> overloads allocate on Unity's runtime. A lone surrogate becomes U+FFFD, as <c>Encoding.UTF8</c> does it.
	/// </summary>
	internal static class Utf8Text
	{
		private const int c_Replacement = 0xFFFD;

		/// <summary>The number of bytes <see cref="Write"/> would write into a target of <paramref name="limit"/> bytes.</summary>
		public static int Measure(ReadOnlySpan<char> source, int limit, out bool cut)
		{
			int bytes = 0;
			int index = 0;
			while (index < source.Length)
			{
				int size = Size(Read(source, ref index));
				if (size > limit - bytes)
				{
					cut = true;
					return bytes;
				}

				bytes += size;
			}

			cut = false;
			return bytes;
		}

		/// <summary>
		/// Writes <paramref name="source"/> into <paramref name="target"/> and returns the bytes written. It stops before the first character that
		/// does not fit and sets <paramref name="cut"/>.
		/// </summary>
		public static int Write(ReadOnlySpan<char> source, Span<byte> target, out bool cut)
		{
			int written = 0;
			int index = 0;
			cut = false;
			while (index < source.Length)
			{
				char next = source[index];
				if (next < 0x80)
				{
					if (written >= target.Length)
					{
						cut = true;
						break;
					}

					target[written++] = (byte)next;
					index++;
					continue;
				}

				int codePoint = Read(source, ref index);
				int size = Size(codePoint);
				if (size > target.Length - written)
				{
					cut = true;
					break;
				}

				switch (size)
				{
					case 2:
						target[written++] = (byte)(0xC0 | (codePoint >> 6));
						break;
					case 3:
						target[written++] = (byte)(0xE0 | (codePoint >> 12));
						target[written++] = (byte)(0x80 | ((codePoint >> 6) & 0x3F));
						break;
					default:
						target[written++] = (byte)(0xF0 | (codePoint >> 18));
						target[written++] = (byte)(0x80 | ((codePoint >> 12) & 0x3F));
						target[written++] = (byte)(0x80 | ((codePoint >> 6) & 0x3F));
						break;
				}

				target[written++] = (byte)(0x80 | (codePoint & 0x3F));
			}

			return written;
		}

		private static int Read(ReadOnlySpan<char> source, ref int index)
		{
			char first = source[index++];
			if (!char.IsSurrogate(first))
				return first;

			if (char.IsHighSurrogate(first) && index < source.Length && char.IsLowSurrogate(source[index]))
				return char.ConvertToUtf32(first, source[index++]);

			return c_Replacement;
		}

		private static int Size(int codePoint) =>
			codePoint < 0x80 ? 1
			: codePoint < 0x800 ? 2
			: codePoint < 0x10000 ? 3
			: 4;
	}
}
