namespace Immutype.Core;

internal sealed record ExtensionMethods(
    LineBuilder Code,
    TypeSpec Spec,
    string ExtensionClassName,
    string TypeParameters,
    string Receiver,
    bool GuardReceiver,
    string[] MemberArguments);

internal sealed record MethodContext(
    ExtensionMethods Extensions,
    ParameterSpec Parameter,
    int Index,
    string Name,
    CollectionType? Collection,
    DictionaryType? Dictionary,
    string? ArgumentGuardType,
    bool IsUnion = false)
{
    public string ArgumentName => IsUnion ? Extensions.Spec.UnionValueName ?? "value" : Parameter.Name;

    public string ParameterType => Parameter.Type;

    public string MemberAccess => IsUnion ? $"{Extensions.Spec.ReceiverName}.Value" : Extensions.MemberArguments[Index];

    public string CreateCopy(string replacement) =>
        Extensions.Spec.CopyStrategy switch
        {
            CopyStrategy.With => $"{Extensions.Spec.ReceiverName} with {{ {Parameter.MemberName} = {replacement} }}",
            CopyStrategy.Initializer => $"new {Extensions.Spec.FullTargetType} {{ "
                + string.Join(", ", Extensions.Spec.Parameters.Values
                    .Where(parameter => !parameter.IsIgnored)
                    .Select(parameter => parameter.Index == Index
                        ? $"{parameter.MemberName} = {replacement}"
                        : $"{parameter.MemberName} = {parameter.Member}"))
                + " }",
            _ => $"new {Extensions.Spec.FullTargetType}({string.Join(", ", Extensions.MemberArguments.Select((argument, index) => index == Index ? replacement : argument))})"
        };
}
