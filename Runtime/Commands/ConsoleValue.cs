using System;
using System.Globalization;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>One value of an option or an argument, held without boxing.</summary>
	/// <remarks>Reading it as another kind than <see cref="Kind"/> throws. An enum's value does not know its names; its <see cref="ConsoleParameter"/> does.</remarks>
	public readonly struct ConsoleValue : IEquatable<ConsoleValue>
	{
		private readonly long m_number;
		private readonly object m_reference;

		/// <summary>What it holds; <see cref="ConsoleValueKind.None"/> for <c>default</c>.</summary>
		public ConsoleValueKind Kind { get; }

		private ConsoleValue(ConsoleValueKind kind, long number, object reference = null)
		{
			Kind = kind;
			m_number = number;
			m_reference = reference;
		}

		/// <summary>An <c>int</c>.</summary>
		public static ConsoleValue From(int value) => new ConsoleValue(ConsoleValueKind.Int, value);

		/// <summary>A <c>float</c>.</summary>
		public static ConsoleValue From(float value) => new ConsoleValue(ConsoleValueKind.Float, BitConverter.SingleToInt32Bits(value));

		/// <summary>A <c>bool</c>.</summary>
		public static ConsoleValue From(bool value) => new ConsoleValue(ConsoleValueKind.Bool, value ? 1 : 0);

		/// <summary>A text, which can be null.</summary>
		public static ConsoleValue From(string value) => new ConsoleValue(ConsoleValueKind.String, 0, value);

		/// <summary>A scene object; null for none.</summary>
		public static ConsoleValue From(Object value) => new ConsoleValue(ConsoleValueKind.Object, 0, value);

		/// <summary>An enum's value, as its underlying number.</summary>
		public static ConsoleValue FromEnum(long value) => new ConsoleValue(ConsoleValueKind.Enum, value);

		/// <summary>The <c>int</c>; throws for another kind.</summary>
		public int AsInt => (int)Number(ConsoleValueKind.Int);

		/// <summary>The <c>float</c>; throws for another kind.</summary>
		public float AsFloat => BitConverter.Int32BitsToSingle((int)Number(ConsoleValueKind.Float));

		/// <summary>The <c>bool</c>; throws for another kind.</summary>
		public bool AsBool => Number(ConsoleValueKind.Bool) != 0;

		/// <summary>The text; can be null.</summary>
		public string AsString => (string)Reference(ConsoleValueKind.String);

		/// <summary>The enum's underlying number.</summary>
		public long AsEnum => Number(ConsoleValueKind.Enum);

		/// <summary>The scene object; null for none, and one that has been destroyed compares equal to null.</summary>
		public Object AsObject => (Object)Reference(ConsoleValueKind.Object);

		public bool Equals(ConsoleValue other)
		{
			if (Kind != other.Kind || m_number != other.m_number)
				return false;

			return Kind == ConsoleValueKind.String ? string.Equals((string)m_reference, (string)other.m_reference) : ReferenceEquals(m_reference, other.m_reference);
		}

		public override bool Equals(object obj) => obj is ConsoleValue other && Equals(other);

		public override int GetHashCode() => HashCode.Combine(Kind, m_number, m_reference);

		/// <summary>The value as text, with a point as the decimal mark whatever the system's language. An enum's is its number.</summary>
		public override string ToString()
		{
			switch (Kind)
			{
				case ConsoleValueKind.Int:
				case ConsoleValueKind.Enum:
					return m_number.ToString(CultureInfo.InvariantCulture);
				case ConsoleValueKind.Float:
					return AsFloat.ToString("R", CultureInfo.InvariantCulture);
				case ConsoleValueKind.Bool:
					return m_number != 0 ? "true" : "false";
				case ConsoleValueKind.String:
					return (string)m_reference ?? string.Empty;
				case ConsoleValueKind.Object:
					Object value = AsObject;
					return value != null ? value.name : "none";
				default:
					return string.Empty;
			}
		}

		private long Number(ConsoleValueKind kind)
		{
			if (Kind != kind)
				ThrowKind(kind);
			return m_number;
		}

		private object Reference(ConsoleValueKind kind)
		{
			if (Kind != kind)
				ThrowKind(kind);
			return m_reference;
		}

		private void ThrowKind(ConsoleValueKind asked) => throw new InvalidOperationException($"The value is of kind {Kind}, not {asked}.");
	}
}
