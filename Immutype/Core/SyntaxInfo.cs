namespace Immutype.Core;

internal sealed class SyntaxInfo : ISyntaxInfo
{
    public bool IsValueType(TypeDeclarationSyntax type) =>
        type is StructDeclarationSyntax
#if !ROSLYN38
            || type.IsKind(SyntaxKind.RecordStructDeclaration)
#endif
        ;

    public ParameterListSyntax? GetUnionCases(TypeDeclarationSyntax type) =>
        // UnionDeclarationSyntax is available only in newer compiler hosts.
        type.Keyword.ValueText == "union"
            ? type.ChildNodes().OfType<ParameterListSyntax>().FirstOrDefault()
            : null;

    public bool HasTargetAttribute(MemberDeclarationSyntax member) =>
        member.AttributeLists
            .SelectMany(list => list.Attributes)
            .Select(attribute => attribute.Name is QualifiedNameSyntax qualified ? qualified.Right : attribute.Name)
            .Any(name => name.ToString() is "Target" or "TargetAttribute");

    public bool HasIgnoreAttribute(ParameterSyntax parameter) =>
        parameter.AttributeLists
            .SelectMany(list => list.Attributes)
            .Select(attribute => attribute.Name is QualifiedNameSyntax qualified ? qualified.Right : attribute.Name)
            .Any(name => name.ToString() is "Ignore" or "IgnoreAttribute");

    private bool HasIgnoreAttribute(MemberDeclarationSyntax member) =>
        member.AttributeLists
            .SelectMany(list => list.Attributes)
            .Select(attribute => attribute.Name is QualifiedNameSyntax qualified ? qualified.Right : attribute.Name)
            .Any(name => name.ToString() is "Ignore" or "IgnoreAttribute");

    public bool IsMemberIgnored(IReadOnlyList<TypeDeclarationSyntax> parts, string memberName, Compilation compilation)
    {
        // A property of a positional record may carry [property: Ignore], which is not visible in
        // the syntax of the parameter, so the symbol attributes are checked as well.
        if (compilation.GetSemanticModel(parts[0].SyntaxTree).GetDeclaredSymbol(parts[0]) is { } symbol)
        {
            var member = symbol.GetMembers(memberName).FirstOrDefault();
            if (member != null && member.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "Ignore" or "IgnoreAttribute"))
            {
                return true;
            }
        }

        foreach (var member in parts.SelectMany(part => part.Members))
        {
            switch (member)
            {
                case PropertyDeclarationSyntax property when property.Identifier.ValueText == memberName && HasIgnoreAttribute(property):
                    return true;

                case FieldDeclarationSyntax field when field.Declaration.Variables.Any(variable => variable.Identifier.ValueText == memberName) && HasIgnoreAttribute(field):
                    return true;
            }
        }

