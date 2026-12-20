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
        var commentLines = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (parameter.DocComment is { } docComment)
        {
            AddLines(commentLines, seen, docComment);
        }

        foreach (var comment in parameter.Comments.Values)
        {
            AddLines(commentLines, seen, comment);
        }

        if (commentLines.Count == 0)
        {
            return;
        }

        code.AppendLine("/// <summary>");
        for (var index = 0; index < commentLines.Count; index++)
        {
            code.AppendLine(index == 0 ? $"/// {title} {commentLines[index]}" : $"/// {commentLines[index]}");
        }

        code.AppendLine("/// </summary>");
        code.AppendLine("/// <param name=\"it\">The original instance.</param>");
        if (!string.IsNullOrWhiteSpace(targetComment))
        {
            code.AppendLine($"/// <param name=\"{parameter.Name}\">{targetComment}</param>");
        }

        code.AppendLine("/// <returns>The modified copy of the original instance.</returns>");
    }

    private static void AddLines(List<string> lines, HashSet<string> seen, string comment)
    {
        foreach (var rawLine in comment.Split(["\r\n", "\n", "\r"], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.Length > 0 && seen.Add(line))
            {
                lines.Add(line);
            }
        }
    }
}
