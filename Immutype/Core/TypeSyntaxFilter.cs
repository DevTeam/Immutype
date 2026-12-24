// ReSharper disable ClassNeverInstantiated.Global
namespace Immutype.Core;

internal class TypeSyntaxFilter(ISyntaxInfo syntaxInfo) : ITypeSyntaxFilter
{
    // The filter decides whether the type is usable and reports the diagnostic that explains
    // a skip, so the filter only selects the types the user marked with the attribute.
    public bool IsAccepted(TypeDeclarationSyntax typeDeclarationSyntax) =>
        syntaxInfo.HasTargetAttributeCandidate(typeDeclarationSyntax);
}
