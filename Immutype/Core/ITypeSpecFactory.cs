namespace Immutype.Core;

internal interface ITypeSpecFactory
{
    TypeSpecResult Create(TypeDeclarationSyntax syntax, Compilation compilation);
}
