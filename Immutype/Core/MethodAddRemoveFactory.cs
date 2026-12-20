namespace Immutype.Core;

internal sealed class MethodAddRemoveFactory(IMethodWriter writer) : IMethodFactory
{
    public void Build(MethodContext context)
    {
        if (context.Collection is not { } collection || context.Dictionary != null || !context.Extensions.Spec.Options.Collections)
        {
            return;
        }

        var isNullable = context.Parameter.IsNullable;
        var isSorted = collection.IsSorted;
        // The comparer of the original sorted set is taken from the local, so the member is read
        // once per operation.
        var currentItems = collection.OrEmpty(isSorted ? "__source" : context.MemberAccess, isNullable);
        var contraction = $"new global::System.Collections.Generic.List<{collection.ElementType}>({currentItems})";
        var paramsType = collection.ParamsType;

        // The params overload is always generated, so the sequence operations that take a single
        // value live here and are not repeated by the overload for the original parameter type.
        WriteOverloads($"params {paramsType} {context.ArgumentName}", context.ArgumentName, paramsType, isMain: true);

        if (!collection.IsArray)
        {
            var items = isNullable ? collection.OrEmpty(context.ArgumentName, true) : context.ArgumentName;
            WriteOverloads($"{context.ParameterType} {context.ArgumentName}", items, context.ArgumentGuardType, isMain: false);
        }

        return;

        void AppendItems(LineBuilder code)
        {
            if (isSorted)
            {
                code.AppendLine($"var __source = {context.MemberAccess};");
            }

            code.AppendLine($"var __items = {contraction};");
        }

        void WriteOverloads(string argument, string newItems, string? guardType, bool isMain)
        {
            var name = context.Name;
            var elementType = collection.ElementType;
            var copiedItems = isSorted
                ? collection.Materialize("__items", "__source")
                : collection.MaterializeItems("__items");

            // Add copies the current sequence into a list once and appends the new items, instead of
            // concatenating lazily and materializing the result in a second allocation.
            writer.WriteBody(context, $"Add{name}", $"Add <c>{name}</c>.", code =>
            {
                AppendItems(code);
                code.AppendLine($"__items.AddRange({newItems});");
                code.AppendLine();
                code.AppendLine($"return {context.CreateCopy(copiedItems)};");
            }, argument, $"<c>{name}</c> to be added to the copy of the instance.", guardType);

            // Remove drops one occurrence of every given value, so that a duplicated item of the
            // original sequence survives the removal of a single value.
            writer.WriteBody(context, $"Remove{name}", $"Remove <c>{name}</c>.", code =>
            {
                AppendItems(code);
                code.AppendLine($"foreach (var __value in {newItems})");
                using (code.Block())
                {
                    code.AppendLine("__items.Remove(__value);");
                }

                code.AppendLine();
                code.AppendLine($"return {context.CreateCopy(copiedItems)};");
            }, argument, $"<c>{name}</c> to be removed from the instance copy.", guardType);

            if (!isMain)
            {
                return;
            }

            // RemoveAll drops every occurrence of the given values.
            writer.WriteBody(context, $"RemoveAll{name}", $"Remove all <c>{name}</c>.", code =>
            {
                AppendItems(code);
                code.AppendLine($"var __removed = new global::System.Collections.Generic.HashSet<{elementType}>({newItems});");
                code.AppendLine("__items.RemoveAll(__item => __removed.Contains(__item));");
                code.AppendLine();
                code.AppendLine($"return {context.CreateCopy(copiedItems)};");
            }, argument, $"<c>{name}</c> to be removed from the instance copy.", guardType);

            writer.WriteBody(context, $"Insert{name}", $"Insert into <c>{name}</c>.", code =>
            {
                AppendItems(code);
                code.AppendLine("__items.Insert(__index, __value);");
                code.AppendLine();
                code.AppendLine($"return {context.CreateCopy(copiedItems)};");
            }, $"int __index, {elementType} __value",
                $"<c>__value</c> to be inserted into the copy of the instance at the position <c>__index</c>.");

            // Replace swaps every occurrence of the given value.
            writer.WriteBody(context, $"Replace{name}", $"Replace in <c>{name}</c>.", code =>
            {
                AppendItems(code);
                code.AppendLine("for (var __index = 0; __index < __items.Count; __index++)");
                using (code.Block())
                {
                    code.AppendLine($"if (global::System.Collections.Generic.EqualityComparer<{elementType}>.Default.Equals(__items[__index], __oldValue))");
                    using (code.Block())
                    {
                        code.AppendLine("__items[__index] = __newValue;");
                    }
                }

                code.AppendLine();
                code.AppendLine($"return {context.CreateCopy(copiedItems)};");
            }, $"{elementType} __oldValue, {elementType} __newValue",
                $"<c>__oldValue</c> to be replaced by <c>__newValue</c> in the copy of the instance.");

            // The predicate and mapper operations work on the normalized list, so a nullable or
            // immutable sequence is materialized once before the change.
            var predicateType = $"global::System.Func<{elementType}, bool>";
            writer.WriteBody(context, $"RemoveAll{name}Where", $"Remove items matching a predicate from <c>{name}</c>.", code =>
            {
                AppendItems(code);
                code.AppendLine($"__items.RemoveAll(__item => {context.ArgumentName}(__item));");
                code.AppendLine();
                code.AppendLine($"return {context.CreateCopy(copiedItems)};");
            }, $"{predicateType} {context.ArgumentName}",
                $"The predicate that selects the <c>{name}</c> items to be removed.", predicateType);

            var mapperType = $"global::System.Func<{elementType}, {elementType}>";
            writer.WriteBody(context, $"Map{name}", $"Map every item of <c>{name}</c>.", code =>
            {
                AppendItems(code);
                code.AppendLine("for (var __index = 0; __index < __items.Count; __index++)");
                using (code.Block())
                {
                    code.AppendLine($"__items[__index] = {context.ArgumentName}(__items[__index]);");
                }

                code.AppendLine();
                code.AppendLine($"return {context.CreateCopy(copiedItems)};");
            }, $"{mapperType} {context.ArgumentName}",
                $"The function that maps every <c>{name}</c> item to a new one.", mapperType);
        }
    }
}
