// ReSharper disable ClassNeverInstantiated.Global
namespace Immutype.Core;

internal class CommentsGenerator : ICommentsGenerator
{
    public void Write(
        LineBuilder code,
        TypeSpec spec,
        string title,
        ParameterSpec parameter,
        string? targetComment)
    {
        var simpleComments = new List<string>();
        if (parameter.DocComment is { } docComment)
        {
            simpleComments.Add(docComment);
        }

        simpleComments.AddRange(parameter.Comments.Values);

        if (simpleComments.Count == 0)
        {
            return;
        }

        code.AppendLine("/// <summary>");
        var first = true;
        foreach (var line in simpleComments.SelectMany(comment => comment.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)))
        {
            code.AppendLine(first ? $"/// {title} {line}" : $"/// {line}");
            first = false;
        }

        code.AppendLine("/// </summary>");
        code.AppendLine("/// <param name=\"it\">The original instance.</param>");
        if (!string.IsNullOrWhiteSpace(targetComment))
        {
            code.AppendLine($"/// <param name=\"{parameter.Name}\">{targetComment}</param>");
        }

        code.AppendLine("/// <returns>The modified copy of the original instance.</returns>");
    }
}
