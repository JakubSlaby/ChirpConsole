using System.Collections.Generic;

namespace WhiteSparrow.Shared.Logging.Console.Samples
{
	/// <summary>A storage of the game's own. This one only remembers while the game runs; a real one would send the values somewhere.</summary>
	internal sealed class CloudStorage : IConsoleOptionStorage
	{
		private readonly Dictionary<string, ConsoleValue> m_Values = new Dictionary<string, ConsoleValue>();

		public bool TryRead(string key, ConsoleValueKind kind, out ConsoleValue value) => m_Values.TryGetValue(key, out value);

		public void Write(string key, in ConsoleValue value) => m_Values[key] = value;

		public void Delete(string key) => m_Values.Remove(key);

		public void Flush() { }
	}
}
