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
    public TypeSpecResult Create(TypeDeclarationSyntax syntax, Compilation compilation)
    {
        // All parts of a partial type take part in the search, so the target attribute,
        // the positional parameters and the members may live in different files.
        var parts = GetParts(syntax, compilation, syntaxInfo);
        var main = parts[0];
        var diagnostics = new List<DiagnosticInfo>();

        // The filter sees only the syntax of the attribute, so a type with an attribute named
        // Target from another namespace reaches the transform. Such a type is not marked by
        // Immutype, so nothing is generated for it and no diagnostic is reported.
        if (!parts.Any(part => syntaxInfo.HasTargetAttribute(part, compilation)))
        {
            return TypeSpecResult.Empty;
        }

        var unionCases = parts.Select(syntaxInfo.GetUnionCases).FirstOrDefault(cases => cases != null);

        IReadOnlyList<ParameterSyntax>? parameters = null;
        var hasPrimaryConstructor = false;
        if (unionCases == null)
        {
            foreach (var part in parts)
            {
                if (part is RecordDeclarationSyntax { ParameterList.Parameters.Count: > 0 } record)
                {
                    parameters = record.ParameterList!.Parameters;
                    hasPrimaryConstructor = true;
                    break;
                }
            }

            parameters ??= (
                    from part in parts
                    from ctor in part.Members.OfType<ConstructorDeclarationSyntax>()
                    where ctor.ParameterList.Parameters.Count > 0 && ctor.Modifiers.Any(i => i.IsKind(SyntaxKind.PublicKeyword) || i.IsKind(SyntaxKind.InternalKeyword)) || !ctor.Modifiers.Any()
                    let weight = ctor.ParameterList.Parameters.Count + (syntaxInfo.HasTargetAttribute(ctor, compilation) ? 0xffff : 0)
                    orderby weight descending
                    select ctor)
                .FirstOrDefault()
                ?.ParameterList
                .Parameters;
        }

        var copyStrategy = unionCases != null
            ? CopyStrategy.Constructor
            : syntaxInfo.GetCopyStrategy(parts, hasPrimaryConstructor);

        // A class without any constructor is copied through an object initializer, so its settable
        // members, including the `required` and `init` ones, become the parameters of the methods.
        var setters = syntaxInfo.GetOptions(parts, compilation).Setters;
        var properties = parameters == null && unionCases == null && copyStrategy == CopyStrategy.Initializer
            ? GetInitializerProperties(parts, setters).ToArray()
            : null;

        if (parameters == null && unionCases == null && properties is not { Length: > 0 })
        {
            // A type without any state, like an empty record, has nothing to copy, so nothing is reported.
            if (!parts.Any(part => part.Members.Count > 0))
            {
                return TypeSpecResult.Empty;
            }

            return TypeSpecResult.FromDiagnostic(
                Diagnostics.NoParametersId,
                nameof(Strings.Warning_NoSuitableConstructor),
                main,
                main.Identifier.Text);
        }

        var namespaces = main.Ancestors().OfType<NamespaceType>().Reverse().ToArray();
        var namespaceName = string.Join(".", namespaces.Select(ns => ns.Name.ToString()));
        var name = main.Identifier.Text;

        // A nested type is addressed by the chain of its containing types, and the extension class
        // name merges the names of that chain, because extension methods are found only in a
        // top-level static class.
        var containingTypes = main.Ancestors().OfType<TypeDeclarationSyntax>().Reverse().ToArray();
        var chain = containingTypes.Append(main).ToArray();
        var qualifiedName = string.Join(".", chain.Select(GetTypeName));
        if (namespaceName.Length > 0)
        {
            qualifiedName = $"{namespaceName}.{qualifiedName}";
        }

        var typeParameters = chain
            .SelectMany(part => part.TypeParameterList?.Parameters.Select(parameter => parameter.Identifier.Text) ?? [])
            .ToArray();

        var isUnion = unionCases != null;
        var receiverName = isUnion ? GetAvailableParameterName("it") : "it";
        var docComments = GetDocComments(parts);
        var target = $"global::{qualifiedName}";
        var isReadOnly = parts.Any(part => part.Modifiers.Any(token => token.IsKind(SyntaxKind.ReadOnlyKeyword)));
        var modifier = isReadOnly && compilation is CSharpCompilation { LanguageVersion: >= LanguageVersion.CSharp7_2 }
            ? "this in"
            : "this";

        var accessibility = string.Concat(parts
            .SelectMany(part => part.Modifiers)
            .Where(modifierToken => modifierToken.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.InternalKeyword or SyntaxKind.UnsafeKeyword)
            .Select(modifierToken => modifierToken.Text)
            .Distinct()
            .Select(keyword => keyword + " "));

        var fileUsings = main.SyntaxTree.GetRoot() is CompilationUnitSyntax root
            ? GetUsings(root.Externs, root.Usings)
            : EquatableArray<string>.Empty;

        var spec = new TypeSpec(
            $"{GetHintName(chain, namespaceName)}`{typeParameters.Length}.g",
            target,
            accessibility,
            $"{string.Concat(chain.Select(part => part.Identifier.Text))}Extensions",
            new EquatableArray<ScopeSpec>(namespaces.Select(ns => new ScopeSpec(ns.Name.ToString(), GetUsings(ns.Externs, ns.Usings))).ToArray()),
            fileUsings,
            new EquatableArray<string>(typeParameters),
            new EquatableArray<string>(chain.SelectMany(part => part.ConstraintClauses).Select(constraint => constraint.ToString()).Distinct().ToArray()),
            compilation.Options.NullableContextOptions != NullableContextOptions.Disable,
            compilation.GetTypeByMetadataName("System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute") != null,
            !isUnion && !syntaxInfo.IsValueType(main),
            modifier,
            receiverName,
            new EquatableArray<ParameterSpec>(BuildParameters().ToArray()),
            isUnion ? GetAvailableParameterName("value") : null,
            new EquatableArray<string>(unionCases?.Parameters.Select(casesParameter => casesParameter.Type?.ToString() ?? string.Empty).ToArray() ?? Array.Empty<string>()),
            syntaxInfo.GetOptions(parts, compilation),
            copyStrategy);

        return new TypeSpecResult(spec, new EquatableArray<DiagnosticInfo>(diagnostics.ToArray()));

        ParameterSpec[] BuildParameters()
        {
            if (unionCases != null)
            {
                return [];
            }

            if (properties != null)
            {
                return BuildPropertyParameters(properties, parts, compilation, docComments, diagnostics, name);
            }

            var result = new List<ParameterSpec>(parameters!.Count);
            foreach (var parameter in parameters)
            {
                if (parameter.Type is not { } type)
                {
                    continue;
                }

                var parameterName = parameter.Identifier.ValueText;
                var isIgnored = syntaxInfo.HasIgnoreAttribute(parameter, compilation)
                                || syntaxInfo.IsMemberIgnored(parts, syntaxInfo.GetMemberName(parts, parameter.Identifier, compilation), compilation);
                var memberName = syntaxInfo.GetMemberName(parts, parameter.Identifier, compilation);
                if (!isIgnored && memberName == parameter.Identifier.Text && !HasMember(parts, parameterName))
                {
                    diagnostics.Add(new DiagnosticInfo(
                        Diagnostics.ParameterWithoutMemberId,
                        nameof(Strings.Warning_ParameterWithoutMember),
                        new EquatableArray<string>([parameterName, name]),
                        LocationInfo.Create(parameter)));
                }

                var typeSymbol = compilation.GetSemanticModel(type.SyntaxTree).GetTypeInfo(type).Type;
                result.Add(new ParameterSpec(
                    parameter.Identifier.Text,
                    type.ToString(),
                    parameter.Default?.Value.ToString(),
                    $"it.{memberName}",
                    syntaxInfo.NeedsNullGuard(compilation, type) ? type.ToString() : null,
                    dataContainerFactory.GetCollection(type, typeSymbol),
                    type is NullableTypeSyntax,
                    string.Join(" ", parameter.AttributeLists),
                    CombineComments(parameter, FindMember(parts, memberName)),
                    docComments.TryGetValue(parameterName, out var docComment) ? docComment : null,
                    isIgnored)
                {
                    Index = result.Count,
                    Dictionary = dataContainerFactory.GetDictionary(typeSymbol)
                });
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

    // The filter selects every type the user marked, including a nested one: the extension class of
    // a nested type is generated in its namespace with the names of the containing types.
    public static TypeSpecResult? CheckAccepted(TypeDeclarationSyntax syntax, ISyntaxInfo syntaxInfo, Compilation compilation)
    {
        // The syntax filter selects every type with an attribute named Target, so a type with an
        // attribute from another namespace is checked here and gets neither methods nor warnings.
        if (!syntaxInfo.HasTargetAttribute(syntax, compilation))
        {
            return TypeSpecResult.Empty;
        }

        if (!syntaxInfo.IsAccessible(syntax.Modifiers))
        {
            return TypeSpecResult.FromDiagnostic(
                Diagnostics.InaccessibleTypeIgnoredId,
                nameof(Strings.Warning_InaccessibleTypeIgnored),
                syntax,
                syntax.Identifier.Text);
        }

        return null;
    }

    private static string GetTypeName(TypeDeclarationSyntax type) =>
        type.TypeParameterList is { Parameters.Count: > 0 } list
            ? $"{type.Identifier.Text}<{string.Join(", ", list.Parameters.Select(parameter => parameter.Identifier.Text))}>"
            : type.Identifier.Text;

    // The hint name is unique, so it repeats the chain of containing types.
    private static string GetHintName(IEnumerable<TypeDeclarationSyntax> chain, string namespaceName)
    {
        var name = string.Join(".", chain.Select(type => type.Identifier.Text));
        return namespaceName.Length > 0 ? $"{namespaceName}.{name}" : name;
    }

    private static bool HasMember(IReadOnlyList<TypeDeclarationSyntax> parts, string name) =>
        parts
            .SelectMany(part => part.Members)
            .Select(member => member switch
            {
                PropertyDeclarationSyntax property => property.Identifier.ValueText,
                FieldDeclarationSyntax field => field.Declaration.Variables.FirstOrDefault()?.Identifier.ValueText,
                _ => null
            })
            .Any(memberName => string.Equals(memberName, name, StringComparison.OrdinalIgnoreCase))
        // A positional record parameter becomes a property that is not written in the declaration.
        || parts
            .Any(part => part is RecordDeclarationSyntax { ParameterList: { } recordParameters }
                && recordParameters.Parameters.Any(parameter => string.Equals(parameter.Identifier.ValueText, name, StringComparison.OrdinalIgnoreCase)));

    private ImmutableDictionary<string, string> GetDocComments(IReadOnlyList<TypeDeclarationSyntax> parts)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in parts)
        {
            foreach (var pair in comments.GetParamsComments(part))
            {
                result[pair.Key] = pair.Value;
            }

            // A constructor or a member may carry the <param> documentation as well.
            foreach (var member in part.Members)
            {
                foreach (var pair in comments.GetParamsComments(member))
                {
                    result[pair.Key] = pair.Value;
                }
            }
        }

        return result.ToImmutableDictionary(StringComparer.Ordinal);
    }

    // The comments of a constructor parameter and of the member it initializes both describe the
    // generated methods, so they are joined without repeats.
    private EquatableArray<string> CombineComments(ParameterSyntax parameter, MemberDeclarationSyntax? member)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var comment in member == null
                     ? comments.GetComments(parameter)
                     : comments.GetComments(parameter).Concat(comments.GetComments(member)))
        {
            if (seen.Add(comment))
            {
                result.Add(comment);
            }
        }

        return new EquatableArray<string>(result.ToArray());
    }

    private static MemberDeclarationSyntax? FindMember(IReadOnlyList<TypeDeclarationSyntax> parts, string memberName)
    {
        foreach (var part in parts)
        {
            foreach (var member in part.Members)
            {
                switch (member)
                {
                    case PropertyDeclarationSyntax property
                        when string.Equals(property.Identifier.ValueText, memberName, StringComparison.OrdinalIgnoreCase):
                        return property;

                    case FieldDeclarationSyntax field
                        when field.Declaration.Variables.Any(variable => string.Equals(variable.Identifier.ValueText, memberName, StringComparison.OrdinalIgnoreCase)):
                        return field;
                }
            }
        }

        return null;
    }

    private static TypeDeclarationSyntax[] GetParts(TypeDeclarationSyntax syntax, Compilation compilation, ISyntaxInfo syntaxInfo)
    {
        // A union declaration has no symbol, so it always stays a single part.
        if (syntaxInfo.GetUnionCases(syntax) != null || compilation.GetSemanticModel(syntax.SyntaxTree).GetDeclaredSymbol(syntax) is not { } symbol)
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

    private static IEnumerable<PropertyDeclarationSyntax> GetInitializerProperties(
        IReadOnlyList<TypeDeclarationSyntax> parts,
        bool setters) =>
        from part in parts
        from property in part.Members.OfType<PropertyDeclarationSyntax>()
        where !property.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword))
        where property.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.RequiredKeyword))
              || property.AccessorList?.Accessors.Any(accessor => accessor.Keyword.IsKind(SyntaxKind.InitKeyword)
                  || setters && accessor.Keyword.IsKind(SyntaxKind.SetKeyword)) == true
        select property;

    private ParameterSpec[] BuildPropertyParameters(
        IReadOnlyList<PropertyDeclarationSyntax> properties,
        IReadOnlyList<TypeDeclarationSyntax> parts,
        Compilation compilation,
        ImmutableDictionary<string, string> docComments,
        ICollection<DiagnosticInfo> diagnostics,
        string name)
    {
        var result = new List<ParameterSpec>(properties.Count);
        foreach (var property in properties)
        {
            if (property.Type is not { } type)
            {
                continue;
            }

            var propertyName = property.Identifier.ValueText;
            if (docComments.TryGetValue(propertyName, out var docComment) == false)
            {
                docComment = null;
            }

            var typeSymbol = compilation.GetSemanticModel(type.SyntaxTree).GetTypeInfo(type).Type;
            result.Add(new ParameterSpec(
                ToParameterName(propertyName),
                type.ToString(),
                property.Initializer?.Value.ToString(),
                $"it.{propertyName}",
                syntaxInfo.NeedsNullGuard(compilation, type) ? type.ToString() : null,
                dataContainerFactory.GetCollection(type, typeSymbol),
                type is NullableTypeSyntax,
                string.Join(" ", property.AttributeLists),
                new EquatableArray<string>(comments.GetComments(property).ToArray()),
                docComment,
                syntaxInfo.IsMemberIgnored(parts, propertyName, compilation))
            {
                Index = result.Count,
                Dictionary = dataContainerFactory.GetDictionary(typeSymbol)
            });
        }

        if (result.All(parameter => parameter.IsIgnored))
        {
            diagnostics.Add(new DiagnosticInfo(
                Diagnostics.NoParametersId,
                nameof(Strings.Warning_NoSettableMember),
                new EquatableArray<string>([name]),
                LocationInfo.Create(properties[0])));
        }

        return result.ToArray();
    }

    private static string ToParameterName(string memberName) =>
        memberName.Length == 0 ? memberName : char.ToLowerInvariant(memberName[0]) + memberName.Substring(1);

    private static EquatableArray<string> GetUsings(SyntaxList<ExternAliasDirectiveSyntax> externs, SyntaxList<UsingDirectiveSyntax> usings) =>
        new([
            .. externs.Select(alias => alias.ToString()),
            .. usings.Where(directive => directive.GetFirstToken().IsKind(SyntaxKind.UsingKeyword)).Select(directive => directive.ToString())
        ]);
}
