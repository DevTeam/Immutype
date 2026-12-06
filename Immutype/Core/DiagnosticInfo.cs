namespace Immutype.Core;

// A location that survives the incremental pipeline: the syntax tree cannot be kept,
// but its path and spans can be recreated in the output step.
internal readonly record struct LocationInfo(string FilePath, TextSpan TextSpan, LinePositionSpan LineSpan)
{
    public Location ToLocation() => Location.Create(FilePath, TextSpan, LineSpan);

    public static LocationInfo Create(SyntaxNode node)
    {
        var mapped = node.GetLocation().GetMappedLineSpan();
        return new LocationInfo(mapped.Path, node.Span, mapped.Span);
    }
}

// The message is kept as the key of a resource and its arguments, so it is localized in the output
// step instead of freezing the text of the transform, which is cached between the runs.
internal sealed record DiagnosticInfo(string Id, string MessageKey, EquatableArray<string> Args, LocationInfo? Location)
{
    public string GetMessage(CultureInfo culture) =>
        Diagnostics.Format(MessageKey, culture, Args.Values);

    public Diagnostic ToDiagnostic(CultureInfo culture) =>
        Diagnostic.Create(
            Diagnostics.GetDescriptor(Id, culture),
            Location?.ToLocation(),
            GetMessage(culture));
}

// The result of the type transform: either the model to generate or the reasons why nothing was generated.
internal sealed record TypeSpecResult(TypeSpec? Spec, EquatableArray<DiagnosticInfo> Diagnostics)
{
    public static TypeSpecResult FromSpec(TypeSpec spec) => new(spec, EquatableArray<DiagnosticInfo>.Empty);

    public static TypeSpecResult Empty { get; } = new(null, EquatableArray<DiagnosticInfo>.Empty);

    public static TypeSpecResult FromDiagnostic(string id, string messageKey, SyntaxNode node, params string[] args) =>
        new(null, new EquatableArray<DiagnosticInfo>([
            new DiagnosticInfo(id, messageKey, new EquatableArray<string>(args), LocationInfo.Create(node))
        ]));
}
