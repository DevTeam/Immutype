namespace Immutype.Tests.Integration;

public class CaseSensitivityTests
{
    [Fact]
    public void ShouldChangeOnlyTheRequestedCaseDifferingMember()
    {
        // Given
        const string statements = """
                                  var original = new Rec("a.txt", "b.txt");
                                  System.Console.WriteLine(original);
                                  System.Console.WriteLine(original.WithFileName("changed.txt"));
                                  System.Console.WriteLine(original.WithFilename("changed-left.txt"));
                                  System.Console.WriteLine(original.UpdateFileName(name => name + "!"));
                                  System.Console.WriteLine(original.WithDefaultFileName());
                                  System.Console.WriteLine(original.WithDefaultFilename());
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(string Filename = "left.txt", string FileName = "right.txt");
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe([
            "Rec { Filename = a.txt, FileName = b.txt }",
            "Rec { Filename = a.txt, FileName = changed.txt }",
            "Rec { Filename = changed-left.txt, FileName = b.txt }",
            "Rec { Filename = a.txt, FileName = b.txt! }",
            "Rec { Filename = a.txt, FileName = right.txt }",
            "Rec { Filename = left.txt, FileName = b.txt }"
        ], generatedCode);
        generatedCode.ShouldContain("it with { FileName = FileName }");
        generatedCode.ShouldContain("it with { Filename = Filename }");
        generatedCode.ShouldContain("it with { FileName = FileName(it.FileName) }");
        generatedCode.ShouldContain("it with { Filename = Filename(it.Filename) }");
        generatedCode.ShouldContain("it with { FileName = \"right.txt\" }");
        generatedCode.ShouldContain("it with { Filename = \"left.txt\" }");
    }

    [Fact]
    public void ShouldCopyAClassWithInitMembersDifferingOnlyByCase()
    {
        // Given
        const string statements = """
                                  var original = new Rec { Filename = "left", FileName = "right" };
                                  System.Console.WriteLine(original.Filename + ":" + original.FileName);
                                  var updated = original.WithFileName("changed");
                                  System.Console.WriteLine(updated.Filename + ":" + updated.FileName);
                                  var updatedLeft = original.WithFilename("changed-left");
                                  System.Console.WriteLine(updatedLeft.Filename + ":" + updatedLeft.FileName);
                                  var defaults = original.WithDefaults();
                                  System.Console.WriteLine(defaults.Filename + ":" + defaults.FileName);
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             public string Filename { get; init; } = string.Empty;

                             public string FileName { get; init; } = string.Empty;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe([
            "left:right",
            "left:changed",
            "changed-left:right",
            ":"
        ], generatedCode);
        generatedCode.ShouldContain("new global::Sample.Rec { Filename = it.Filename, FileName = fileName }");
        generatedCode.ShouldContain("new global::Sample.Rec { Filename = filename, FileName = it.FileName }");
        generatedCode.ShouldContain("new global::Sample.Rec { Filename = string.Empty, FileName = string.Empty }");
    }
}
