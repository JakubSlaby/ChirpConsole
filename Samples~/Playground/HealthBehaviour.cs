using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console.Samples
{
	/// <summary>Something in the scene that a command can act on.</summary>
	public sealed class HealthBehaviour : MonoBehaviour
	{
		/// <summary>Whether <see cref="Kill"/> has been called.</summary>
		public bool IsDead { get; private set; }

		/// <summary>Kills it.</summary>
		public void Kill()
		{
			IsDead = true;
			Debug.Log(name + " was killed.", this);
		}
	}
}
