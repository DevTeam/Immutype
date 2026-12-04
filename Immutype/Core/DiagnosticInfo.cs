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

internal sealed record DiagnosticInfo(string Id, string Message, LocationInfo? Location)
{
    public Diagnostic ToDiagnostic() =>
        Diagnostic.Create(Diagnostics.GetDescriptor(Id), Location?.ToLocation(), Message);
}

// The result of the type transform: either the model to generate or the reasons why nothing was generated.
internal sealed record TypeSpecResult(TypeSpec? Spec, EquatableArray<DiagnosticInfo> Diagnostics)
{
    public static TypeSpecResult FromSpec(TypeSpec spec) => new(spec, EquatableArray<DiagnosticInfo>.Empty);

    public static TypeSpecResult Empty { get; } = new(null, EquatableArray<DiagnosticInfo>.Empty);

    public static TypeSpecResult FromDiagnostic(string id, string message, SyntaxNode node) =>
        new(null, new EquatableArray<DiagnosticInfo>([new DiagnosticInfo(id, message, LocationInfo.Create(node))]));
}
