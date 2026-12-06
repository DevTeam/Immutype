namespace Immutype.Core;

using System.Globalization;

// The language of the error and warning messages. It comes from the ImmutypeCulture build property,
// so the text does not depend on the culture of the machine that runs the compiler, and falls back to
// the UI culture of the compiler process.
internal static class CultureOptions
{
    private const string CultureProperty = "build_property.ImmutypeCulture";

    // Roslyn 3.8 exposes the options of the run through the same GlobalOptions of the provider, so
    // both generator implementations call this method with that set of options.
    public static CultureInfo GetCulture(AnalyzerConfigOptions options) =>
        options.TryGetValue(CultureProperty, out var culture)
        && !string.IsNullOrWhiteSpace(culture)
        && TryGetCulture(culture.Trim()) is { } requested
            ? requested
            : CultureInfo.CurrentUICulture;

    // An unknown culture is checked here, so a typo in the property cannot fail the whole generation.
    private static CultureInfo? TryGetCulture(string name)
    {
        try
        {
            return CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }
}
