namespace Immutype.CodeFixes;

using System.Collections.Immutable;
using System.Threading.Tasks;
using Immutype.Core;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

// A constructor parameter without a member of the same name is reported, because the generated
// method reads the member, and the attribute makes the intent explicit.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(IgnoreParameterCodeFixProvider))]
public sealed class IgnoreParameterCodeFixProvider : CodeFixProvider
{
    private const string Title = "Mark the parameter with [Immutype.Ignore]";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(Diagnostics.ParameterWithoutMemberId);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root?.FindNode(context.Span, getInnermostNodeForTie: true) is not { } node)
        {
            return;
        }

        if (node.FirstAncestorOrSelf<ParameterSyntax>() is not { } parameter)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Title,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(
                    parameter,
                    parameter.WithAttributeLists(parameter.AttributeLists.Add(CreateIgnoreAttributeList()))))),
                equivalenceKey: Title),
            context.Diagnostics);
    }

    private static AttributeListSyntax CreateIgnoreAttributeList()
    {
        var attribute = SyntaxFactory.Attribute(SyntaxFactory.ParseName("global::Immutype.IgnoreAttribute").WithLeadingTrivia(SyntaxFactory.Space));
        return SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(attribute));
    }
}
