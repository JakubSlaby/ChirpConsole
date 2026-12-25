using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Every command and option there is right now: those of static members, added by generated code at startup, and those of the options objects that are
	/// registered. Main thread only.
	/// </summary>
	/// <remarks>
	/// Static entries stay for the whole domain. Options objects, and the listeners of <see cref="Changed"/>, are forgotten when Play mode ends. In a release
	/// build without the <c>CHIRP_CONSOLE</c> define the registry stays empty and <see cref="Register"/> does nothing.
	/// </remarks>
	public static partial class ConsoleRegistry
	{
		/// <summary>The entries of one <c>[ConsoleOptions]</c> class, their paths without the group.</summary>
		private sealed class OptionsClass
		{
			public string Group;
			public readonly List<ConsoleEntry> Entries = new List<ConsoleEntry>();
		}

		/// <summary>A registered options object. Its entries are null while the table of its class is still to come.</summary>
		private sealed class Registration
		{
			public object Options;
			public string Group;
			public List<ConsoleEntry> Entries;
		}

		[NoAutoStaticsCleanup]
		private static readonly HashSet<string> s_Tables = new HashSet<string>();

		[NoAutoStaticsCleanup]
		private static readonly Dictionary<Type, OptionsClass> s_Classes = new Dictionary<Type, OptionsClass>();

		[NoAutoStaticsCleanup]
		private static readonly List<ConsoleEntry> s_StaticEntries = new List<ConsoleEntry>();

		[NoAutoStaticsCleanup]
		private static readonly Dictionary<string, ConsoleEntry> s_StaticByName = new Dictionary<string, ConsoleEntry>(StringComparer.OrdinalIgnoreCase);

		[NoAutoStaticsCleanup]
		private static string s_Table;

		// Startup methods run in no set order, so until this is true a class that is not known may only be late.
		[NoAutoStaticsCleanup]
		private static bool s_TablesComplete;

		[AutoStaticsCleanup]
		private static List<Registration> s_Registrations = new List<Registration>();

		[AutoStaticsCleanup]
		private static Dictionary<string, ConsoleEntry> s_ObjectsByName = new Dictionary<string, ConsoleEntry>(StringComparer.OrdinalIgnoreCase);

		/// <summary>Raised after entries were added or removed. Forgets its listeners when Play mode ends.</summary>
		[AutoStaticsCleanup]
		public static event Action Changed;

		/// <summary>Goes up whenever <see cref="Changed"/> is raised, for what looks each frame instead of listening.</summary>
		[NoAutoStaticsCleanup]
		internal static int Version { get; private set; }

		/// <summary>How many entries there are.</summary>
		public static int Count => s_StaticEntries.Count + s_ObjectsByName.Count;

		/// <summary>Clears <paramref name="target"/> and fills it with every entry, in no particular order.</summary>
		public static void GetEntries(List<ConsoleEntry> target)
		{
			target.Clear();
			target.AddRange(s_StaticEntries);
			foreach (Registration registration in s_Registrations)
			{
				if (registration.Entries != null)
					target.AddRange(registration.Entries);
			}
		}

		/// <summary>Finds an entry by the name that is typed, as in <c>hits.draw-casts</c>. Case is ignored.</summary>
		public static bool TryGet(string typedName, out ConsoleEntry entry) => s_StaticByName.TryGetValue(typedName, out entry) || s_ObjectsByName.TryGetValue(typedName, out entry);

		/// <summary>Adds the entries of an object whose class has <c>[ConsoleOptions]</c>. They act on this object until <see cref="Unregister"/>.</summary>
		/// <remarks>
		/// From a startup method that runs before the generated code of the object's assembly, the entries appear once that has run, and what would throw
		/// is logged instead.
		/// </remarks>
		/// <param name="options">The object.</param>
		/// <param name="group">The group to put them in, for a second object of one class; null for the one of the class.</param>
		/// <exception cref="InvalidOperationException">
		/// The object is registered already, its class is not marked, or a name is taken. Nothing is added then.
		/// </exception>
		public static void Register(object options, string group = null)
		{
			if (options == null)
				throw new ArgumentNullException(nameof(options));

			// The same symbols as in the generated tables. UAC0009: DEVELOPMENT_BUILD is on its way out, but is the only one that means a development build.
#pragma warning disable UAC0009
#if UNITY_EDITOR || DEVELOPMENT_BUILD || CHIRP_CONSOLE
			string normalized = ConsoleNames.NormalizePath(group);
			if (group != null && normalized == null)
				throw new ArgumentException($"'{group}' has no letter or digit to make a name from.", nameof(group));
			if (IndexOf(options) >= 0)
				throw new InvalidOperationException($"This {options.GetType().Name} is already registered.");

			var registration = new Registration { Options = options, Group = normalized };
			if (!s_TablesComplete && !s_Classes.ContainsKey(options.GetType()))
			{
				s_Registrations.Add(registration);
				return;
			}

			string problem = AddEntries(registration);
			if (problem != null)
				throw new InvalidOperationException(problem);

			s_Registrations.Add(registration);
			RaiseChanged();
#endif
#pragma warning restore UAC0009
		}

		/// <summary>Removes the entries of an object. Does nothing when it is not registered.</summary>
		public static void Unregister(object options)
		{
			int index = IndexOf(options);
			if (index < 0)
				return;

			List<ConsoleEntry> entries = s_Registrations[index].Entries;
			s_Registrations.RemoveAt(index);
			if (entries == null)
				return;

			foreach (ConsoleEntry entry in entries)
			{
				s_ObjectsByName.Remove(entry.TypedName);
				OptionPersistence.OnRemoved(entry);
			}
			RaiseChanged();
		}

		/// <summary>
		/// Writes the present value of a stored option to its storage, for one that game code changed: only what is changed in the console is written by
		/// itself.
		/// </summary>
		/// <param name="typedName">The name that is typed, as in <c>hits.draw-casts</c>.</param>
		/// <returns>False when there is no such option, it names no storage, or the value could not be written.</returns>
		public static bool Save(string typedName) => TryGet(typedName, out ConsoleEntry entry) && OptionPersistence.Write(entry);

		/// <summary>
		/// Starts the entries of one assembly; false when they are there already, which is so in every Play session after the first while domain reload is
		/// off. Called by generated code, as are the methods below.
		/// </summary>
		public static bool BeginTable(string assembly)
		{
			if (!s_Tables.Add(assembly))
				return false;

			s_Table = assembly;
			return true;
		}

		/// <summary>Makes a <c>[ConsoleOptions]</c> class known, also when this build has none of its entries.</summary>
		public static void AddClass(Type type, string group) => s_Classes.Add(type, new OptionsClass { Group = group });

		/// <summary>Adds the entry of a static member. When its name is taken, the first one stays.</summary>
		public static void Add(ConsoleEntry entry)
		{
			entry.Table = s_Table;
			if (TryGet(entry.TypedName, out ConsoleEntry first))
			{
				Debug.LogWarning($"The console entry '{entry.TypedName}' ({entry.Path}) of {entry.Table} is left out: {first.Table} already has one with that name.");
				return;
			}

			s_StaticEntries.Add(entry);
			s_StaticByName.Add(entry.TypedName, entry);
		}

		/// <summary>Adds the entry of an instance member of a class given to <see cref="AddClass"/>. Its path leaves the group out.</summary>
		public static void Add(Type type, ConsoleEntry entry)
		{
			entry.Table = s_Table;
			s_Classes[type].Entries.Add(entry);
		}

		/// <summary>Ends the entries of one assembly, and gives the objects registered too early theirs.</summary>
		public static void EndTable()
		{
			s_Table = null;
			for (int i = 0; i < s_Registrations.Count; i++)
			{
				Registration registration = s_Registrations[i];
				if (registration.Entries != null || !s_Classes.ContainsKey(registration.Options.GetType()))
					continue;

				string problem = AddEntries(registration);
				if (problem == null)
					continue;

				Debug.LogError(problem);
				s_Registrations.RemoveAt(i--);
			}

			RaiseChanged();
		}

		/// <summary>From here on every table there will be is there, and a class that is not known is a mistake.</summary>
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
		internal static void CompleteTables()
		{
			s_TablesComplete = true;
			for (int i = 0; i < s_Registrations.Count; i++)
			{
				if (s_Registrations[i].Entries != null)
					continue;

				Debug.LogError(DescribeUnknown(s_Registrations[i].Options.GetType()));
				s_Registrations.RemoveAt(i--);
			}
		}

		/// <summary>Forgets everything, tables included, as if scripts had just been loaded. For tests.</summary>
		internal static void Reset()
		{
			s_Tables.Clear();
			s_Classes.Clear();
			s_StaticEntries.Clear();
			s_StaticByName.Clear();
			s_Table = null;
			s_TablesComplete = false;
			s_Registrations.Clear();
			s_ObjectsByName.Clear();
			OptionPersistence.Forget();
			Changed = null;
			Version++;
		}

		private static void RaiseChanged()
		{
			Version++;
			// First, so that who listens sees the stored values.
			OptionPersistence.Apply();
			Changed?.Invoke();
		}

		/// <summary>Makes and adds an object's entries, or gives the reason why not and adds none.</summary>
		private static string AddEntries(Registration registration)
		{
			Type type = registration.Options.GetType();
			if (!s_Classes.TryGetValue(type, out OptionsClass optionsClass))
				return DescribeUnknown(type);

			string group = registration.Group ?? optionsClass.Group;
			var entries = new List<ConsoleEntry>(optionsClass.Entries.Count);
			foreach (ConsoleEntry source in optionsClass.Entries)
			{
				ConsoleEntry entry = source.For(registration.Options, group);
				if (TryGet(entry.TypedName, out ConsoleEntry taken))
					return $"The options of this {type.Name} are not added: the name '{entry.TypedName}' is taken by {taken.Path} of {taken.Table}. Give Register another group.";
				entries.Add(entry);
			}

			foreach (ConsoleEntry entry in entries)
				s_ObjectsByName.Add(entry.TypedName, entry);
			registration.Entries = entries;
			return null;
		}

		private static string DescribeUnknown(Type type) =>
			$"{type.FullName} cannot be registered: the class itself needs [ConsoleOptions], and its assembly a reference to WhiteSparrow.Logging.Console.Commands.";

		private static int IndexOf(object options)
		{
			for (int i = 0; i < s_Registrations.Count; i++)
			{
				if (ReferenceEquals(s_Registrations[i].Options, options))
					return i;
			}

			return -1;
		}
	}
}
