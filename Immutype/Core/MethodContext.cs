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
        CreateCopyWith([(Index, replacement)]);

    public string CreateCopyWith(IReadOnlyList<(int Index, string Value)> replacements) =>
        Extensions.Spec.CopyStrategy switch
        {
            CopyStrategy.With => $"{Extensions.Spec.ReceiverName} with {{ {string.Join(", ", replacements.Select(replacement => $"{Extensions.Spec.Parameters[replacement.Index].MemberName} = {replacement.Value}"))} }}",
            CopyStrategy.Initializer => $"new {Extensions.Spec.FullTargetType} {{ "
                + string.Join(", ", Extensions.Spec.Parameters.Values
                    .Select(parameter => $"{parameter.MemberName} = {Find(replacements, parameter.Index) ?? parameter.Member}"))
                + " }",
            _ => $"new {Extensions.Spec.FullTargetType}({string.Join(", ", Extensions.MemberArguments.Select((argument, index) => Find(replacements, index) ?? argument))})"
        };

    private static string? Find(IReadOnlyList<(int Index, string Value)> replacements, int index)
    {
        foreach (var replacement in replacements)
        {
            if (replacement.Index == index)
            {
                return replacement.Value;
            }
        }

        return null;
    }
}
