namespace Immutype.Core;

internal static class Diagnostics
{
    public const string NestedTypeIgnoredId = "IMM0001";
    public const string InaccessibleTypeIgnoredId = "IMM0002";
    public const string NoParametersId = "IMM0003";
    public const string ParameterWithoutMemberId = "IMM0004";

    private const string Category = "Immutype";
    private const string HelpLink = "https://github.com/DevTeam/Immutype";

    private static readonly DiagnosticDescriptor NestedTypeIgnored = new(
        NestedTypeIgnoredId,
        "A nested type marked with the Immutype.Target attribute is ignored",
        "{0}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The extension methods are generated only for top-level types.",
        helpLinkUri: HelpLink);

    private static readonly DiagnosticDescriptor InaccessibleTypeIgnored = new(
        InaccessibleTypeIgnoredId,
        "An inaccessible type marked with the Immutype.Target attribute is ignored",
        "{0}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The extension methods are generated only for public and internal types.",
        helpLinkUri: HelpLink);

    private static readonly DiagnosticDescriptor NoParameters = new(
        NoParametersId,
        "A type marked with the Immutype.Target attribute has no suitable constructor",
        "{0}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Mark a constructor with the Immutype.Target attribute to choose it, or give the type a positional record parameter list.",
        helpLinkUri: HelpLink);

    private static readonly DiagnosticDescriptor ParameterWithoutMember = new(
        ParameterWithoutMemberId,
        "A constructor parameter has no matching member",
        "{0}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The generated method reads the property or field that has the same name as the constructor parameter.",
        helpLinkUri: HelpLink);

    public static DiagnosticDescriptor GetDescriptor(string id) =>
        id switch
        {
            NestedTypeIgnoredId => NestedTypeIgnored,
            InaccessibleTypeIgnoredId => InaccessibleTypeIgnored,
            NoParametersId => NoParameters,
            ParameterWithoutMemberId => ParameterWithoutMember,
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown Immutype diagnostic.")
        };
}
