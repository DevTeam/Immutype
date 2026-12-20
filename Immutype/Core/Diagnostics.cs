namespace Immutype.Core;

using System.Globalization;

internal static class Diagnostics
{
    public const string InaccessibleTypeIgnoredId = "IMM0002";
    public const string NoParametersId = "IMM0003";
    public const string ParameterWithoutMemberId = "IMM0004";

    private const string Category = "Immutype";
    private const string HelpLink = "https://github.com/DevTeam/Immutype";

    // The descriptor is built on every report, because its title and description come from the
    // resources of the culture of the run, and the compiler runs many builds in one process.
    public static DiagnosticDescriptor GetDescriptor(string id, CultureInfo culture) =>
        id switch
        {
            InaccessibleTypeIgnoredId => new DiagnosticDescriptor(
                InaccessibleTypeIgnoredId,
                GetString(nameof(Strings.Title_InaccessibleTypeIgnored), culture),
                "{0}",
                Category,
                DiagnosticSeverity.Warning,
                isEnabledByDefault: true,
                description: GetString(nameof(Strings.Description_InaccessibleTypeIgnored), culture),
                helpLinkUri: HelpLink),
            NoParametersId => new DiagnosticDescriptor(
                NoParametersId,
                GetString(nameof(Strings.Title_NoSuitableConstructor), culture),
                "{0}",
                Category,
                DiagnosticSeverity.Warning,
                isEnabledByDefault: true,
                description: GetString(nameof(Strings.Description_NoSuitableConstructor), culture),
                helpLinkUri: HelpLink),
            ParameterWithoutMemberId => new DiagnosticDescriptor(
                ParameterWithoutMemberId,
                GetString(nameof(Strings.Title_ParameterWithoutMember), culture),
                "{0}",
                Category,
                DiagnosticSeverity.Warning,
                isEnabledByDefault: true,
                description: GetString(nameof(Strings.Description_ParameterWithoutMember), culture),
                helpLinkUri: HelpLink),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown Immutype diagnostic.")
        };

    // A missing entry of a satellite assembly falls back to the base resource, and if even that one is
    // missing the key itself is shown, so a diagnostic is never lost because of a translation.
    internal static string GetString(string key, CultureInfo culture) =>
        Strings.ResourceManager.GetString(key, culture) ?? key;

    internal static string Format(string key, CultureInfo culture, params string?[] args) =>
        string.Format(CultureInfo.InvariantCulture, GetString(key, culture), [.. args]);
}
