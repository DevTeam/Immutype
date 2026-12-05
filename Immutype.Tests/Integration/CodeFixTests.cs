namespace Immutype.Tests.Integration;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Immutype.CodeFixes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

public class CodeFixTests
{
    [Fact]
    public async Task ShouldMarkAParameterAsIgnored()
    {
        // Given
        const string code = """
                            namespace Sample
                            {
                                [Immutype.Target]
                                public class Item
                                {
                                    public Item(int value) { }

                                    public int Number { get; init; }
                                }
                            }
                            """;

        // When
        var result = await ApplyFix(new IgnoreParameterCodeFixProvider(), code, "IMM0004");

        // Then
        result.ShouldContain("[global::Immutype.IgnoreAttribute] int value");
    }

    [Fact]
    public async Task ShouldMakeAMemberInitOnly()
    {
        // Given
        const string code = """
                            namespace Sample
                            {
                                [Immutype.Target]
                                public class Item
                                {
                                    public int Number { get; }
                                }
                            }
                            """;

        // When
        var result = await ApplyFix(new MakeMembersInitCodeFixProvider(), code, "IMM0003");

        // Then
        result.ShouldContain("public int Number { get; init; }");
    }

    private static async Task<string> ApplyFix(CodeFixProvider provider, string code, string diagnosticId)
    {
        using var workspace = new AdhocWorkspace();
        var projectId = ProjectId.CreateNewId();
        var solution = workspace.CurrentSolution
            .AddProject(projectId, "Sample", "Sample", LanguageNames.CSharp)
            .AddMetadataReference(projectId, MetadataReference.CreateFromFile(typeof(object).Assembly.Location))
            .AddMetadataReference(projectId, MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location))
            .AddMetadataReference(projectId, MetadataReference.CreateFromFile(typeof(SourceGenerator).Assembly.Location))
            .AddDocument(DocumentId.CreateNewId(projectId), "Sample.cs", SourceText.From(code));

        var document = solution.GetDocument(solution.Projects.First().DocumentIds.First())!;
        var compilation = (await document.Project.GetCompilationAsync())!;
        var driver = CSharpGeneratorDriver.Create(
#if ROSLYN38
                [new SourceGenerator()],
#else
                [new SourceGenerator().AsSourceGenerator()],
#endif
                parseOptions: CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest))
            .RunGeneratorsAndUpdateCompilation(compilation, out _, out _);

        // The generator diagnostics are produced by the generator driver, so they are taken from it.
        var generatorDiagnostics = driver.GetRunResult().Diagnostics
            .Where(item => item.Id == diagnosticId)
            .ToArray();

        if (generatorDiagnostics.Length == 0)
        {
            throw new InvalidOperationException($"The diagnostic '{diagnosticId}' has not been reported");
        }

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(document, generatorDiagnostics[0], (action, _) => actions.Add(action), CancellationToken.None);
        await provider.RegisterCodeFixesAsync(context);
        var action = actions.ShouldHaveSingleItem();
        var operations = await action.GetOperationsAsync(CancellationToken.None);
        var changed = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var text = await changed.GetDocument(document.Id)!.GetTextAsync();
        return text.ToString();
    }
}
