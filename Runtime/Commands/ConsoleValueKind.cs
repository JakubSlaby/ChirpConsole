namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>What a <see cref="ConsoleValue"/> holds.</summary>
	public enum ConsoleValueKind : byte
	{
		None,
		Int,
		Float,
		Bool,
		String,
		Enum,

		/// <summary>A <c>GameObject</c> or a <c>MonoBehaviour</c> in a scene. Only a command's parameter can be one.</summary>
		Object,
	}
}
