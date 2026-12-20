namespace Immutype.Core;

internal sealed record EquatableArray<T>(T[] Values)
    where T : IEquatable<T>
{
    public static readonly EquatableArray<T> Empty = new([]);

    public int Count => Values.Length;

    public T this[int index] => Values[index];

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)Values).GetEnumerator();

    public bool Equals(EquatableArray<T>? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (Values.Length != other.Values.Length)
        {
            return false;
        }

        for (var i = 0; i < Values.Length; i++)
        {
            if (!Values[i].Equals(other.Values[i]))
            {
                return false;
            }
        }

        return true;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 19;
            foreach (var value in Values)
            {
                // An element can be null at run time even when T is annotated as non-nullable.
                // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
                hash = hash * 31 + (value is null ? 0 : value.GetHashCode());
            }

            return hash;
        }
    }
}
