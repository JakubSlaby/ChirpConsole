using System;
using System.Collections.Generic;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>A storage that lives in memory, counts what is asked of it and can be told to throw.</summary>
	internal sealed class MemoryOptionStorage : IConsoleOptionStorage
	{
		public Dictionary<string, ConsoleValue> Values { get; } = new Dictionary<string, ConsoleValue>();

		public int Writes { get; private set; }

		public int Flushes { get; private set; }

		public bool Throws { get; set; }

		public bool TryRead(string key, ConsoleValueKind kind, out ConsoleValue value)
		{
			Check();
			return Values.TryGetValue(key, out value);
		}

		public void Write(string key, in ConsoleValue value)
		{
			Check();
			Writes++;
			Values[key] = value;
		}

		public void Delete(string key)
		{
			Check();
			Values.Remove(key);
		}

		public void Flush()
		{
			Check();
			Flushes++;
		}

		private void Check()
		{
			if (Throws)
				throw new InvalidOperationException("thrown on purpose");
		}
	}
}
