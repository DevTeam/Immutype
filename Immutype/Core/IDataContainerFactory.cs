namespace Immutype.Core;

internal interface IDataContainerFactory
{
    // The symbol decides the kind of the collection, so a type called List that lives in another
    // namespace is no longer mistaken for System.Collections.Generic.List.
    CollectionType? GetCollection(TypeSyntax type, ITypeSymbol? symbol);

    // A dictionary is detected by the interfaces its symbol implements, so a user type with the
    // same simple name is not treated as one.
    DictionaryType? GetDictionary(ITypeSymbol? symbol);
}
