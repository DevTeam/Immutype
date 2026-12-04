// ReSharper disable UnusedMember.Global
namespace Immutype.Core;

internal interface ISourceBuilder
{
    IEnumerable<Source> Build(IEnumerable<TypeSpec> specs);
}
