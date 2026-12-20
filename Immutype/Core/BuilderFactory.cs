namespace Immutype.Core;

// The builder accumulates several changes and creates one copy on Build, so a chain of With methods
// does not create an intermediate instance for every step.
internal sealed class BuilderFactory
{
    public void Build(LineBuilder code, TypeSpec spec)
    {
        if (!spec.Options.Builder || spec.UnionValueName != null)
        {
            return;
        }

        var parameters = spec.Parameters.Values.Where(parameter => !parameter.IsIgnored).ToArray();
        if (parameters.Length == 0)
        {
            return;
        }

        var builderName = $"{spec.ExtensionClassName.Substring(0, spec.ExtensionClassName.Length - "Extensions".Length)}Builder";
        var target = spec.FullTargetType;
        var options = spec.Options;
        var isWith = spec.CopyStrategy == CopyStrategy.With;

        code.AppendLine();
        code.AppendLine($"public static {builderName}{spec.TypeParametersList} ToBuilder{spec.TypeParametersList}({spec.ReceiverModifier} {target} {spec.ReceiverName})");
        foreach (var constraint in spec.Constraints)
        {
            code.AppendLine($"    {constraint}");
        }

        using (code.Block())
        {
            if (spec.GuardReceiver && options.NullGuard)
            {
                code.AppendLine($"if ({spec.ReceiverName} == default({target}))");
                using (code.Block())
                {
                    code.AppendLine($"throw new global::System.ArgumentNullException(\"{spec.ReceiverName}\");");
                }

                code.AppendLine();
            }

            code.AppendLine($"return new {builderName}{spec.TypeParametersList}({spec.ReceiverName});");
        }

        code.AppendLine();
        code.AppendLine($"{spec.Accessibility}sealed class {builderName}{spec.TypeParametersList}");
        foreach (var constraint in spec.Constraints)
        {
            code.AppendLine($"    {constraint}");
        }

        using (code.Block())
        {
            if (isWith)
            {
                code.AppendLine($"private readonly {target} __source;");
            }

            foreach (var parameter in spec.Parameters.Values.Where(parameter => parameter.IsIgnored))
            {
                code.AppendLine($"private readonly {parameter.Type} __ignored{parameter.Index};");
            }

            foreach (var parameter in parameters)
            {
                code.AppendLine($"public {parameter.Type} {parameter.MemberName} {{ get; set; }}");
            }

            code.AppendLine();
            code.AppendLine($"public {builderName}({target} source)");
            using (code.Block())
            {
                if (isWith)
                {
                    code.AppendLine("__source = source;");
                }

                foreach (var parameter in spec.Parameters.Values)
                {
                    if (parameter.IsIgnored)
                    {
                        code.AppendLine($"__ignored{parameter.Index} = source.{parameter.MemberName};");
                    }
                    else
                    {
                        code.AppendLine($"{parameter.MemberName} = source.{parameter.MemberName};");
                    }
                }
            }

            code.AppendLine();
            code.AppendLine($"public {target} Build()");
            using (code.Block())
            {
                code.AppendLine($"return {CreateBuild(spec, parameters)};");
            }
        }
    }

    private static string CreateBuild(TypeSpec spec, ParameterSpec[] parameters) =>
        spec.CopyStrategy switch
        {
            CopyStrategy.With => $"__source with {{ {string.Join(", ", parameters.Select(parameter => $"{parameter.MemberName} = {parameter.MemberName}"))} }}",
            CopyStrategy.Initializer => $"new {spec.FullTargetType} {{ {string.Join(", ", spec.Parameters.Values.Where(parameter => parameter.IsIgnored).Select(parameter => $"{parameter.MemberName} = __ignored{parameter.Index}").Concat(parameters.Select(parameter => $"{parameter.MemberName} = {parameter.MemberName}")))} }}",
            _ => $"new {spec.FullTargetType}({string.Join(", ", spec.Parameters.Values.Select(parameter => parameter.IsIgnored ? $"__ignored{parameter.Index}" : parameter.MemberName))})"
        };
}
