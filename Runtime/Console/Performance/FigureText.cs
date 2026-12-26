using System;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>Writes figures into one buffer, for <c>TextElement.SetText</c>. Allocates nothing. What does not fit is left out.</summary>
	internal sealed class FigureText
	{
		/// <summary>The most characters one text can have.</summary>
		public const int c_Capacity = 96;

		private readonly char[] m_Characters = new char[c_Capacity];
		private int m_Length;

		public ReadOnlySpan<char> Text => m_Characters.AsSpan(0, m_Length);

		/// <summary>Empties it.</summary>
		public FigureText Clear()
		{
			m_Length = 0;
			return this;
		}

		public FigureText Add(string text)
		{
			for (int i = 0; i < text.Length; i++)
				Add(text[i]);
			return this;
		}

		/// <summary>A whole number with commas between the thousands, or <c>n/a</c> under 0.</summary>
		public FigureText Whole(long value)
		{
			if (value < 0)
				return Add("n/a");

			int digits = 1;
			for (long rest = value; rest >= 10; rest /= 10)
				digits++;

			long unit = 1;
			for (int i = 1; i < digits; i++)
				unit *= 10;

			for (int left = digits; left > 0; left--, unit /= 10)
			{
				Add((char)('0' + value / unit % 10));
				if (left > 1 && left % 3 == 1)
					Add(',');
			}

			return this;
		}

		/// <summary>A number with one place after the point and then <paramref name="unit"/>, or <c>n/a</c> alone under 0.</summary>
		public FigureText Tenths(double value, string unit = "")
		{
			if (!(value >= 0))
				return Add("n/a");

			long tenths = (long)Math.Round(value * 10);
			Whole(tenths / 10);
			Add('.');
			Add((char)('0' + tenths % 10));
			return Add(unit);
		}

		/// <summary>A number rounded to a whole one, or <c>n/a</c> under 0.</summary>
		public FigureText Rounded(double value) => value >= 0 ? Whole((long)Math.Round(value)) : Add("n/a");

		/// <summary>Bytes as whole megabytes, or <c>n/a</c> under 0.</summary>
		public FigureText Megabytes(long bytes) => bytes < 0 ? Add("n/a") : Whole((bytes + (1 << 19)) >> 20).Add(" MB");

		/// <summary>Bytes as <c>B</c>, or as <c>KB</c> from 1,024 on, or <c>n/a</c> under 0.</summary>
		public FigureText Bytes(long bytes)
		{
			if (bytes < 0)
				return Add("n/a");

			return bytes < 1024 ? Whole(bytes).Add(" B") : Tenths(bytes / 1024.0, " KB");
		}

		private void Add(char character)
		{
			if (m_Length < m_Characters.Length)
				m_Characters[m_Length++] = character;
		}
	}
}
