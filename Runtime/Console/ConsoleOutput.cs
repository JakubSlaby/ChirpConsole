using System;
using System.Threading;
using UnityEngine;
using WhiteSparrow.Shared.Logging.Outputs;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The Chirp output that copies every submitted line into a <see cref="LogStore"/>. It runs on whichever thread logged, keeps no
	/// <see cref="ChirpLog"/>, and writes nothing to Unity's log.
	/// </summary>
	/// <remarks>
	/// It never throws and never logs: Chirp calls its outputs in a plain loop, so an exception here would take the line from every output after
	/// this one. Set up happens in the constructor, because Chirp never calls <see cref="OnInitialize"/>.
	/// </remarks>
	internal sealed class ConsoleOutput : AbstractChirpOutput
	{
		private readonly LogStore m_Store;
		private volatile bool m_Recording = true;
		private int m_FailureCount;

		public ConsoleOutput(LogStore store)
		{
			m_Store = store ?? throw new ArgumentNullException(nameof(store));
		}

		/// <summary>Whether lines are stored. Turning it off leaves the output registered, which is safe while other threads log.</summary>
		public bool Recording
		{
			get => m_Recording;
			set => m_Recording = value;
		}

		/// <summary>Lines that could not be stored because storing them threw.</summary>
		public int FailureCount => Volatile.Read(ref m_FailureCount);

		protected override void OnInitialize() { }

		[HideInCallstack]
		protected override bool Filter(ChirpLog logEvent) => m_Recording;

		[HideInCallstack]
		protected override void Process(ChirpLog logEvent)
		{
			try
			{
				m_Store.Append(
					logEvent.Level,
					m_Store.Channels.GetOrAdd(logEvent.Source),
					logEvent.TimeStamp.Ticks,
					logEvent.Message.AsSpan(),
					logEvent.StackTrace.AsSpan(),
					logEvent.Options.HasMarkdown ? LogFlags.Markdown : LogFlags.None
				);
			}
			catch
			{
				Interlocked.Increment(ref m_FailureCount);
			}
		}
	}
}
