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

        // The fix is invoked from the IDE or the command line, so its title is localized with the UI
        // culture the user sees the message in.
        var title = Diagnostics.GetString(nameof(Strings.CodeFix_MakeMembersInitOnly_Title), CultureInfo.CurrentUICulture);
        context.RegisterCodeFix(
            CodeAction.Create(
                title,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNodes(
                    properties,
                    (property, _) => MakeInitOnly(property)))),
                equivalenceKey: title),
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
