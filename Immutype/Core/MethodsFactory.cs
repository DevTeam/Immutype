namespace Immutype.Core;

internal sealed class MethodsFactory(
    IReadOnlyCollection<IMethodFactory> methodFactories,
    INameService nameService) : IMethodsFactory
{
    public void Build(LineBuilder code, TypeSpec spec)
    {
        var isUnion = spec.UnionValueName != null;
        var extensions = new ExtensionMethods(
            code,
            spec,
            spec.ExtensionClassName,
            spec.TypeParametersList,
            $"{spec.ReceiverModifier} {spec.FullTargetType} {spec.ReceiverName}",
            spec.GuardReceiver && spec.Options.NullGuard,
            isUnion
                ? [$"{spec.ReceiverName}.Value"]
                : [.. spec.Parameters.Values.Select(parameter => parameter.Member)]);

        if (isUnion)
        {
            foreach (var unionCase in spec.UnionCases)
            {
                var parameter = new ParameterSpec(
                    spec.UnionValueName!,
                    unionCase,
                    null,
                    $"{spec.ReceiverName}.Value",
                    null,
                    null,
                    false,
                    string.Empty,
                    EquatableArray<string>.Empty,
                    null,
                    false);

                var method = new MethodContext(extensions, parameter, 0, "Value", null, null, null, true);
                foreach (var factory in methodFactories)
                {
                    factory.Build(method);
                }
            }

            return;
        }

        for (var index = 0; index < spec.Parameters.Count; index++)
        {
            var parameter = spec.Parameters[index];
            if (parameter.IsIgnored)
            {
                continue;
            }

            var method = new MethodContext(
                extensions,
                parameter,
                index,
                nameService.ConvertToName(parameter.Name),
                parameter.Collection,
                parameter.Dictionary,
                parameter.GuardType);

            foreach (var factory in methodFactories)
            {
                factory.Build(method);
            }
        }
    }
}
