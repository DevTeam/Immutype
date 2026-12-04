namespace Immutype.Core;

// The model of a namespace scope with the using directives written inside it.
internal sealed record ScopeSpec(string Name, EquatableArray<string> Usings);

// The model of a constructor parameter used as a source of an extension method.
internal sealed record ParameterSpec(
    string Name,
    string Type,
    string? Default,
    string Member,
    string? GuardType,
    CollectionType? Collection,
    bool IsNullable,
    string Attributes,
    EquatableArray<string> Comments,
    string? DocComment,
    bool IsIgnored);

// The model of the type marked by the Immutype.Target attribute.
// It is built by the transform of the incremental pipeline and has to stay equatable.
internal sealed record TypeSpec(
    string HintName,
    string TargetType,
    string Accessibility,
    string ExtensionClassName,
    EquatableArray<ScopeSpec> Scopes,
    EquatableArray<string> FileUsings,
    EquatableArray<string> TypeParameters,
    EquatableArray<string> Constraints,
    bool NullableEnabled,
    bool HasExcludeFromCodeCoverage,
    bool GuardReceiver,
    string ReceiverModifier,
    string ReceiverName,
    EquatableArray<ParameterSpec> Parameters,
    string? UnionValueName,
    EquatableArray<string> UnionCases,
    TargetOptions Options)
{
    public string TypeParametersList => TypeParameters.Count == 0 ? string.Empty : $"<{string.Join(", ", TypeParameters.Values)}>";

    public string FullTargetType => TargetType;
}
