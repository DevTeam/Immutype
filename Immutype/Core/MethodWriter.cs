namespace Immutype.Core;

using System.Runtime.CompilerServices;

internal sealed class MethodWriter(ICommentsGenerator commentsGenerator) : IMethodWriter
{
    public void Write(
        MethodContext context,
        string name,
        string title,
        string returnValue,
        string? argument = null,
        string? argumentComment = null,
        string? argumentGuardType = null,
        bool guardReceiver = true) =>
        WriteBody(
            context,
            name,
            title,
            code => code.AppendLine($"return {returnValue};"),
            argument,
            argumentComment,
            argumentGuardType,
            guardReceiver);

    public void WriteBody(
        MethodContext context,
        string name,
        string title,
        Action<LineBuilder> body,
        string? argument = null,
        string? argumentComment = null,
        string? argumentGuardType = null,
        bool guardReceiver = true)
    {
        // ReSharper disable once UseDeconstruction
        var extensions = context.Extensions;
        var options = extensions.Spec.Options;
        var code = extensions.Code;
        code.AppendLine();
        commentsGenerator.Write(code, extensions.Spec, title, context.Parameter, argumentComment);
        if (options.Inline)
        {
            const int inlining = (int)MethodImplOptions.AggressiveInlining;
            code.AppendLine($"[global::System.Runtime.CompilerServices.MethodImplAttribute((global::System.Runtime.CompilerServices.MethodImplOptions){inlining})]");
        }

        if (options.Pure)
        {
            code.AppendLine("[global::System.Diagnostics.Contracts.PureAttribute]");
        }

        var arguments = argument == null ? extensions.Receiver : $"{extensions.Receiver}, {argument}";
        code.AppendLine($"public static {extensions.Spec.FullTargetType} {name}{extensions.TypeParameters}({arguments})");
        foreach (var constraint in extensions.Spec.Constraints)
        {
            code.AppendLine($"    {constraint}");
        }

        using (code.Block())
        {
            if (guardReceiver && extensions.GuardReceiver)
            {
                WriteGuard(code, "it", extensions.Spec.FullTargetType);
            }

            if (argumentGuardType != null && options.NullGuard)
            {
                WriteGuard(code, context.ArgumentName, argumentGuardType);
            }

            body(code);
        }
    }

    private static void WriteGuard(LineBuilder code, string name, string type)
    {
        code.AppendLine($"if ({name} == default({type}))");
        using (code.Block())
        {
            code.AppendLine($"throw new global::System.ArgumentNullException({SymbolDisplay.FormatLiteral(name, true)});");
        }

        code.AppendLine();
    }
}
