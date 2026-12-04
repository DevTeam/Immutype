namespace Immutype.Core;

internal interface ISyntaxInfo
{
    bool IsValueType(TypeDeclarationSyntax type);

    ParameterListSyntax? GetUnionCases(TypeDeclarationSyntax type);

    bool HasTargetAttribute(MemberDeclarationSyntax member);

    bool HasIgnoreAttribute(ParameterSyntax parameter);

    bool IsAccessible(IEnumerable<SyntaxToken> modifiers);

    string GetMemberName(IReadOnlyList<TypeDeclarationSyntax> parts, SyntaxToken parameter, Compilation compilation);

    bool NeedsNullGuard(Compilation compilation, TypeSyntax type);

    TargetOptions GetOptions(IReadOnlyList<TypeDeclarationSyntax> parts);
}
