using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Finds text in UTF-8 bytes without making strings. Case is ignored for the ASCII letters only; every other character matches only as it is
	/// written. A match of one whole UTF-8 text in another always starts on a character, so nothing needs decoding.
	/// </summary>
	internal static class Utf8Search
	{
		/// <summary>Where <paramref name="needle"/> first starts in <paramref name="text"/>, or -1. An empty needle is found at 0.</summary>
		public static int IndexOf(ReadOnlySpan<byte> text, ReadOnlySpan<byte> needle)
		{
			if (needle.IsEmpty)
				return 0;

			byte lower = Lower(needle[0]);
			byte upper = IsLowerLetter(lower) ? (byte)(lower - 32) : lower;
			int last = text.Length - needle.Length;
			for (int start = 0; start <= last; start++)
			{
				ReadOnlySpan<byte> rest = text.Slice(start, last - start + 1);
				int found = lower == upper ? rest.IndexOf(lower) : rest.IndexOfAny(lower, upper);
				if (found < 0)
					break;

				start += found;
				int i = 1;
				while (i < needle.Length && Lower(text[start + i]) == Lower(needle[i]))
					i++;
				if (i == needle.Length)
					return start;
			}

			return -1;
		}

		private static byte Lower(byte value) => value >= 'A' && value <= 'Z' ? (byte)(value + 32) : value;

		private static bool IsLowerLetter(byte value) => value >= 'a' && value <= 'z';
	}
}
