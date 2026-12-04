namespace Immutype.Core;

internal interface IMethodsFactory
{
    void Build(LineBuilder code, TypeSpec spec);
}