        return false;
    }

    public bool IsAccessible(IEnumerable<SyntaxToken> modifiers) =>
        !modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)
            || modifier.IsKind(SyntaxKind.PrivateKeyword)
            || modifier.IsKind(SyntaxKind.ProtectedKeyword));

    // A setter with a private or protected access modifier is not reachable from the generated
    // extension class, so its member cannot be assigned in a `with` or an object initializer.
    private static bool IsSetterAccessible(SyntaxTokenList modifiers) =>
        !modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword)
            || modifier.IsKind(SyntaxKind.ProtectedKeyword));

    public string GetMemberName(IReadOnlyList<TypeDeclarationSyntax> parts, SyntaxToken parameter, Compilation compilation)
    {
        var name = parameter.ValueText;
        // The symbol finds a member declared in any part, including the implicit property of a
        // positional record parameter, and its name has the exact casing of the declaration.
        // An exact match wins over a case-insensitive one, so parameters and members that differ
        // only by casing, like `Filename` and `FileName`, are not merged.
        if (compilation.GetSemanticModel(parts[0].SyntaxTree).GetDeclaredSymbol(parts[0]) is { } symbol)
        {
            var members = symbol.GetMembers()
                .Where(member => member is IPropertySymbol or IFieldSymbol)
                .ToArray();

            var member = members.FirstOrDefault(member => string.Equals(member.Name, name, StringComparison.Ordinal))
                ?? members.FirstOrDefault(member => string.Equals(member.Name, name, StringComparison.OrdinalIgnoreCase));

            if (member != null)
            {
                return member.Name;
            }
        }

        var syntaxMembers = parts
            .SelectMany(part => part.Members)
            .Where(member => IsAccessible(member.Modifiers))
            .ToArray();

        foreach (var member in syntaxMembers)
        {
            switch (member)
            {
                case PropertyDeclarationSyntax property when property.Identifier.ValueText == name:
                    return property.Identifier.Text;

                case FieldDeclarationSyntax field:
                    foreach (var variable in field.Declaration.Variables.Where(variable => variable.Identifier.ValueText == name))
                    {
                        return variable.Identifier.Text;
                    }

                    break;
            }
        }

        foreach (var member in syntaxMembers)
        {
            switch (member)
            {
                case PropertyDeclarationSyntax property when Matches(property.Identifier, parameter):
                    return property.Identifier.Text;

                case FieldDeclarationSyntax field:
                    foreach (var variable in field.Declaration.Variables.Where(variable => Matches(variable.Identifier, parameter)))
                    {
                        return variable.Identifier.Text;
                    }

                    break;
            }
        }

        return parameter.Text;
    }

    public bool NeedsNullGuard(Compilation compilation, TypeSyntax type) =>
        type switch
        {
            ArrayTypeSyntax => true,
            NullableTypeSyntax or TupleTypeSyntax => false,
            _ => type.ToString() is "string" or "object"
                || compilation.GetTypeByMetadataName(type.ToString())?.IsReferenceType == true
        };

    public CopyStrategy GetCopyStrategy(IReadOnlyList<TypeDeclarationSyntax> parts, bool hasPrimaryConstructor)
    {
        // `with` copies the hidden backing fields of a positional record, so it needs them.
        if (hasPrimaryConstructor && parts[0] is RecordDeclarationSyntax)
        {
            // A `with` expression can assign only a settable member, so a positional parameter
            // redeclared as a get-only property makes the whole type use its constructor instead.
            return IsWithAssignable(parts) ? CopyStrategy.With : CopyStrategy.Constructor;
        }

        // A constructor with parameters is the only way to set a read-only member.
        if (parts.Any(part => part.Members.OfType<ConstructorDeclarationSyntax>().Any(ctor => ctor.ParameterList.Parameters.Count > 0)))
        {
            return CopyStrategy.Constructor;
        }

        // A class without a constructor with parameters is copied through an object initializer,
        // which also sets the `required` and `init` members that a constructor call cannot set.
        return CopyStrategy.Initializer;
    }

    public TargetOptions GetOptions(IReadOnlyList<TypeDeclarationSyntax> parts)
    {
        var attributes =
            from part in parts
            from list in part.AttributeLists
            from attribute in list.Attributes
            let name = attribute.Name is QualifiedNameSyntax qualified ? qualified.Right : attribute.Name
            where name.ToString() is "Target" or "TargetAttribute"
            select attribute;

        var options = TargetOptions.Default;
        foreach (var attribute in attributes)
        {
            if (attribute.ArgumentList?.Arguments is not { Count: > 0 } arguments)
            {
                continue;
            }

            foreach (var argument in arguments)
            {
                var name = argument.NameEquals?.Name.Identifier.ValueText;
                if (name == null)
                {
                    continue;
                }

                var value = GetValue(argument.Expression);
                options = name switch
                {
                    "Collections" => options with { Collections = value },
                    "Defaults" => options with { Defaults = value },
                    "Clear" => options with { Clear = value },
                    "Pure" => options with { Pure = value },
                    "Inline" => options with { Inline = value },
                    "NullGuard" => options with { NullGuard = value },
                    "Setters" => options with { Setters = value },
                    "Builder" => options with { Builder = value },
                    "Prefix" => options with { Prefix = argument.Expression is LiteralExpressionSyntax literal ? literal.Token.ValueText : options.Prefix },
                    _ => options
                };
            }
        }

        return options;
    }

    private static bool GetValue(ExpressionSyntax expression) =>
        expression is not LiteralExpressionSyntax { Token.Value: false };

    private static bool IsWithAssignable(IReadOnlyList<TypeDeclarationSyntax> parts)
    {
        var record = parts.OfType<RecordDeclarationSyntax>()
            .FirstOrDefault(part => part.ParameterList is { Parameters.Count: > 0 });
        if (record?.ParameterList is not { } parameterList)
        {
            return true;
        }

        var properties = parts
            .SelectMany(part => part.Members)
            .OfType<PropertyDeclarationSyntax>()
            .ToArray();

        foreach (var parameter in parameterList.Parameters)
        {
            // A positional parameter gets an init-only property unless it is redeclared.
            var name = parameter.Identifier.ValueText;
            var property = properties.FirstOrDefault(property => property.Identifier.ValueText == name);
            if (property != null && !IsAssignable(property))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAssignable(PropertyDeclarationSyntax property) =>
        property.AccessorList?.Accessors.Any(accessor =>
            (accessor.Keyword.IsKind(SyntaxKind.SetKeyword) || accessor.Keyword.IsKind(SyntaxKind.InitKeyword))
            && IsSetterAccessible(accessor.Modifiers)) == true;

    private static bool Matches(SyntaxToken member, SyntaxToken parameter) =>
        member.ValueText.Equals(parameter.ValueText, StringComparison.OrdinalIgnoreCase);
}
