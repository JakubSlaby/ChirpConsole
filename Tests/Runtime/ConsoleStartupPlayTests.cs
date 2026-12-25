using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>An options object registered in the earliest startup method, which may run before or after this assembly's own table is added.</summary>
	[ConsoleOptions("Chirp Tests/Startup")]
	internal sealed class ConsoleStartupOptions
	{
		[ConsoleOption]
		public int Session { get; private set; }

		[ConsoleOption]
		internal static int StartupCount { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void RegisterOne() => ConsoleRegistry.Register(new ConsoleStartupOptions { Session = ++StartupCount });
	}

	/// <summary>What Unity itself calls at startup: the generated tables are there with no help from the test.</summary>
	public class ConsoleStartupPlayTests
	{
		[Test]
		public void TheEntriesAreThereOnceInThisSession()
		{
			var entries = new List<ConsoleEntry>();
			ConsoleRegistry.GetEntries(entries);
			CollectionAssert.AllItemsAreUnique(entries.Select(e => e.TypedName));

			Assert.IsTrue(ConsoleRegistry.TryGet("chirp-tests.startup.startup-count", out ConsoleEntry count), "a static member");
			Assert.IsTrue(ConsoleRegistry.TryGet("chirp-tests.startup.session", out ConsoleEntry session), "an object's member");
			Assert.AreEqual(count.Get().AsInt, session.Get().AsInt, "the object of this session, not of an earlier one");
		}
	}
}
