using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>The built-in storage, <see cref="ConsoleStorage.PlayerPrefs"/>. A bool is kept as the number 0 or 1.</summary>
	public sealed class PlayerPrefsOptionStorage : IConsoleOptionStorage
	{
		/// <inheritdoc />
		public bool TryRead(string key, ConsoleValueKind kind, out ConsoleValue value)
		{
			value = default;
			if (!PlayerPrefs.HasKey(key))
				return false;

			// PlayerPrefs tells no types: a getter gives its fallback for a value of another one, so two fallbacks show it.
			switch (kind)
			{
				case ConsoleValueKind.Int:
				case ConsoleValueKind.Bool:
					int number = PlayerPrefs.GetInt(key, int.MinValue);
					if (number != PlayerPrefs.GetInt(key, int.MaxValue))
						break;
					if (kind == ConsoleValueKind.Int)
						value = ConsoleValue.From(number);
					else if (number == 0 || number == 1)
						value = ConsoleValue.From(number == 1);
					break;
				case ConsoleValueKind.Float:
					float real = PlayerPrefs.GetFloat(key, float.MinValue);
					if (real == PlayerPrefs.GetFloat(key, float.MaxValue))
						value = ConsoleValue.From(real);
					break;
				case ConsoleValueKind.String:
					string text = PlayerPrefs.GetString(key, "0");
					if (text == PlayerPrefs.GetString(key, "1"))
						value = ConsoleValue.From(text);
					break;
			}

			// Left as no kind when what is there does not fit.
			return true;
		}

		/// <inheritdoc />
		public void Write(string key, in ConsoleValue value)
		{
			switch (value.Kind)
			{
				case ConsoleValueKind.Int:
					PlayerPrefs.SetInt(key, value.AsInt);
					break;
				case ConsoleValueKind.Bool:
					PlayerPrefs.SetInt(key, value.AsBool ? 1 : 0);
					break;
				case ConsoleValueKind.Float:
					PlayerPrefs.SetFloat(key, value.AsFloat);
					break;
				case ConsoleValueKind.String:
					PlayerPrefs.SetString(key, value.AsString ?? "");
					break;
				default:
					throw new System.ArgumentException($"A value of kind {value.Kind} cannot be kept.", nameof(value));
			}
		}

		/// <inheritdoc />
		public void Delete(string key) => PlayerPrefs.DeleteKey(key);

		/// <inheritdoc />
		public void Flush() => PlayerPrefs.Save();
	}
}
