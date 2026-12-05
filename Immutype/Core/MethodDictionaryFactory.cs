namespace Immutype.Core;

// The dictionary operations work with key/value pairs, so a caller writes AddItems(("math", 5))
// instead of building a whole dictionary.
internal sealed class MethodDictionaryFactory(IMethodWriter writer) : IMethodFactory
{
    public void Build(MethodContext context)
    {
        if (context.Dictionary is not { } dictionary || !context.Extensions.Spec.Options.Collections)
        {
            return;
        }

        var name = context.Name;
        var argumentName = context.ArgumentName;
        var pairsType = dictionary.PairsType;
        var current = dictionary.OrEmpty(context.MemberAccess, context.Parameter.IsNullable);
        var local = $"var __items = new global::System.Collections.Generic.Dictionary<{dictionary.KeyType}, {dictionary.ValueType}>({current});";
        var copy = context.CreateCopy(dictionary.Target("__items"));

        // A dictionary has unique keys, so a pair with an existing key replaces its value.
        writer.WriteBody(context, $"With{name}", $"Set <c>{name}</c>.", code =>
        {
            code.AppendLine($"var __items = new global::System.Collections.Generic.Dictionary<{dictionary.KeyType}, {dictionary.ValueType}>();");
            WritePairs(code, argumentName);
            code.AppendLine();
            code.AppendLine($"return {context.CreateCopy(dictionary.Target("__items"))};");
        }, $"params {pairsType} {argumentName}",
            $"<c>{name}</c> pairs to be set into the copy of the instance.", pairsType);

        writer.WriteBody(context, $"Add{name}", $"Add <c>{name}</c>.", code =>
        {
            code.AppendLine(local);
            WritePairs(code, argumentName);
            code.AppendLine();
            code.AppendLine($"return {context.CreateCopy(dictionary.Target("__items"))};");
        }, $"params {pairsType} {argumentName}",
            $"<c>{name}</c> pairs to be added to the copy of the instance.", pairsType);

        writer.WriteBody(context, $"Remove{name}Keys", $"Remove keys from <c>{name}</c>.", code =>
        {
            code.AppendLine(local);
            code.AppendLine($"foreach (var __key in {argumentName})");
            using (code.Block())
            {
                code.AppendLine("__items.Remove(__key);");
            }

            code.AppendLine();
            code.AppendLine($"return {copy};");
        }, $"params {dictionary.KeyType}[] {argumentName}",
            $"The keys of <c>{name}</c> to be removed from the instance copy.");

        if (context.Extensions.Spec.Options.Clear)
        {
            writer.Write(context, $"Clear{name}", $"Clear <c>{name}</c>.",
                context.CreateCopy(dictionary.Target($"new global::System.Collections.Generic.Dictionary<{dictionary.KeyType}, {dictionary.ValueType}>()")),
                guardReceiver: false);
        }
    }

    private static void WritePairs(LineBuilder code, string argumentName)
    {
        code.AppendLine($"foreach (var __pair in {argumentName})");
        using (code.Block())
        {
            code.AppendLine("__items[__pair.Key] = __pair.Value;");
        }
    }
}
