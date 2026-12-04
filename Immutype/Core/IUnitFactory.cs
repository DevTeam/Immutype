namespace Immutype.Core;

internal interface IUnitFactory
{
    Source Create(TypeSpec spec);
}
