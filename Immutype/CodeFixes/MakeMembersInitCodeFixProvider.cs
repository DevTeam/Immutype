namespace Immutype.CodeFixes;

using System.Collections.Immutable;
using System.Threading.Tasks;
using Immutype.Core;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

// A class whose members are read-only cannot be copied, because the generated method cannot set
// them. The `init` accessor allows the copy to be created through an object initializer.
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakeMembersInitCodeFixProvider))]
public sealed class MakeMembersInitCodeFixProvider : CodeFixProvider
{
    private const string Title = "Make the members init-only";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } = ImmutableArray.Create(Diagnostics.NoParametersId);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root?.FindNode(context.Span, getInnermostNodeForTie: true) is not { } node)
        {
            return;
        }

        if (node.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } type)
        {
            return;
        }

        var properties = type.Members
            .OfType<PropertyDeclarationSyntax>()
            .Where(CanBeInitOnly)
            .ToArray();

        if (properties.Length == 0)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Title,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNodes(
                    properties,
                    (property, _) => MakeInitOnly(property)))),
                equivalenceKey: Title),
            context.Diagnostics);
    }

    private static bool CanBeInitOnly(PropertyDeclarationSyntax property) =>
        !property.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword))
        && property.Initializer == null
        && property.AccessorList?.Accessors is { Count: 1 } accessors
        && accessors[0].IsKind(SyntaxKind.GetAccessorDeclaration)
        && accessors[0].Body == null
        && accessors[0].ExpressionBody == null;

    private static PropertyDeclarationSyntax MakeInitOnly(PropertyDeclarationSyntax property)
    {
        var accessorList = property.AccessorList!;
        var init = SyntaxFactory.AccessorDeclaration(SyntaxKind.InitAccessorDeclaration)
            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken).WithTrailingTrivia(SyntaxFactory.Space));

        return property.WithAccessorList(accessorList
            .WithAccessors(accessorList.Accessors.Add(init))
            .NormalizeWhitespace()
            .WithTrailingTrivia(property.Identifier.TrailingTrivia));
    }
}
