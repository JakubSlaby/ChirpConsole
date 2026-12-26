namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Where the values of options are kept between sessions. An option names one with <see cref="ConsoleOptionAttribute.Storage"/>, the id it was given to
	/// <see cref="ConsoleStorage.Register"/> under. Main thread only.
	/// </summary>
	/// <remarks>
	/// A value is an <see cref="ConsoleValueKind.Int"/>, a <see cref="ConsoleValueKind.Float"/>, a <see cref="ConsoleValueKind.Bool"/> or a
	/// <see cref="ConsoleValueKind.String"/>; an enum is given as the string of its name. The key is <c>chirp.console/</c> and the typed name. What a
	/// method throws is logged once for each storage, and the console goes on.
	/// </remarks>
	public interface IConsoleOptionStorage
	{
		/// <summary>Gives the value kept under a key.</summary>
		/// <param name="key">The key.</param>
		/// <param name="kind">The kind of value that is wanted.</param>
		/// <param name="value">
		/// The value, of that kind. When something is kept that is not of that kind, a value of any other kind: the console then ignores it with a
		/// warning.
		/// </param>
		/// <returns>False when nothing is kept under the key.</returns>
		bool TryRead(string key, ConsoleValueKind kind, out ConsoleValue value);

		/// <summary>Keeps a value. It may be held in memory until <see cref="Flush"/>.</summary>
		void Write(string key, in ConsoleValue value);

		/// <summary>Forgets what is kept under a key.</summary>
		void Delete(string key);

		/// <summary>
		/// Makes what was written and deleted last. Called when the console closes, when the application loses the focus or quits and when Play mode
		/// ends, and only when something changed since the last call.
		/// </summary>
		void Flush();
	}
}
