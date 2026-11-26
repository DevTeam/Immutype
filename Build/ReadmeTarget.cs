using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.Hosting;

// The documentation target lives in the Build project directory but shares the BuildDocumentation
// namespace with the Razor template, which is where the generated page looks for the model.
// ReSharper disable CheckNamespace
namespace BuildDocumentation;

internal static class ReadmeTarget
{
    public static async Task<int> RunAsync(string solutionDirectory)
    {
        var scenariosDirectory = Path.Combine(solutionDirectory, "Immutype.UsageScenarios.Tests");
        var scenarios = new List<Scenario>();
        foreach (var path in Directory.EnumerateFiles(scenariosDirectory, "*.cs").OrderBy(path => path, StringComparer.Ordinal))
        {
            if (await ReadScenarioAsync(path) is { } scenario)
            {
                scenarios.Add(scenario);
            }
        }

        var groups = scenarios.GroupBy(scenario => scenario.Tag)
            .OrderBy(group => group.Key[0])
            .Select(group => new ScenarioGroup(
                group.Key[1..].Trim(),
                group.OrderBy(scenario => scenario.Priority + "_" + scenario.Title, StringComparer.Ordinal).ToArray()))
            .ToArray();
        var model = new ReadmeModel(
            groups,
            scenarios.OrderBy(scenario => scenario.Tag + scenario.Priority, StringComparer.Ordinal).ToArray());
        var examples = (await RenderAsync(model)).TrimEnd() + Environment.NewLine + Environment.NewLine;
        var body = await File.ReadAllTextAsync(Path.Combine(solutionDirectory, "README_BODY.md"));
        var footer = await File.ReadAllTextAsync(Path.Combine(solutionDirectory, "README_FOOTER.md"));
        var readme = body + examples + footer;
        await File.WriteAllTextAsync(Path.Combine(scenariosDirectory, "README_TEMPLATE.md"), examples, Encoding.UTF8);
        var readmePath = Path.Combine(solutionDirectory, "README.md");
        await File.WriteAllTextAsync(readmePath, readme.ReplaceLineEndings(Environment.NewLine));
        Info($"Generated: {readmePath}");
        return 0;
    }

    private static async Task<string> RenderAsync(ReadmeModel model)
    {
        const string template = "/Templates/Readme.cshtml";
        var item = new RazorCompiledItemLoader().LoadItems(typeof(ReadmeTarget).Assembly)
            .Single(item => item.Identifier == template);
        using var writer = new StringWriter();
        var page = (RazorPage<ReadmeModel>)Activator.CreateInstance(item.Type)!;
        page.ViewData = new ViewDataDictionary<ReadmeModel>(
            new EmptyModelMetadataProvider(),
            new ModelStateDictionary()) { Model = model };
        page.ViewContext = new ViewContext { Writer = writer };
        page.HtmlEncoder = HtmlEncoder.Default;
        await page.ExecuteAsync();
        return writer.ToString().ReplaceLineEndings(Environment.NewLine);
    }

    private static async Task<Scenario?> ReadScenarioAsync(string path)
    {
        var metadata = new Dictionary<string, string>(StringComparer.Ordinal);
        var code = new List<string>();
        var indentation = int.MaxValue;
        var inBody = false;
        foreach (var line in await File.ReadAllLinesAsync(path))
        {
            var trimmed = line.Trim();
            switch (trimmed)
            {
                case "// {":
                    inBody = true;
                    continue;
                case "// }":
                    inBody = false;
                    continue;
            }

            if (trimmed.StartsWith("// $", StringComparison.Ordinal))
            {
                var parts = trimmed[4..].Split('=', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2)
                {
                    var (key, value) = (parts[0], parts[1]);
                    if (key is "header" or "footer" && metadata.TryGetValue(key, out var previous) && previous.Length > 0)
                    {
                        value = previous + Environment.NewLine + value;
                    }

                    metadata[key] = value;
                }

                continue;
            }

            if (!inBody)
            {
                continue;
            }

            if (trimmed.Length > 0)
            {
                indentation = Math.Min(indentation, line.Length - line.TrimStart().Length);
            }

            code.Add(line);
        }

        if (metadata.GetValueOrDefault("visible") != "true")
        {
            return null;
        }

        var title = metadata.GetValueOrDefault("description", "");
        indentation = indentation == int.MaxValue ? 0 : indentation;

        return new Scenario(
            metadata.GetValueOrDefault("tag", " "),
            metadata.GetValueOrDefault("priority", ""),
            title,
            "#" + title.Replace(' ', '-').Replace("'", "").Replace("/", "").Replace("`", "").Replace("\\", "").ToLowerInvariant(),
            metadata.GetValueOrDefault("header", ""),
            metadata.GetValueOrDefault("footer", ""),
            string.Join(Environment.NewLine, code.Select(line => line.Length > indentation ? line[indentation..] : line.Trim())) + Environment.NewLine);
    }
}

internal sealed record ReadmeModel(IReadOnlyList<ScenarioGroup> Groups, IReadOnlyList<Scenario> Scenarios);

internal sealed record ScenarioGroup(string Title, IReadOnlyList<Scenario> Scenarios);

internal sealed record Scenario(
    string Tag,
    string Priority,
    string Title,
    string Anchor,
    string Header,
    string Footer,
    string Code);
