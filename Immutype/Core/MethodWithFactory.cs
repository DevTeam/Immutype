namespace Immutype.Core;

internal sealed class MethodWithFactory(IMethodWriter writer) : IMethodFactory
{
    public void Build(MethodContext context)
    {
        var parameter = context.Parameter;
        var collection = context.Collection;
        var options = context.Extensions.Spec.Options;
        var name = context.Name;
        var prefix = options.Prefix;
        var withMethod = $"{prefix}{name}";
        var title = $"Set <c>{name}</c>.";
        var argumentComment = $"<c>{name}</c> to be changed in the copy of the instance.";

        // Update applies a function to the current value, so a value that depends on the previous
        // one is changed without reading the member at the call site. A union case is an object
        // value of an unknown type, so it has no function form.
        if (!context.IsUnion)
        {
            var updateType = $"global::System.Func<{parameter.Type}, {parameter.Type}>";
            writer.Write(context, $"Update{name}", $"Update <c>{name}</c>.",
                context.CreateCopy($"{context.ArgumentName}({context.MemberAccess})"),
                $"{updateType} {context.ArgumentName}",
                $"The function that receives the current <c>{name}</c> and returns a new one.",
                updateType);
        }

        if (collection == null || collection is { IsArray: false } && !parameter.IsNullable)
        {
            var declaration = parameter.Attributes.Length == 0
                ? $"{parameter.Type} {context.ArgumentName}"
                : $"{parameter.Attributes} {parameter.Type} {context.ArgumentName}";
            writer.Write(context, withMethod, title, context.CreateCopy(context.ArgumentName),
                declaration, argumentComment, context.ArgumentGuardType);
        }

        if (collection != null)
        {
            var paramsType = collection.ParamsType;
            var value = collection.IsArray ? context.ArgumentName : collection.Materialize(context.ArgumentName);
            var attributes = parameter.Attributes;
            var declaration = $"params {paramsType} {context.ArgumentName}";
            if (attributes.Length > 0)
            {
                declaration = $"{attributes} {declaration}";
            }

            writer.Write(context, withMethod, title, context.CreateCopy(value),
                declaration, argumentComment, paramsType);

            if (options.Clear)
            {
                writer.Write(context, $"Clear{name}", $"Clear <c>{name}</c>.",
                    $"it.{withMethod}{context.Extensions.TypeParameters}()", guardReceiver: false);
            }
        }

        if (parameter.Default is { } defaultValue && options.Defaults)
        {
            writer.Write(context, $"WithDefault{name}", $"Set a default for <c>{name}</c>.",
                context.CreateCopy(defaultValue));
        }
    }
}
