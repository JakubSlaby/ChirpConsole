using System;
using System.Collections.Generic;
using System.Globalization;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>Runs a command on <paramref name="target"/>, which is null for a static one, and gives its result as text, or null when it has none.</summary>
	public delegate string ConsoleInvoker(object target, in ConsoleArguments arguments);

	/// <summary>Reads an option of <paramref name="target"/>, which is null for a static one.</summary>
	public delegate ConsoleValue ConsoleGetter(object target);

	/// <summary>Sets an option of <paramref name="target"/>, which is null for a static one.</summary>
	public delegate void ConsoleSetter(object target, in ConsoleValue value);

	/// <summary>One command or option of the <see cref="ConsoleRegistry"/>.</summary>
	/// <remarks>What the marked member throws comes out of <see cref="Invoke"/>, <see cref="Get"/> and <see cref="Set"/> as it is.</remarks>
	public sealed class ConsoleEntry
	{
		private readonly ConsoleParameter[] m_parameters;
		private readonly ConsoleInvoker m_invoker;
		private readonly ConsoleGetter m_getter;
		private readonly ConsoleSetter m_setter;

		/// <summary>A command. Called by generated code.</summary>
		public ConsoleEntry(string path, ConsoleParameter[] parameters, ConsoleInvoker invoker, string description = null, string hotkey = null)
			: this(path, description, hotkey)
		{
			m_parameters = parameters;
			m_invoker = invoker;
		}

		/// <summary>An option; a null <paramref name="setter"/> makes it one that can only be read. Called by generated code.</summary>
		public ConsoleEntry(
			string path,
			ConsoleParameter value,
			ConsoleGetter getter,
			ConsoleSetter setter,
			string description = null,
			string hotkey = null,
			string storage = null,
			bool applyAfterSceneLoad = false
		)
			: this(path, description, hotkey)
		{
			m_parameters = Array.Empty<ConsoleParameter>();
			Value = value;
			m_getter = getter;
			m_setter = setter;
			Storage = storage;
			ApplyAfterSceneLoad = applyAfterSceneLoad;
		}

		private ConsoleEntry(string path, string description, string hotkey)
		{
			Path = path;
			Group = ConsoleNames.GroupOf(path);
			Label = ConsoleNames.LabelOf(path);
			Source = this;
			TypedName = ConsoleNames.ToTypedName(path);
			Description = description;
			Hotkey = hotkey;
		}

		/// <summary>The entry of an options object: that of its class, in a group and acting on the object.</summary>
		private ConsoleEntry(ConsoleEntry source, string group, object target)
			: this(group + "/" + source.Path, source.Description, source.Hotkey)
		{
			m_parameters = source.m_parameters;
			m_invoker = source.m_invoker;
			m_getter = source.m_getter;
			m_setter = source.m_setter;
			Value = source.Value;
			Storage = source.Storage;
			ApplyAfterSceneLoad = source.ApplyAfterSceneLoad;
			Table = source.Table;
			Target = target;
			Source = source;
		}

		/// <summary>Group and label: <c>Hits/Draw Casts</c>.</summary>
		public string Path { get; }

		/// <summary>The path up to its last slash; empty for a path of one part.</summary>
		public string Group { get; }

		/// <summary>The path after its last slash.</summary>
		public string Label { get; }

		/// <summary>The name that is typed: <c>hits.draw-casts</c>. Unique in the registry.</summary>
		public string TypedName { get; }

		/// <summary>One sentence on what it does, or null.</summary>
		public string Description { get; }

		/// <summary>The key that runs or flips it as written on the member, or null.</summary>
		public string Hotkey { get; }

		/// <summary>The id of the storage that keeps an option's value, or null.</summary>
		public string Storage { get; }

		/// <summary>Whether an option's stored value waits until the first scene has loaded.</summary>
		public bool ApplyAfterSceneLoad { get; }

		/// <summary>True for an option, false for a command.</summary>
		public bool IsOption => m_getter != null;

		/// <summary>Whether it is an option that can be changed.</summary>
		public bool CanSet => m_setter != null;

		/// <summary>A command's parameters, in order; empty for an option.</summary>
		public IReadOnlyList<ConsoleParameter> Parameters => m_parameters;

		/// <summary>What an option's value can be; null for a command.</summary>
		public ConsoleParameter Value { get; }

		/// <summary>The options object it acts on; null for a static member.</summary>
		public object Target { get; }

		/// <summary>For an entry of an options object, the entry of its class; otherwise itself.</summary>
		internal ConsoleEntry Source { get; private set; }

		/// <summary>The assembly it was marked in.</summary>
		internal string Table { get; set; }

		/// <summary>
		/// Runs a command and gives its result as text, or null when it has none. Trailing parameters that are optional can be left out. Limits are not
		/// checked; see <see cref="ConsoleParameter.IsInRange"/>.
		/// </summary>
		/// <exception cref="InvalidOperationException">It is an option.</exception>
		/// <exception cref="ArgumentException">There are too many arguments, one that is not optional is missing, or one is of another kind.</exception>
		public string Invoke(params ConsoleValue[] arguments)
		{
			if (m_invoker == null)
				throw new InvalidOperationException($"'{TypedName}' is an option, not a command.");
			if (arguments.Length > m_parameters.Length)
				throw new ArgumentException($"'{TypedName}' takes {m_parameters.Length} arguments, not {arguments.Length}.", nameof(arguments));

			if (arguments.Length < m_parameters.Length)
			{
				int given = arguments.Length;
				Array.Resize(ref arguments, m_parameters.Length);
				for (int i = given; i < arguments.Length; i++)
				{
					if (!m_parameters[i].IsOptional)
						throw new ArgumentException($"'{TypedName}' needs a value for '{m_parameters[i].Name}'.", nameof(arguments));
					arguments[i] = m_parameters[i].Default;
				}
			}

			for (int i = 0; i < arguments.Length; i++)
				CheckKind(m_parameters[i], arguments[i]);

			return m_invoker(Target, new ConsoleArguments(arguments));
		}

		/// <summary>An option's present value. Allocates nothing itself.</summary>
		/// <exception cref="InvalidOperationException">It is a command.</exception>
		public ConsoleValue Get()
		{
			if (m_getter == null)
				throw new InvalidOperationException($"'{TypedName}' is a command, not an option.");
			return m_getter(Target);
		}

		/// <summary>Changes an option. Limits are not checked; see <see cref="ConsoleParameter.IsInRange"/>.</summary>
		/// <exception cref="InvalidOperationException">It is a command, or an option that can only be read.</exception>
		/// <exception cref="ArgumentException">The value is of another kind.</exception>
		public void Set(in ConsoleValue value)
		{
			if (m_setter == null)
				throw new InvalidOperationException($"'{TypedName}' cannot be set.");
			CheckKind(Value, value);
			m_setter(Target, value);
		}

		/// <summary>A command's result as text, with a point as the decimal mark. Called by generated code.</summary>
		public static string ResultText<T>(T result)
		{
			if (result == null)
				return "null";
			if (result is bool flag)
				return flag ? "true" : "false";
			return result is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : result.ToString();
		}

		public override string ToString() => TypedName;

		internal ConsoleEntry For(object target, string group) => new ConsoleEntry(this, group, target);

		private void CheckKind(ConsoleParameter parameter, in ConsoleValue value)
		{
			if (value.Kind != parameter.Kind)
				throw new ArgumentException($"'{parameter.Name}' of '{TypedName}' takes a value of kind {parameter.Kind}, not {value.Kind}.");
		}
	}
}
