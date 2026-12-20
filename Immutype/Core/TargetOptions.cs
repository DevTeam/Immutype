namespace Immutype.Core;

// The options of the Immutype.Target attribute; the defaults keep the previous behaviour.
internal sealed record TargetOptions(
    bool Collections,
    bool Defaults,
    bool Clear,
    string Prefix,
    bool Pure,
    bool Inline,
    bool NullGuard,
    bool Setters,
    bool Builder)
{
    public static readonly TargetOptions Default = new(true, true, true, "With", true, true, true, true, false);
}
