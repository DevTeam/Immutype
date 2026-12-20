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
        var pairsSequenceType = dictionary.PairsSequenceType;
        var isSorted = dictionary.IsSorted;
        // The comparers of the original sorted dictionary are taken from the local, so the member
        // is read once per operation.
        var current = dictionary.OrEmpty(isSorted ? "__source" : context.MemberAccess, context.Parameter.IsNullable);
        var local = isSorted
            ? $"var __items = new global::System.Collections.Generic.SortedDictionary<{dictionary.KeyType}, {dictionary.ValueType}>({current}, {dictionary.KeyComparer("__source")});"
            : $"var __items = new global::System.Collections.Generic.Dictionary<{dictionary.KeyType}, {dictionary.ValueType}>({current});";
        var copy = context.CreateCopy(isSorted
            ? dictionary.Target("__items", "__source")
            : dictionary.Target("__items"));

        // A dictionary has unique keys, so a pair with an existing key replaces its value.
        WritePairsMethod("With", pairsType);
        WritePairsMethod("With", pairsSequenceType);

        WritePairsMethod("Add", pairsType);
        WritePairsMethod("Add", pairsSequenceType);

        // The pair with a missing key has no current value to pass to the function, so the method
        // follows the indexer of a dictionary and throws KeyNotFoundException.
        var updateType = $"global::System.Func<{dictionary.ValueType}, {dictionary.ValueType}>";
        writer.WriteBody(context, $"Update{name}", $"Update a value of <c>{name}</c>.", code =>
        {
            if (context.Extensions.Spec.Options.NullGuard)
            {
                code.AppendLine($"if (__value == default({updateType}))");
                using (code.Block())
                {
                    code.AppendLine("throw new global::System.ArgumentNullException(\"__value\");");
                }

                code.AppendLine();
            }

            AppendSource(code);
            code.AppendLine(local);
            code.AppendLine("__items[__key] = __value(__items[__key]);");
            code.AppendLine();
            code.AppendLine($"return {copy};");
        }, $"{dictionary.KeyType} __key, {updateType} __value",
            $"The key of a <c>{name}</c> pair whose value is updated by <c>__value</c>.");

        WriteRemoveKeys(paramsKeys: true);
        WriteRemoveKeys(paramsKeys: false);

        if (context.Extensions.Spec.Options.Clear)
        {
            if (isSorted)
            {
                writer.WriteBody(context, $"Clear{name}", $"Clear <c>{name}</c>.", code =>
                {
                    AppendSource(code);
                    code.AppendLine($"return {context.CreateCopy(dictionary.Target($"global::System.Linq.Enumerable.Empty<{dictionary.PairType}>()", "__source"))};");
                }, guardReceiver: false);
            }
            else
            {
                writer.Write(context, $"Clear{name}", $"Clear <c>{name}</c>.",
                    context.CreateCopy(dictionary.Target($"new global::System.Collections.Generic.Dictionary<{dictionary.KeyType}, {dictionary.ValueType}>()")),
                    guardReceiver: false);
            }
        }

        return;

        void AppendSource(LineBuilder code)
        {
            if (isSorted)
            {
                code.AppendLine($"var __source = {context.MemberAccess};");
            }
        }

        void WritePairsMethod(string prefix, string argumentType)
        {
            var isParams = argumentType == pairsType;
            writer.WriteBody(context, $"{prefix}{name}", $"{(prefix == "With" ? "Set" : "Add")} <c>{name}</c>.", code =>
            {
                AppendSource(code);
                code.AppendLine(prefix == "With"
                    ? (isSorted
                        ? $"var __items = new global::System.Collections.Generic.SortedDictionary<{dictionary.KeyType}, {dictionary.ValueType}>({dictionary.KeyComparer("__source")});"
                        : $"var __items = new global::System.Collections.Generic.Dictionary<{dictionary.KeyType}, {dictionary.ValueType}>();")
                    : local);
                WritePairs(code, argumentName);
                code.AppendLine();
                code.AppendLine($"return {context.CreateCopy(isSorted ? dictionary.Target("__items", "__source") : dictionary.Target("__items"))};");
            }, $"{(isParams ? "params " : string.Empty)}{argumentType} {argumentName}",
                $"<c>{name}</c> pairs to be {(prefix == "With" ? "set" : "added")} into the copy of the instance.",
                argumentType);
        }

        void WriteRemoveKeys(bool paramsKeys)
        {
            var argumentType = paramsKeys
                ? $"params {dictionary.KeyType}[]"
                : $"global::System.Collections.Generic.IEnumerable<{dictionary.KeyType}>";
            writer.WriteBody(context, $"Remove{name}Keys", $"Remove keys from <c>{name}</c>.", code =>
            {
                AppendSource(code);
                code.AppendLine(local);
                code.AppendLine($"foreach (var __key in {argumentName})");
                using (code.Block())
                {
                    code.AppendLine("__items.Remove(__key);");
                }

                code.AppendLine();
                code.AppendLine($"return {copy};");
            }, $"{argumentType} {argumentName}",
                $"The keys of <c>{name}</c> to be removed from the instance copy.",
                paramsKeys ? null : $"global::System.Collections.Generic.IEnumerable<{dictionary.KeyType}>");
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
