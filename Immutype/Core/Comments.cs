// ReSharper disable ClassNeverInstantiated.Global
namespace Immutype.Core;

using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

internal class Comments : IComments
{
    public ImmutableDictionary<string, string> GetParamsComments(SyntaxNode node)
    {
        var docLines = GetDocLines(GetDeclarationTrivia(node));
        if (docLines.Length == 0)
        {
            return ImmutableDictionary<string, string>.Empty;
        }

        var doc = TryParseDoc(docLines);
        if (doc == null)
        {
            return ImmutableDictionary<string, string>.Empty;
        }

        var paramComments =
            from paramElement in doc.XPathSelectElements("doc/param")
            let comment = paramElement.Value.Trim()
            where !string.IsNullOrWhiteSpace(comment)
            let name = paramElement.Attribute("name")?.Value
            where !string.IsNullOrWhiteSpace(name)
            select (name!, comment);

        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, comment) in paramComments)
        {
            result[name] = comment;
        }

        return result.ToImmutableDictionary(StringComparer.Ordinal);
    }

    public ImmutableArray<string> GetComments(SyntaxNode node)
    {
        var trivia = GetDeclarationTrivia(node).ToArray();
        var result = new List<string>();
        var summary = GetSummary(GetDocLines(trivia));
        if (summary is { Length: > 0 })
        {
            result.Add(summary);
        }

        foreach (var triviaItem in trivia)
        {
            if (!triviaItem.IsKind(SyntaxKind.SingleLineCommentTrivia))
            {
                continue;
            }

            var comment = triviaItem.ToString();
            if (!comment.StartsWith("//", StringComparison.Ordinal) || comment.StartsWith("///", StringComparison.Ordinal))
            {
                continue;
            }

            var text = comment.Substring(2).Trim();
            if (text.Length > 0)
            {
                result.Add(text);
            }
        }

        return result.ToImmutableArray();
    }

    private static string? GetSummary(string[] docLines)
    {
        if (docLines.Length == 0)
        {
            return null;
        }

        var doc = TryParseDoc(docLines);
        if (doc == null)
        {
            // A malformed XML comment still gives its plain text lines, so a typo in a member
            // comment does not silence the comments of the generated methods.
            var plainLines = (
                    from line in docLines
                    where !line.StartsWith("<", StringComparison.Ordinal)
                    select line)
                .ToArray();
            return plainLines.Length == 0 ? null : string.Join("\n", plainLines);
        }

        var summaries = doc.XPathSelectElements("doc/summary").ToArray();
        if (summaries.Length > 0)
        {
            var lines = new List<string>();
            foreach (var summary in summaries)
            {
                lines.AddRange(SplitLines(summary.Value));
            }

            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        // A doc comment without a summary element is used as plain text, except when it only
        // contains elements like <param> that belong to another declaration.
        if (doc.Root is { HasElements: false } root)
        {
            var lines = SplitLines(root.Value);
            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        return null;
    }

    private static List<string> SplitLines(string text)
    {
        var result = new List<string>();
        foreach (var rawLine in text.Split(["\r\n", "\n", "\r"], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.Length > 0)
            {
                result.Add(line);
            }
        }

        return result;
    }

    private static XDocument? TryParseDoc(string[] lines)
    {
        var text = new StringBuilder();
        text.AppendLine("<doc>");
        foreach (var line in lines)
        {
            text.AppendLine(line);
        }

        text.AppendLine("</doc>");
        try
        {
            using var stringReader = new StringReader(text.ToString());
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            };
            using var reader = XmlReader.Create(stringReader, settings);
            return XDocument.Load(reader);
        }
        catch (XmlException)
        {
            return null;
        }
    }

    private static IEnumerable<SyntaxTrivia> GetDeclarationTrivia(SyntaxNode node)
    {
        foreach (var trivia in node.GetLeadingTrivia())
        {
            yield return trivia;
        }

        // A documentation comment placed after an attribute is the leading trivia of the token
        // that follows the attribute list, not the leading trivia of the node itself.
        var attributeLists = node switch
        {
            MemberDeclarationSyntax member => member.AttributeLists,
            ParameterSyntax parameter => parameter.AttributeLists,
            _ => default
        };

        foreach (var attributeList in attributeLists)
        {
            var nextToken = attributeList.GetLastToken().GetNextToken();
            if (nextToken == default
                || nextToken.IsKind(SyntaxKind.EndOfFileToken)
                || nextToken.SpanStart > node.Span.End)
            {
                continue;
            }

            foreach (var trivia in nextToken.LeadingTrivia)
            {
                yield return trivia;
            }
        }
    }

    private static string[] GetDocLines(IEnumerable<SyntaxTrivia> trivia)
    {
        var text = new StringBuilder();
        foreach (var item in trivia)
        {
            text.Append(item.ToFullString());
        }

        return (
                from rawLine in text.ToString().Split(["\r\n", "\n", "\r"], StringSplitOptions.RemoveEmptyEntries)
                let trimmedLine = rawLine.Trim()
                where trimmedLine.StartsWith("///", StringComparison.Ordinal)
                let line = trimmedLine.Substring(3).TrimStart()
                where line.Length > 0
                select line)
            .ToArray();
    }
}
