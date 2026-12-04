namespace Immutype.Core;

internal interface ITypeSpecFactory
{
    TypeSpec? Create(TypeDeclarationSyntax syntax, Compilation compilation);
}
