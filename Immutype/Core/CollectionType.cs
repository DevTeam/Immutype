namespace Immutype.Core;

internal sealed record CollectionType(string ElementType, string? Container, bool IsImmutable)
{
    public string ParamsType => $"{ElementType}[]";

    public bool IsArray => Container == null;

    public bool IsSorted => Container == "ImmutableSortedSet";

    // The sorted set keeps the comparer of the source value, so a copy sorts and compares items
    // the same way as the original.
    private string Comparer(string source) =>
        $"({source}?.KeyComparer ?? global::System.Collections.Generic.Comparer<{ElementType}>.Default)";

    private string Materialize(string items) =>
        Container switch
        {
            null => $"global::System.Linq.Enumerable.ToArray({items})",
            "List" => $"new global::System.Collections.Generic.List<{ElementType}>({items})",
            "HashSet" => $"new global::System.Collections.Generic.HashSet<{ElementType}>({items})",
            "Queue" => $"new global::System.Collections.Generic.Queue<{ElementType}>({items})",
            "Stack" => $"new global::System.Collections.Generic.Stack<{ElementType}>({items})",
            "ImmutableList" => $"global::System.Collections.Immutable.ImmutableList.CreateRange<{ElementType}>({items})",
            "ImmutableArray" => $"global::System.Collections.Immutable.ImmutableArray.CreateRange<{ElementType}>({items})",
            "ImmutableQueue" => $"global::System.Collections.Immutable.ImmutableQueue.CreateRange<{ElementType}>({items})",
            "ImmutableStack" => $"global::System.Collections.Immutable.ImmutableStack.CreateRange<{ElementType}>({items})",
            "ImmutableHashSet" => $"global::System.Collections.Immutable.ImmutableHashSet.CreateRange<{ElementType}>({items})",
            "ImmutableSortedSet" => $"global::System.Collections.Immutable.ImmutableSortedSet.CreateRange<{ElementType}>({items})",
            "FrozenSet" => $"global::System.Collections.Frozen.FrozenSet.ToFrozenSet<{ElementType}>({items})",
            _ => IsImmutable
                ? $"global::System.Collections.Immutable.{Container}.CreateRange<{ElementType}>({items})"
                : $"new global::System.Collections.Generic.{Container}<{ElementType}>({items})"
        };

    public string Materialize(string items, string source) =>
        IsSorted
            ? $"global::System.Collections.Immutable.ImmutableSortedSet.CreateRange<{ElementType}>({Comparer(source)}, {items})"
            : Materialize(items);

    // A sequence operation builds a List<T> local, so the target container is created from it
    // without the extra copy that the generic form would make for a List<T> parameter.
    public string MaterializeItems(string items) =>
        Container == "List" ? items : Materialize(items);

    public string OrEmpty(string items, bool nullable)
    {
        if (Container != "ImmutableArray")
        {
            return $"({items} ?? global::System.Linq.Enumerable.Empty<{ElementType}>())";
        }

        var value = nullable ? $"{items}.GetValueOrDefault()" : items;
        return $"({value}.IsDefault ? global::System.Collections.Immutable.ImmutableArray<{ElementType}>.Empty : {value})";
    }
}
