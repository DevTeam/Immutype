namespace Immutype.Core;

internal interface IDataContainerFactory
{
    // The symbol decides the kind of the collection, so a type called List that lives in another
    // namespace is no longer mistaken for System.Collections.Generic.List.
    CollectionType? GetCollection(TypeSyntax type, ITypeSymbol? symbol);
}
