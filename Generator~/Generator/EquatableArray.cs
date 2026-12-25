using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace WhiteSparrow.Shared.Logging.Console.Generator
{
	/// <summary>An array that is equal to another with equal items, which <see cref="ImmutableArray{T}"/> is not. The generator's caching rests on it.</summary>
	internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
		where T : IEquatable<T>
	{
		private readonly ImmutableArray<T> m_items;

		public EquatableArray(IEnumerable<T> items) => m_items = items.ToImmutableArray();

		public static EquatableArray<T> Empty => new EquatableArray<T>(ImmutableArray<T>.Empty);

		public int Count => m_items.IsDefault ? 0 : m_items.Length;

		public bool Equals(EquatableArray<T> other) => Items.SequenceEqual(other.Items);

		public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

		public override int GetHashCode()
		{
			int hash = 17;
			foreach (T item in Items)
				hash = unchecked(hash * 31 + item.GetHashCode());
			return hash;
		}

		public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)Items).GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		private ImmutableArray<T> Items => m_items.IsDefault ? ImmutableArray<T>.Empty : m_items;
	}
}
