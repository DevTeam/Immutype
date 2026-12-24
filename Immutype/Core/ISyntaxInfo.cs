namespace Immutype.Core;

internal interface ISyntaxInfo
{
    bool IsValueType(TypeDeclarationSyntax type);

    ParameterListSyntax? GetUnionCases(TypeDeclarationSyntax type);

    // A syntax-only prefilter: the type has an attribute named Target, so the transform resolves it.
    bool HasTargetAttributeCandidate(MemberDeclarationSyntax member);

    bool HasTargetAttribute(MemberDeclarationSyntax member, Compilation compilation);

    bool HasIgnoreAttribute(ParameterSyntax parameter, Compilation compilation);

    bool IsMemberIgnored(IReadOnlyList<TypeDeclarationSyntax> parts, string memberName, Compilation compilation);

    bool IsAccessible(IEnumerable<SyntaxToken> modifiers);

    string GetMemberName(IReadOnlyList<TypeDeclarationSyntax> parts, SyntaxToken parameter, Compilation compilation);

    bool NeedsNullGuard(Compilation compilation, TypeSyntax type);

    // A positional record or a record struct supports `with`, because every parameter is a settable
    // member; a type with a constructor that takes parameters is copied through it, and a class
    // without one is copied through an object initializer.
    CopyStrategy GetCopyStrategy(IReadOnlyList<TypeDeclarationSyntax> parts, bool hasPrimaryConstructor);

    TargetOptions GetOptions(IReadOnlyList<TypeDeclarationSyntax> parts, Compilation compilation);
}
