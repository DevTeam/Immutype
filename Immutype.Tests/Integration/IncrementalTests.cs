namespace Immutype.Tests.Integration;

using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

// The incremental generator and its step tracking are available only in Roslyn 4.
#if !ROSLYN38
public class IncrementalTests
{
    [Fact]
    public void ShouldNotRegenerateWhenAnUnrelatedFileChanges()
    {
        // Given
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
        var target = CSharpSyntaxTree.ParseText("""
                                                namespace Sample
                                                {
                                                    [Immutype.Target]
                                                    public record Item(int Value);
                                                }
                                                """, parseOptions);
        var related = CSharpSyntaxTree.ParseText("namespace Sample { public class Other { } }", parseOptions);
        var compilation = CreateCompilation(parseOptions)
            .AddSyntaxTrees(target)
            .AddSyntaxTrees(related);

        var driver = CreateDriver(parseOptions);
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var generatedBefore = GetGeneratedText(driver.GetRunResult());

        // When
        var updatedRelated = related.WithChangedText(SourceText.From(
            "namespace Sample { public class Other { public int X { get; } } }"));
        var updatedCompilation = compilation.ReplaceSyntaxTree(related, updatedRelated);
        driver = (CSharpGeneratorDriver)driver.RunGenerators(updatedCompilation);

        // Then
        var reasons = GetReasons(driver);
        GetGeneratedText(driver.GetRunResult()).ShouldBe(generatedBefore);
        reasons.ShouldNotBeEmpty();
        reasons.ShouldAllBe(reason => reason == IncrementalStepRunReason.Cached || reason == IncrementalStepRunReason.Unchanged);
    }

    [Fact]
    public void ShouldRegenerateWhenTheTargetChanges()
    {
        // Given
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
        var target = CSharpSyntaxTree.ParseText("""
                                                namespace Sample
                                                {
                                                    [Immutype.Target]
                                                    public record Item(int Value);
                                                }
                                                """, parseOptions);
        var compilation = CreateCompilation(parseOptions).AddSyntaxTrees(target);

        var driver = CreateDriver(parseOptions);
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation);
        var generatedBefore = GetGeneratedText(driver.GetRunResult());

        // When
        var updatedTarget = target.WithChangedText(SourceText.From("""
                                                                   namespace Sample
                                                                   {
                                                                       [Immutype.Target]
                                                                       public record Item(int Value, string Text);
                                                                   }
                                                                   """));
        driver = (CSharpGeneratorDriver)driver.RunGenerators(compilation.ReplaceSyntaxTree(target, updatedTarget));

        // Then
        var generated = GetGeneratedText(driver.GetRunResult());
        generated.ShouldNotBe(generatedBefore);
        generated.ShouldContain("WithText");
    }

    private static IncrementalStepRunReason[] GetReasons(CSharpGeneratorDriver driver) =>
        driver.GetRunResult().Results[0].TrackedSteps.Values
            .SelectMany(steps => steps)
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToArray();

    private static CSharpGeneratorDriver CreateDriver(CSharpParseOptions parseOptions) =>
        CSharpGeneratorDriver.Create(
            [new SourceGenerator().AsSourceGenerator()],
            parseOptions: parseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    private static string GetGeneratedText(GeneratorDriverRunResult result) =>
        string.Join(Environment.NewLine, result.Results
            .SelectMany(runResult => runResult.GeneratedSources)
            .Select(source => source.HintName + Environment.NewLine + source.SourceText));

    private static CSharpCompilation CreateCompilation(CSharpParseOptions parseOptions) =>
        CSharpCompilation
            .Create("Sample")
            .AddReferences(
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(List<object>).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(ImmutableList<object>).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(SourceGenerator).Assembly.Location));
}
#endif
