// ReSharper disable LoopCanBeConvertedToQuery
namespace Immutype.Core;

internal class SourceBuilder(IUnitFactory unitFactory) : ISourceBuilder
{
    public IEnumerable<Source> Build(IEnumerable<TypeSpec> specs)
    {
        var hintNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in specs)
        {
            if (!hintNames.Add(spec.HintName))
            {
                continue;
            }

            yield return unitFactory.Create(spec);
        }
    }
}
