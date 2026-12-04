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
        // All parts of a partial type take part in the search, so the target attribute,
        // the positional parameters and the members may live in different files.
        var parts = GetParts(syntax, compilation, syntaxInfo);
        var main = parts[0];

        IReadOnlyList<ParameterSyntax>? parameters = null;
        foreach (var part in parts)
        {
            if (part is RecordDeclarationSyntax { ParameterList.Parameters.Count: > 0 } record)
            {
                parameters = record.ParameterList!.Parameters;
                break;
            }
        }

        var unionCases = parts.Select(syntaxInfo.GetUnionCases).FirstOrDefault(cases => cases != null);
        parameters ??= (
                from part in parts
                from ctor in part.Members.OfType<ConstructorDeclarationSyntax>()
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

        var namespaces = main.Ancestors().OfType<NamespaceType>().Reverse().ToArray();
        var namespaceName = string.Join(".", namespaces.Select(ns => ns.Name.ToString()));
        var name = main.Identifier.Text;
        var qualifiedName = namespaceName.Length > 0 ? $"{namespaceName}.{name}" : name;
        var typeParameters = main.TypeParameterList is { } list
            ? list.Parameters.Select(parameter => parameter.Identifier.Text).ToArray()
            : [];

        var isUnion = unionCases != null;
        var receiverName = isUnion ? GetAvailableParameterName("it") : "it";
        var docComments = GetDocComments(parts);
        var typeParameterList = typeParameters.Length == 0 ? string.Empty : $"<{string.Join(", ", typeParameters)}>";
        var target = $"global::{qualifiedName}{typeParameterList}";
        var isReadOnly = parts.Any(part => part.Modifiers.Any(token => token.IsKind(SyntaxKind.ReadOnlyKeyword)));
        var modifier = isReadOnly && compilation is CSharpCompilation { LanguageVersion: >= LanguageVersion.CSharp7_2 }
            ? "this in"
            : "this";

        var accessibility = string.Concat(parts
            .SelectMany(part => part.Modifiers)
            .Where(modifierToken => modifierToken.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.InternalKeyword or SyntaxKind.UnsafeKeyword)
            .Select(modifierToken => modifierToken.Text)
            .Distinct()
            .Select(modifier => modifier + " "));

        var fileUsings = main.SyntaxTree.GetRoot() is CompilationUnitSyntax root
            ? GetUsings(root.Externs, root.Usings)
            : EquatableArray<string>.Empty;

        return new TypeSpec(
            $"{qualifiedName}`{typeParameters.Length}.g",
            target,
            accessibility,
            $"{name}Extensions",
            new EquatableArray<ScopeSpec>(namespaces.Select(ns => new ScopeSpec(ns.Name.ToString(), GetUsings(ns.Externs, ns.Usings))).ToArray()),
            fileUsings,
            new EquatableArray<string>(typeParameters),
            new EquatableArray<string>(parts.SelectMany(part => part.ConstraintClauses).Select(constraint => constraint.ToString()).Distinct().ToArray()),
            compilation.Options.NullableContextOptions != NullableContextOptions.Disable,
            compilation.GetTypeByMetadataName("System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute") != null,
            !isUnion && !syntaxInfo.IsValueType(main),
            modifier,
            receiverName,
            new EquatableArray<ParameterSpec>(BuildParameters().ToArray()),
            isUnion ? GetAvailableParameterName("value") : null,
            new EquatableArray<string>(unionCases?.Parameters.Select(casesParameter => casesParameter.Type?.ToString() ?? string.Empty).ToArray() ?? Array.Empty<string>()));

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
                    $"it.{syntaxInfo.GetMemberName(parts, parameter.Identifier)}",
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
            while (main.TypeParameterList?.Parameters.Any(parameter => parameter.Identifier.ValueText == parameterName) == true)
            {
                parameterName += "_";
            }

            return parameterName;
        }
    }

    private ImmutableDictionary<string, string> GetDocComments(IReadOnlyList<TypeDeclarationSyntax> parts)
    {
        var result = new Dictionary<string, string>();
        foreach (var part in parts)
        {
            foreach (var pair in comments.GetParamsComments(part.DescendantTrivia()))
            {
                result[pair.Key] = pair.Value;
            }
        }

        return result.ToImmutableDictionary();
    }

    private static TypeDeclarationSyntax[] GetParts(TypeDeclarationSyntax syntax, Compilation compilation, ISyntaxInfo syntaxInfo)
    {
        // A union declaration has no symbol, so it always stays a single part.
        if (syntaxInfo.GetUnionCases(syntax) != null || compilation.GetSemanticModel(syntax.SyntaxTree).GetDeclaredSymbol(syntax) is not INamedTypeSymbol symbol)
        {
            return [syntax];
        }

        var parts = symbol.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax())
            .OfType<TypeDeclarationSyntax>()
            .Where(part => part.Identifier.Text == syntax.Identifier.Text)
            .ToArray();

        return parts.Length == 0 || parts.All(part => part != syntax)
            ? [syntax, .. parts]
            : parts;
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
