namespace Immutype.Tests.Integration;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

public class DiagnosticsTests
{
    [Fact]
    public void ShouldGenerateForANestedType()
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
        diagnostics.ShouldBeEmpty();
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
    public void ShouldNotReportAnInaccessibleTypeWithATargetAttributeFromAnotherNamespace()
    {
        // When
        var diagnostics = Generate("""
                                   namespace Other
                                   {
                                       public class TargetAttribute : System.Attribute { }
                                   }

                                   namespace Sample
                                   {
                                       [Other.Target]
                                       private record Item(int Value);
                                   }
                                   """);

        // Then
        diagnostics.ShouldBeEmpty();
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

    [Fact]
    public void ShouldUseTheNeutralCultureWhenTheCultureIsNotSet()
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
        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.GetMessage().ShouldBe("The extension methods are not generated for the type 'Item' because it is static, private or protected");
        diagnostic.Descriptor.Title.ToString(CultureInfo.InvariantCulture).ShouldBe("An inaccessible type marked with the Immutype.Target attribute is ignored");
        diagnostic.Descriptor.Description.ToString(CultureInfo.InvariantCulture).ShouldBe("The extension methods are generated only for public and internal types.");
    }

    [Fact]
    public void ShouldLocalizeTheMessageOfAGeneratorRun()
    {
        // When
        var diagnostics = Generate("""
                                   namespace Sample
                                   {
                                       [Immutype.Target]
                                       private record Item(int Value);
                                   }
                                   """, "ru");

        // Then
        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.GetMessage().ShouldBe("Расширяющие методы не создаются для типа 'Item', так как он статический, закрытый или защищённый");
        diagnostic.Descriptor.Title.ToString(CultureInfo.InvariantCulture).ShouldBe("Недоступный тип, отмеченный атрибутом Immutype.Target, игнорируется");
    }

    [Fact]
    public void ShouldLocalizeEveryDiagnostic()
    {
        // When
        var diagnostics = Generate("""
                                   namespace Sample
                                   {
                                       [Immutype.Target]
                                       private record Inaccessible(int Value);

                                       [Immutype.Target]
                                       public class WithoutConstructor
                                       {
                                           public int Value { get; }
                                       }

                                       [Immutype.Target]
                                       public class WithoutMember
                                       {
                                           public WithoutMember(int value) { }

                                           public int Number { get; init; }
                                       }
                                   }
                                   """, "de");

        // Then
        diagnostics.Select(diagnostic => diagnostic.GetMessage()).ShouldBe([
            "Die Erweiterungsmethoden werden für den Typ 'Inaccessible' nicht erzeugt, weil er statisch, privat oder geschützt ist",
            "Die Erweiterungsmethoden werden für den Typ 'WithoutConstructor' nicht erzeugt, weil er keinen zugänglichen Konstruktor mit Parametern hat; markieren Sie einen Konstruktor mit dem Attribut Immutype.Target, um ihn auszuwählen",
            "Der Parameter 'value' des Typs 'WithoutMember' hat kein Feld und keine Eigenschaft mit demselben Namen, daher liest die Erweiterungsmethode den Wert aus dem Parameter selbst"
        ]);
    }

    [Fact]
    public void ShouldUseTheNeutralCultureForAnUnknownOne()
    {
        // When
        var diagnostics = Generate("""
                                   namespace Sample
                                   {
                                       [Immutype.Target]
                                       private record Item(int Value);
                                   }
                                   """, "xx-not-a-culture");

        // Then
        diagnostics.ShouldHaveSingleItem().GetMessage()
            .ShouldBe("The extension methods are not generated for the type 'Item' because it is static, private or protected");
    }

    [Fact]
    public void ShouldFallBackToTheNeutralCultureWhenATranslationMissesAMessage()
    {
        // Given
        // A culture without a satellite assembly is not translated at all, so every entry of it is
        // taken from the base resource file.

        // When
        var message = Diagnostics.GetString(nameof(Strings.Title_NoSuitableConstructor), CultureInfo.GetCultureInfo("cs"));

        // Then
        message.ShouldBe("A type marked with the Immutype.Target attribute has no suitable constructor");
    }

    private static Diagnostic[] Generate(string code, string culture = "en")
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

        var driver = CSharpGeneratorDriver.Create(
#if ROSLYN38
            [new SourceGenerator()],
#else
            [new SourceGenerator().AsSourceGenerator()],
#endif
            parseOptions: parseOptions,
            optionsProvider: new TestAnalyzerConfigOptionsProvider(culture));
        driver = (CSharpGeneratorDriver)driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _);
        return driver.GetRunResult().Diagnostics
            .Where(diagnostic => diagnostic.Id.StartsWith("IMM", StringComparison.Ordinal))
            .ToArray();
    }

    // The generator reads the language of its messages from the build property, so the test passes the
    // property the same way the compiler does.
    private sealed class TestAnalyzerConfigOptionsProvider : AnalyzerConfigOptionsProvider
    {
        private readonly AnalyzerConfigOptions _options;

        public TestAnalyzerConfigOptionsProvider(string culture) =>
            _options = new TestAnalyzerConfigOptions(
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "build_property.ImmutypeCulture", culture }
                });

        public override AnalyzerConfigOptions GlobalOptions => _options;

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => _options;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => _options;

        private sealed class TestAnalyzerConfigOptions(IDictionary<string, string> values) : AnalyzerConfigOptions
        {
#pragma warning disable CS8765
            public override bool TryGetValue(string key, out string? value) => values.TryGetValue(key, out value);
#pragma warning restore CS8765
        }
    }
}
