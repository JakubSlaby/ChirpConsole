using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Keeps the values of the options that name a storage: applies what is stored, writes what is changed in the console, and resets. Main thread only.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Each Play session applies the stored values once all assemblies are loaded, which is before the first scene and after every
	/// <c>SubsystemRegistration</c> method, where a game commonly sets its statics back. From then on an entry is given its value as soon as it is
	/// added. Entries with <see cref="ConsoleEntry.ApplyAfterSceneLoad"/> wait for the first scene.
	/// </para>
	/// <para>
	/// The default of an option is its value before a stored one was first applied. For a static member it is remembered for the whole domain: with
	/// domain reload off, one that nothing sets back still holds the stored value of the last session when the next one starts.
	/// </para>
	/// </remarks>
	internal static partial class OptionPersistence
	{
		private const string c_KeyPrefix = "chirp.console/";

		private enum Stage
		{
			NotStarted,
			BeforeScene,
			AfterScene,
		}

		// All of it is set back by EndSession or Forget, which tests call too.
		[NoAutoStaticsCleanup]
		private static Stage s_Stage;

		[NoAutoStaticsCleanup]
		private static readonly HashSet<ConsoleEntry> s_Applied = new HashSet<ConsoleEntry>();

		[NoAutoStaticsCleanup]
		private static readonly Dictionary<ConsoleEntry, ConsoleValue> s_StaticDefaults = new Dictionary<ConsoleEntry, ConsoleValue>();

		// By options object, then by the entry of its class, so that a second registration of an object finds the first default.
		[NoAutoStaticsCleanup]
		private static readonly ConditionalWeakTable<object, Dictionary<ConsoleEntry, ConsoleValue>> s_ObjectDefaults =
			new ConditionalWeakTable<object, Dictionary<ConsoleEntry, ConsoleValue>>();

		[NoAutoStaticsCleanup]
		private static readonly HashSet<IConsoleOptionStorage> s_Unflushed = new HashSet<IConsoleOptionStorage>();

		[NoAutoStaticsCleanup]
		private static readonly HashSet<IConsoleOptionStorage> s_Failed = new HashSet<IConsoleOptionStorage>();

		[NoAutoStaticsCleanup]
		private static readonly HashSet<string> s_Warned = new HashSet<string>();

		/// <summary>Whether an entry's value is kept: an option that can be set and names a storage.</summary>
		public static bool IsStored(ConsoleEntry entry) => entry.IsOption && entry.CanSet && !string.IsNullOrEmpty(entry.Storage);

		public static string Key(ConsoleEntry entry) => c_KeyPrefix + entry.TypedName;

		/// <summary>Applies the stored values that are due; from here on those of entries added later too.</summary>
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
		internal static void StartSession()
		{
			// Unity's events stay subscribed from one session to the next.
			Application.focusChanged -= OnFocusChanged;
			Application.focusChanged += OnFocusChanged;
			Application.quitting -= Flush;
			Application.quitting += Flush;

			if (s_Stage == Stage.NotStarted)
				s_Stage = Stage.BeforeScene;
			Apply();
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		internal static void OnSceneLoaded()
		{
			s_Stage = Stage.AfterScene;
			Apply();
		}

		/// <summary>Writes what is left, and waits for the next session to start before applying again.</summary>
		internal static void EndSession()
		{
			Flush();
			s_Stage = Stage.NotStarted;
			s_Applied.Clear();
			s_Failed.Clear();
			s_Warned.Clear();
		}

		/// <summary><see cref="EndSession"/>, and forgets the defaults. For tests.</summary>
		internal static void Forget()
		{
			EndSession();
			s_StaticDefaults.Clear();
			s_ObjectDefaults.Clear();
		}

		/// <summary>Gives every entry that has not had it in this session, and whose time has come, its stored value.</summary>
		internal static void Apply()
		{
			if (s_Stage == Stage.NotStarted)
				return;

			// A copy: a setter may register or unregister options.
			var entries = new List<ConsoleEntry>();
			ConsoleRegistry.GetEntries(entries);
			foreach (ConsoleEntry entry in entries)
			{
				if (entry.Storage == null || !entry.IsOption || !entry.CanSet)
					continue;
				if (entry.ApplyAfterSceneLoad && s_Stage != Stage.AfterScene)
					continue;
				if (s_Applied.Add(entry))
					ApplyTo(entry);
			}
		}

		/// <summary>Applies again to the entries of a storage, one that was just registered.</summary>
		internal static void ApplyAgain(string id)
		{
			s_Applied.RemoveWhere(entry => entry.Storage == id);
			Apply();
		}

		/// <summary>Called for an entry that was taken out of the registry.</summary>
		internal static void OnRemoved(ConsoleEntry entry) => s_Applied.Remove(entry);

		/// <summary>Remembers an option's present value as its default, unless there is one already. False when it cannot be read.</summary>
		internal static bool Remember(ConsoleEntry entry)
		{
			Dictionary<ConsoleEntry, ConsoleValue> defaults = DefaultsOf(entry);
			ConsoleEntry source = entry.Source;
			if (defaults.ContainsKey(source))
				return true;

			try
			{
				defaults.Add(source, entry.Get());
				return true;
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				return false;
			}
		}

		internal static bool TryGetDefault(ConsoleEntry entry, out ConsoleValue value) => DefaultsOf(entry).TryGetValue(entry.Source, out value);

		/// <summary>Writes an option's present value to its storage. Does nothing for one that is not stored.</summary>
		internal static bool Write(ConsoleEntry entry)
		{
			if (!IsStored(entry) || !TryGetStorage(entry, out IConsoleOptionStorage storage))
				return false;

			ConsoleValue value;
			try
			{
				value = entry.Get();
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				return false;
			}

			if (value.Kind == ConsoleValueKind.Object)
				return false;
			if (value.Kind == ConsoleValueKind.Enum)
				value = ConsoleValue.From(entry.Value.ToText(value));

			try
			{
				storage.Write(Key(entry), value);
				s_Unflushed.Add(storage);
				return true;
			}
			catch (Exception exception)
			{
				LogOnce(storage, exception);
				return false;
			}
		}

		/// <summary>Deletes what is stored for an option.</summary>
		internal static void Delete(ConsoleEntry entry)
		{
			if (!IsStored(entry) || !TryGetStorage(entry, out IConsoleOptionStorage storage))
				return;

			try
			{
				storage.Delete(Key(entry));
				s_Unflushed.Add(storage);
			}
			catch (Exception exception)
			{
				LogOnce(storage, exception);
			}
		}

		/// <summary>Flushes the storages that were written to since the last time.</summary>
		internal static void Flush()
		{
			if (s_Unflushed.Count == 0)
				return;

			foreach (IConsoleOptionStorage storage in s_Unflushed)
			{
				try
				{
					storage.Flush();
				}
				catch (Exception exception)
				{
					LogOnce(storage, exception);
				}
			}

			s_Unflushed.Clear();
		}

		// A phone says this when the application goes to the background.
		private static void OnFocusChanged(bool focused)
		{
			if (!focused)
				Flush();
		}

		private static void ApplyTo(ConsoleEntry entry)
		{
			// Before anything is read, so that the default is there also when the storage is not yet.
			if (!Remember(entry) || !ConsoleStorage.TryGet(entry.Storage, out IConsoleOptionStorage storage))
				return;

			ConsoleParameter parameter = entry.Value;
			if (parameter.Kind == ConsoleValueKind.Object)
			{
				Warn(Key(entry), $"The option '{entry.TypedName}' takes a scene object, which cannot be stored.");
				return;
			}

			ConsoleValueKind stored = parameter.Kind == ConsoleValueKind.Enum ? ConsoleValueKind.String : parameter.Kind;
			ConsoleValue value;
			try
			{
				if (!storage.TryRead(Key(entry), stored, out value))
					return;
			}
			catch (Exception exception)
			{
				LogOnce(storage, exception);
				return;
			}

			if (value.Kind != stored || !TryFit(parameter, ref value))
			{
				Warn(Key(entry), $"The stored value of '{entry.TypedName}' is not one it takes, so it is ignored.");
				return;
			}

			try
			{
				entry.Set(value);
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}

		// Whether a stored value, of the right kind, is one the option takes; an enum's name becomes its value.
		private static bool TryFit(ConsoleParameter parameter, ref ConsoleValue value)
		{
			if (parameter.Kind != ConsoleValueKind.Enum)
				return parameter.IsInRange(value);

			for (int i = 0; i < parameter.EnumNames.Count; i++)
			{
				if (parameter.EnumNames[i] != value.AsString)
					continue;

				value = ConsoleValue.FromEnum(parameter.EnumValues[i]);
				return true;
			}

			return false;
		}

		private static Dictionary<ConsoleEntry, ConsoleValue> DefaultsOf(ConsoleEntry entry) =>
			entry.Target == null ? s_StaticDefaults : s_ObjectDefaults.GetValue(entry.Target, _ => new Dictionary<ConsoleEntry, ConsoleValue>());

		private static bool TryGetStorage(ConsoleEntry entry, out IConsoleOptionStorage storage)
		{
			if (ConsoleStorage.TryGet(entry.Storage, out storage))
				return true;

			Warn(entry.Storage, $"No storage '{entry.Storage}' is registered, so the value of '{entry.TypedName}' is not kept.");
			return false;
		}

		private static void Warn(string about, string message)
		{
			if (s_Warned.Add(about))
				Debug.LogWarning(message);
		}

		private static void LogOnce(IConsoleOptionStorage storage, Exception exception)
		{
			if (s_Failed.Add(storage))
				Debug.LogException(exception);
		}

#if UNITY_EDITOR
		[OnExitingPlayMode]
		private static void OnExitingPlayMode()
		{
			EndSession();
			// Its objects may be gone with the session.
			ConsoleStorage.Reset();
		}
#endif
	}
}
