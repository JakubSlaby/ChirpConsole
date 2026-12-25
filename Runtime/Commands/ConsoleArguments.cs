namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The arguments one run of a command is given: one for each parameter, defaults filled in.</summary>
	public readonly struct ConsoleArguments
	{
		private readonly ConsoleValue[] m_values;

		internal ConsoleArguments(ConsoleValue[] values) => m_values = values;

		/// <summary>The argument for the parameter at the same index.</summary>
		public ref readonly ConsoleValue this[int index] => ref m_values[index];
	}
}
