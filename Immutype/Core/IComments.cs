namespace Immutype.Core;

internal interface IComments
{
    // Reads the <param name="..."> text of the XML documentation of a declaration.
    ImmutableDictionary<string, string> GetParamsComments(SyntaxNode node);

    // Reads the XML summary and the simple // comments of a declaration, the XML summary first.
    ImmutableArray<string> GetComments(SyntaxNode node);
}