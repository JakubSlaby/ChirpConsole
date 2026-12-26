using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>An options object registered in the earliest startup method, which may run before or after this assembly's own table is added.</summary>
	[ConsoleOptions("Chirp Tests/Startup")]
	internal sealed partial class ConsoleStartupOptions
	{
		[ConsoleOption]
		public int Session { get; private set; }

		// Counts the sessions of a domain, so it is not reset between them.
		[ConsoleOption]
		[NoAutoStaticsCleanup]
		internal static int StartupCount { get; private set; }

		public const string c_Storage = "chirp-test-startup";

		/// <summary>What the two stored options held before the first scene's objects woke, and the one of this session.</summary>
		[NoAutoStaticsCleanup]
		internal static (int Early, int Late) BeforeTheScene { get; private set; }

		[NoAutoStaticsCleanup]
		private static ConsoleStartupOptions s_Registered;

		[ConsoleOption(Storage = c_Storage)]
		internal int Early = 1;

		[ConsoleOption(Storage = c_Storage, ApplyAfterSceneLoad = true)]
		internal int Late = 1;

		internal static ConsoleStartupOptions Registered => s_Registered;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void RegisterOne()
		{
			var storage = new MemoryOptionStorage();
			storage.Values["chirp.console/chirp-tests.startup.early"] = ConsoleValue.From(7);
			storage.Values["chirp.console/chirp-tests.startup.late"] = ConsoleValue.From(8);
			ConsoleStorage.Register(c_Storage, storage);
			s_Registered = new ConsoleStartupOptions { Session = ++StartupCount };
			ConsoleRegistry.Register(s_Registered);
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void ReadBeforeTheScene() => BeforeTheScene = (s_Registered.Early, s_Registered.Late);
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

		[Test]
		public void StoredValuesAreThereBeforeTheFirstSceneUnlessTheyWaitForIt()
		{
			Assert.AreEqual((7, 1), ConsoleStartupOptions.BeforeTheScene);
			Assert.AreEqual(7, ConsoleStartupOptions.Registered.Early);
			Assert.AreEqual(8, ConsoleStartupOptions.Registered.Late, "after the scene");
		}
	}
}
