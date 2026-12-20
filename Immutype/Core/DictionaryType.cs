namespace Immutype.Core;

// A dictionary target of the extension methods. The generated methods work with key/value pairs,
// so a caller writes AddItems(("math", 5)) instead of a whole dictionary.
internal sealed record DictionaryType(string KeyType, string ValueType, string Container)
{
    public string PairType => $"global::System.Collections.Generic.KeyValuePair<{KeyType}, {ValueType}>";

    public string PairsType => $"( {KeyType} Key, {ValueType} Value )[]";

    public string PairsSequenceType => $"global::System.Collections.Generic.IEnumerable<({KeyType} Key, {ValueType} Value)>";

    public bool IsSorted => Container == "ImmutableSortedDictionary";

    // The sorted dictionary keeps both comparers of the source value, so a copy compares keys
    // and values the same way as the original.
    public string KeyComparer(string source) =>
        $"({source}?.KeyComparer ?? global::System.Collections.Generic.Comparer<{KeyType}>.Default)";

    private string ValueComparer(string source) =>
        $"({source}?.ValueComparer ?? global::System.Collections.Generic.EqualityComparer<{ValueType}>.Default)";

    // The type the property accepts, built from a mutable dictionary of the same pairs.
    public string Target(string items) =>
        Container switch
        {
            "ImmutableDictionary" => $"global::System.Collections.Immutable.ImmutableDictionary.CreateRange<{KeyType}, {ValueType}>({items})",
            "ImmutableSortedDictionary" => $"global::System.Collections.Immutable.ImmutableSortedDictionary.CreateRange<{KeyType}, {ValueType}>({items})",
            "FrozenDictionary" => $"global::System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary<{KeyType}, {ValueType}>({items})",
            "ConcurrentDictionary" => $"new global::System.Collections.Concurrent.ConcurrentDictionary<{KeyType}, {ValueType}>({items})",
            _ => $"new global::System.Collections.Generic.Dictionary<{KeyType}, {ValueType}>({items})"
        };

    public string Target(string items, string source) =>
        IsSorted
            ? $"global::System.Collections.Immutable.ImmutableSortedDictionary.CreateRange<{KeyType}, {ValueType}>({KeyComparer(source)}, {ValueComparer(source)}, {items})"
            : Target(items);

    private string Empty => $"global::System.Linq.Enumerable.Empty<{PairType}>()";

    public string OrEmpty(string items, bool nullable) =>
        nullable
            ? IsSorted
                ? $"({items} ?? global::System.Collections.Immutable.ImmutableSortedDictionary<{KeyType}, {ValueType}>.Empty)"
                : $"({items} ?? {Empty})"
            : items;
}
