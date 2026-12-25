using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console.Samples
{
	/// <summary>What the console asks of the game while it is open.</summary>
	internal sealed class PlaygroundHost : IConsoleHost
	{
		private float m_TimeScale = 1;

		/// <summary>The game reads no input while this is true.</summary>
		public bool InputBlocked { get; private set; }

		public void SetInputBlocked(bool blocked) => InputBlocked = blocked;

		public void SetPaused(bool paused)
		{
			if (paused)
			{
				m_TimeScale = Time.timeScale;
				Time.timeScale = 0;
			}
			else
			{
				Time.timeScale = m_TimeScale;
			}
		}
	}
}
