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
    string? ArgumentGuardType,
    bool IsUnion = false)
{
    public string ArgumentName => IsUnion ? Extensions.Spec.UnionValueName ?? "value" : Parameter.Name;

    public string ParameterType => Parameter.Type;

    public string MemberAccess => IsUnion ? $"{Extensions.Spec.ReceiverName}.Value" : Extensions.MemberArguments[Index];

    public string CreateCopy(string replacement)
    {
        var arguments = Extensions.MemberArguments.Select((argument, index) => index == Index ? replacement : argument);
        return $"new {Extensions.Spec.FullTargetType}({string.Join(", ", arguments)})";
    }
}
