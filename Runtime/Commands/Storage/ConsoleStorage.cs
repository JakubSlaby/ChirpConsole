using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The storages options can name, by id. Main thread only.</summary>
	/// <remarks>
	/// What was registered is forgotten when Play mode ends, so register from a startup method. The stored values of the options that name an id are
	/// applied when its storage is registered, or with those of every option if that is earlier in the start of the game.
	/// </remarks>
	public static partial class ConsoleStorage
	{
		/// <summary>The id of the built-in storage, which is <see cref="UnityEngine.PlayerPrefs"/>.</summary>
		public const string PlayerPrefs = "playerprefs";

		[NoAutoStaticsCleanup]
		private static readonly Dictionary<string, IConsoleOptionStorage> s_Storages = new Dictionary<string, IConsoleOptionStorage>
		{
			{ PlayerPrefs, new PlayerPrefsOptionStorage() },
		};

		/// <summary>Adds a storage, or puts it in the place of the one with this id, the built-in one included.</summary>
		public static void Register(string id, IConsoleOptionStorage storage)
		{
			if (string.IsNullOrEmpty(id))
				throw new ArgumentException("A storage needs an id.", nameof(id));
			if (storage == null)
				throw new ArgumentNullException(nameof(storage));
			if (s_Storages.TryGetValue(id, out IConsoleOptionStorage present) && ReferenceEquals(present, storage))
				return;

			OptionPersistence.Flush();
			s_Storages[id] = storage;
			OptionPersistence.ApplyAgain(id);
		}

		/// <summary>Takes a storage away; for <see cref="PlayerPrefs"/> the built-in one comes back. Does nothing when there is none with this id.</summary>
		public static void Unregister(string id)
		{
			if (id == null || !s_Storages.ContainsKey(id))
				return;

			OptionPersistence.Flush();
			if (id == PlayerPrefs)
				s_Storages[id] = new PlayerPrefsOptionStorage();
			else
				s_Storages.Remove(id);
		}

		internal static bool TryGet(string id, out IConsoleOptionStorage storage) => s_Storages.TryGetValue(id, out storage);

		/// <summary>Back to the built-in one alone, as when Play mode ends.</summary>
		internal static void Reset()
		{
			s_Storages.Clear();
			s_Storages.Add(PlayerPrefs, new PlayerPrefsOptionStorage());
		}
	}
}
