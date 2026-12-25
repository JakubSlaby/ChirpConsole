using UnityEngine;
using WhiteSparrow.Shared.Logging.Core;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Gives each <see cref="ChirpLogger"/> it meets a small number, and keeps the name, colour and logger behind it. Loggers with the same name
	/// share a number, because each assembly of a game may make its own. Safe from any thread; a logger it already knows costs no allocation.
	/// </summary>
	internal sealed class ChannelTable
	{
		/// <summary>The default channel: a null source or <see cref="Chirp.Logger"/>. It has no name to show.</summary>
		public const ushort Default = 0;

		/// <summary>The most channels with a number of their own, the default one included.</summary>
		public const int MaxChannels = 1024;

		/// <summary>The channel that everything past <see cref="MaxChannels"/> shares.</summary>
		public const ushort Other = MaxChannels;

		private const string c_OtherName = "Other";

		private readonly object m_Lock = new object();
		private readonly string[] m_Names = new string[MaxChannels + 1];
		private readonly Color[] m_Colors = new Color[MaxChannels + 1];
		private readonly ChirpLogger[] m_Loggers = new ChirpLogger[MaxChannels + 1];

		// Loggers seen, several of which may name one channel. Once full, a new logger is still found by its name, only more slowly.
		private readonly ChirpLogger[] m_Known = new ChirpLogger[MaxChannels];
		private readonly ushort[] m_KnownNumbers = new ushort[MaxChannels];
		private int m_KnownCount;
		private int m_Count = 1;
		private bool m_HasOther;

		/// <summary>One more than the highest number given out, not counting <see cref="Other"/>.</summary>
		public int Count
		{
			get
			{
				lock (m_Lock)
					return m_Count;
			}
		}

		/// <summary>Whether any line has gone to <see cref="Other"/>.</summary>
		public bool HasOther
		{
			get
			{
				lock (m_Lock)
					return m_HasOther;
			}
		}

		/// <summary>The number of the channel <paramref name="logger"/> writes to, given out on first sight.</summary>
		public ushort GetOrAdd(ChirpLogger logger)
		{
			if (logger == null || ReferenceEquals(logger, Chirp.Logger))
				return Default;

			lock (m_Lock)
			{
				for (int i = 0; i < m_KnownCount; i++)
				{
					if (ReferenceEquals(m_Known[i], logger))
						return m_KnownNumbers[i];
				}

				ushort number = FindOrAddName(logger);
				if (m_KnownCount < m_Known.Length)
				{
					m_Known[m_KnownCount] = logger;
					m_KnownNumbers[m_KnownCount] = number;
					m_KnownCount++;
				}

				return number;
			}
		}

		/// <summary>The channel's name; null for the default channel and for a number never given out.</summary>
		public string GetName(ushort number)
		{
			lock (m_Lock)
				return number < m_Names.Length ? m_Names[number] : null;
		}

		/// <summary>The channel's Chirp colour. Meaningless for the default channel and <see cref="Other"/>.</summary>
		public Color GetColor(ushort number)
		{
			lock (m_Lock)
				return number < m_Colors.Length ? m_Colors[number] : default;
		}

		/// <summary>The first logger met under this number, for its style; null for the default channel and <see cref="Other"/>.</summary>
		public ChirpLogger GetLogger(ushort number)
		{
			lock (m_Lock)
				return number < m_Loggers.Length ? m_Loggers[number] : null;
		}

		private ushort FindOrAddName(ChirpLogger logger)
		{
			for (int i = 1; i < m_Count; i++)
			{
				if (string.Equals(m_Names[i], logger.Name))
					return (ushort)i;
			}

			if (m_Count >= MaxChannels)
			{
				m_Names[Other] = c_OtherName;
				m_HasOther = true;
				return Other;
			}

			ushort number = (ushort)m_Count++;
			m_Names[number] = logger.Name;
			m_Colors[number] = logger.ChannelColor;
			m_Loggers[number] = logger;
			return number;
		}
	}
}
