namespace Immutype.Core;

internal sealed class DataContainerFactory : IDataContainerFactory
{
    public CollectionType? GetCollection(TypeSyntax type, ITypeSymbol? symbol)
    {
        if (type is NullableTypeSyntax nullable)
        {
            type = nullable.ElementType;
            symbol = symbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } named
                ? named.TypeArguments[0]
                : null;
        }

        if (symbol is IArrayTypeSymbol { Rank: 1 })
        {
            return new CollectionType(GetElementText(type), null, false);
        }

        if (symbol is INamedTypeSymbol { TypeArguments.Length: 1 } generic)
        {
            var container = GetContainer(GetFullMetadataName(generic.OriginalDefinition));
            if (container != null)
            {
                return container(GetElementText(type));
            }
        }

        // The symbol is unavailable for a type the compiler cannot resolve, so the simple name is
        // used, which keeps the previous behaviour for such a code.
        return symbol == null ? GetBySyntax(type) : null;
    }

    public DictionaryType? GetDictionary(ITypeSymbol? symbol)
    {
        if (symbol is not INamedTypeSymbol named)
        {
            return null;
        }

        var definition = named.OriginalDefinition;
        var metadataName = GetFullMetadataName(definition);
        var container = metadataName switch
        {
            "System.Collections.Generic.Dictionary`2" or "System.Collections.Generic.IDictionary`2"
                or "System.Collections.Generic.IReadOnlyDictionary`2" => "Dictionary",
            "System.Collections.Immutable.ImmutableDictionary`2" or "System.Collections.Immutable.IImmutableDictionary`2" => "ImmutableDictionary",
            "System.Collections.Immutable.ImmutableSortedDictionary`2" => "ImmutableSortedDictionary",
            "System.Collections.Concurrent.ConcurrentDictionary`2" => "ConcurrentDictionary",
            "System.Collections.Frozen.FrozenDictionary`2" => "FrozenDictionary",
            _ => null
        };

        if (container == null || named.TypeArguments.Length != 2)
        {
            return null;
        }

        return new DictionaryType(named.TypeArguments[0].ToDisplayString(), named.TypeArguments[1].ToDisplayString(), container);
    }

    private static CollectionType? GetBySyntax(TypeSyntax type)
    {
        if (type is NullableTypeSyntax nullable)
        {
            type = nullable.ElementType;
        }

        switch (type)
        {
            case ArrayTypeSyntax { RankSpecifiers.Count: 1 } array when array.RankSpecifiers[0].Rank == 1:
                return new CollectionType(array.ElementType.ToString(), null, false);

            case QualifiedNameSyntax qualified:
                type = qualified.Right;
                break;
        }

        if (type is not GenericNameSyntax { TypeArgumentList.Arguments.Count: 1 } generic)
        {
            return null;
        }

        var element = generic.TypeArgumentList.Arguments[0].ToString();
        var container = GetContainer(generic.Identifier.ValueText);
        return container?.Invoke(element);
    }

    private static Func<string, CollectionType>? GetContainer(string name) =>
        name switch
        {
            "System.Collections.Generic.List`1" or "System.Collections.Generic.IEnumerable`1"
                or "System.Collections.Generic.IReadOnlyCollection`1" or "System.Collections.Generic.IReadOnlyList`1"
                or "System.Collections.Generic.ICollection`1" or "System.Collections.Generic.IList`1"
                or "List" or "IEnumerable" or "IReadOnlyCollection" or "IReadOnlyList" or "ICollection" or "IList" =>
                element => new CollectionType(element, "List", false),
            "System.Collections.Generic.HashSet`1" or "System.Collections.Generic.ISet`1"
                or "System.Collections.Generic.IReadOnlySet`1"
                or "HashSet" or "ISet" or "IReadOnlySet" =>
                element => new CollectionType(element, "HashSet", false),
            "System.Collections.Generic.Queue`1" or "Queue" => element => new CollectionType(element, "Queue", false),
            "System.Collections.Generic.Stack`1" or "Stack" => element => new CollectionType(element, "Stack", false),
            "System.Collections.Immutable.ImmutableList`1" or "System.Collections.Immutable.IImmutableList`1"
                or "ImmutableList" or "IImmutableList" =>
                element => new CollectionType(element, "ImmutableList", true),
            "System.Collections.Immutable.ImmutableArray`1" or "ImmutableArray" =>
                element => new CollectionType(element, "ImmutableArray", true),
            "System.Collections.Immutable.ImmutableHashSet`1" or "System.Collections.Immutable.IImmutableSet`1"
                or "ImmutableHashSet" or "IImmutableSet" =>
                element => new CollectionType(element, "ImmutableHashSet", true),
            "System.Collections.Immutable.ImmutableSortedSet`1"
                or "ImmutableSortedSet" =>
                element => new CollectionType(element, "ImmutableSortedSet", true),
            "System.Collections.Frozen.FrozenSet`1" or "FrozenSet" =>
                element => new CollectionType(element, "FrozenSet", true),
            "System.Collections.Immutable.ImmutableQueue`1" or "System.Collections.Immutable.IImmutableQueue`1"
                or "ImmutableQueue" or "IImmutableQueue" =>
                element => new CollectionType(element, "ImmutableQueue", true),
            "System.Collections.Immutable.ImmutableStack`1" or "System.Collections.Immutable.IImmutableStack`1"
                or "ImmutableStack" or "IImmutableStack" =>
                element => new CollectionType(element, "ImmutableStack", true),
            _ => null
        };

    private static string GetElementText(TypeSyntax type) =>
        type switch
        {
            ArrayTypeSyntax array => array.ElementType.ToString(),
            GenericNameSyntax { TypeArgumentList.Arguments.Count: 1 } generic => generic.TypeArgumentList.Arguments[0].ToString(),
            QualifiedNameSyntax qualified => GetElementText(qualified.Right),
            AliasQualifiedNameSyntax alias => GetElementText(alias.Name),
            NullableTypeSyntax nullable => GetElementText(nullable.ElementType),
            var other => other.ToString()
        };

    private static string GetFullMetadataName(INamedTypeSymbol symbol)
    {
        var namespaceName = symbol.ContainingNamespace?.ToDisplayString();
        return string.IsNullOrEmpty(namespaceName)
            ? symbol.MetadataName
            : $"{namespaceName}.{symbol.MetadataName}";
    }
}
