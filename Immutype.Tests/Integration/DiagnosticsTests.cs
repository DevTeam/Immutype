namespace Immutype.Tests.Integration;

using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public class DiagnosticsTests
{
    [Fact]
    public void ShouldReportANestedType()
    {
        // When
        var diagnostics = Generate("""
                                   namespace Sample
                                   {
                                       public class Host
                                       {
                                           [Immutype.Target]
                                           public record Item(int Value);
                                       }
                                   }
                                   """);

        // Then
        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("IMM0001");
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
        diagnostic.GetMessage().ShouldContain("Item");
    }

    [Fact]
    public void ShouldReportAnInaccessibleType()
    {
        // When
        var diagnostics = Generate("""
                                   namespace Sample
                                   {
                                       [Immutype.Target]
                                       private record Item(int Value);
                                   }
                                   """);

        // Then
        diagnostics.ShouldHaveSingleItem().Id.ShouldBe("IMM0002");
    }

    [Fact]
    public void ShouldReportATypeWithoutASuitableConstructor()
    {
        // When
        var diagnostics = Generate("""
                                   namespace Sample
                                   {
                                       [Immutype.Target]
                                       public class Item
                                       {
                                           public int Value { get; }
                                       }
                                   }
                                   """);

        // Then
        diagnostics.ShouldHaveSingleItem().Id.ShouldBe("IMM0003");
    }

    [Fact]
    public void ShouldReportAParameterWithoutAMatchingMember()
    {
        // When
        var diagnostics = Generate("""
                                   namespace Sample
                                   {
                                       [Immutype.Target]
                                       public class Item
                                       {
                                           public Item(int value) { }

                                           public int Number { get; }
                                       }
                                   }
                                   """);

        // Then
        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("IMM0004");
        diagnostic.GetMessage().ShouldContain("value");
    }

    [Fact]
    public void ShouldNotReportAnythingForASupportedType()
    {
        // When
        var diagnostics = Generate("""
                                   namespace Sample
                                   {
                                       [Immutype.Target]
                                       public record Item(int Value);
                                   }
                                   """);

        // Then
        diagnostics.ShouldBeEmpty();
    }

    private static Diagnostic[] Generate(string code)
    {
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
        var compilation = CSharpCompilation
            .Create("Sample")
            .AddReferences(
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(List<object>).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(ImmutableList<object>).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(SourceGenerator).Assembly.Location))
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText(code, parseOptions));

        var driver = CSharpGeneratorDriver.Create([new SourceGenerator().AsSourceGenerator()], parseOptions: parseOptions);
        driver = (CSharpGeneratorDriver)driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _);
        return driver.GetRunResult().Diagnostics
            .Where(diagnostic => diagnostic.Id.StartsWith("IMM", StringComparison.Ordinal))
            .ToArray();
    }
}
