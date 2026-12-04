// ReSharper disable ClassNeverInstantiated.Global
namespace Immutype.Core;

#if ROSLYN38
using NamespaceType = NamespaceDeclarationSyntax;
#else
using NamespaceType = BaseNamespaceDeclarationSyntax;
#endif

internal sealed class TypeSpecFactory(
    ISyntaxInfo syntaxInfo,
    IComments comments,
    IDataContainerFactory dataContainerFactory) : ITypeSpecFactory
{
    public TypeSpec? Create(TypeDeclarationSyntax syntax, Compilation compilation)
    {
        IReadOnlyList<ParameterSyntax>? parameters = null;
        if (syntax is RecordDeclarationSyntax recordDeclarationSyntax && recordDeclarationSyntax.ParameterList?.Parameters.Count != 0)
        {
            parameters = recordDeclarationSyntax.ParameterList?.Parameters;
        }

        var unionCases = syntaxInfo.GetUnionCases(syntax);
        parameters ??= (
                from ctor in syntax.Members.OfType<ConstructorDeclarationSyntax>()
                where ctor.ParameterList.Parameters.Count > 0 && ctor.Modifiers.Any(i => i.IsKind(SyntaxKind.PublicKeyword) || i.IsKind(SyntaxKind.InternalKeyword)) || !ctor.Modifiers.Any()
                let weight = ctor.ParameterList.Parameters.Count + (syntaxInfo.HasTargetAttribute(ctor) ? 0xffff : 0)
                orderby weight descending
                select ctor)
            .FirstOrDefault()
            ?.ParameterList
            .Parameters;

        if (parameters == null && unionCases == null)
        {
            return null;
        }

        var namespaces = syntax.Ancestors().OfType<NamespaceType>().Reverse().ToArray();
        var namespaceName = string.Join(".", namespaces.Select(ns => ns.Name.ToString()));
        var name = syntax.Identifier.Text;
        var qualifiedName = namespaceName.Length > 0 ? $"{namespaceName}.{name}" : name;
        var typeParameters = syntax.TypeParameterList is { } list
            ? list.Parameters.Select(parameter => parameter.Identifier.Text).ToArray()
            : [];

        var isUnion = unionCases != null;
        var receiverName = isUnion ? GetAvailableParameterName("it") : "it";
        var docComments = comments.GetParamsComments(syntax.DescendantTrivia());
        var typeParameterList = typeParameters.Length == 0 ? string.Empty : $"<{string.Join(", ", typeParameters)}>";
        var target = $"global::{qualifiedName}{typeParameterList}";
        var isReadOnly = syntax.Modifiers.Any(token => token.IsKind(SyntaxKind.ReadOnlyKeyword));
        var modifier = isReadOnly && compilation is CSharpCompilation { LanguageVersion: >= LanguageVersion.CSharp7_2 }
            ? "this in"
            : "this";

        var accessibility = string.Concat(syntax.Modifiers
            .Where(modifierToken => modifierToken.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.InternalKeyword or SyntaxKind.UnsafeKeyword)
            .Select(modifierToken => modifierToken.Text + " "));

        var fileUsings = syntax.SyntaxTree.GetRoot() is CompilationUnitSyntax root
            ? GetUsings(root.Externs, root.Usings)
            : EquatableArray<string>.Empty;

        return new TypeSpec(
            $"{qualifiedName}.g",
            target,
            accessibility,
            $"{name}Extensions",
            new EquatableArray<ScopeSpec>(namespaces.Select(ns => new ScopeSpec(ns.Name.ToString(), GetUsings(ns.Externs, ns.Usings))).ToArray()),
            fileUsings,
            new EquatableArray<string>(typeParameters),
            new EquatableArray<string>(syntax.ConstraintClauses.Select(constraint => constraint.ToString()).ToArray()),
            compilation.Options.NullableContextOptions != NullableContextOptions.Disable,
            compilation.GetTypeByMetadataName("System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute") != null,
            !isUnion && !syntaxInfo.IsValueType(syntax),
            modifier,
            receiverName,
            new EquatableArray<ParameterSpec>(BuildParameters().ToArray()),
            isUnion ? GetAvailableParameterName("value") : null,
            new EquatableArray<string>(unionCases?.Parameters.Select(casesParameter => casesParameter.Type?.ToString() ?? string.Empty).ToArray() ?? []));

        ParameterSpec[] BuildParameters()
        {
            if (unionCases != null)
            {
                return [];
            }

            var result = new List<ParameterSpec>(parameters!.Count);
            foreach (var parameter in parameters)
            {
                if (parameter.Type is not { } type)
                {
                    continue;
                }

                var parameterName = parameter.Identifier.ValueText;
                result.Add(new ParameterSpec(
                    parameter.Identifier.Text,
                    type.ToString(),
                    parameter.Default?.Value.ToString(),
                    $"it.{syntaxInfo.GetMemberName(syntax, parameter.Identifier)}",
                    syntaxInfo.NeedsNullGuard(compilation, type) ? type.ToString() : null,
                    dataContainerFactory.GetCollection(type),
                    type is NullableTypeSyntax,
                    string.Join(" ", parameter.AttributeLists),
                    new EquatableArray<string>(GetComments(parameter).ToArray()),
                    docComments.TryGetValue(parameterName, out var docComment) ? docComment : null));
            }

            return result.ToArray();
        }

        string GetAvailableParameterName(string parameterName)
        {
            while (syntax.TypeParameterList?.Parameters.Any(parameter => parameter.Identifier.ValueText == parameterName) == true)
            {
                parameterName += "_";
            }

            return parameterName;
        }
    }

    private static IEnumerable<string> GetComments(ParameterSyntax parameter) =>
        from trivia in parameter.GetLeadingTrivia()
        where trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
        let comment = trivia.ToString()
        where comment.StartsWith("//") && !comment.StartsWith("///")
        let text = comment.Substring(2).Trim()
        where text.Length > 0
        select text;

    private static EquatableArray<string> GetUsings(SyntaxList<ExternAliasDirectiveSyntax> externs, SyntaxList<UsingDirectiveSyntax> usings) =>
        new([
            .. externs.Select(alias => alias.ToString()),
            .. usings.Where(directive => directive.GetFirstToken().IsKind(SyntaxKind.UsingKeyword)).Select(directive => directive.ToString())
        ]);
}
