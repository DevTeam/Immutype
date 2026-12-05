namespace Immutype.Tests.Integration;

public class SequenceTests
{
    [Fact]
    public void ShouldRemoveOneOccurrence()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {3, 1, 3, 2, 2}).RemoveVals(1).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["3,3,2,2"], generatedCode);
    }

    [Fact]
    public void ShouldRemoveEveryOccurrence()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {3, 1, 3, 2, 2}).RemoveAllVals(3, 2).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["1"], generatedCode);
    }

    [Fact]
    public void ShouldInsertAnItem()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {3, 1, 2}).InsertVals(1, 9).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["3,9,1,2"], generatedCode);
    }

    [Fact]
    public void ShouldReplaceEveryOccurrence()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {3, 1, 3, 2}).ReplaceVals(3, 9).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["9,1,9,2"], generatedCode);
    }

    [Fact]
    public void ShouldKeepAnImmutableCollection()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(ImmutableList.Create(1, 2)).RemoveVals(1).InsertVals(0, 0).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Immutable;
                         using Immutype;

                         [Target]
                         public record Rec(ImmutableList<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["0,2"], generatedCode);
        generatedCode.ShouldContain("ImmutableList.CreateRange<int>");
    }

    [Fact]
    public void ShouldNotChangeTheOriginalInstance()
    {
        // Given
        const string statements = """
                                  var original = new Rec(new[] {1, 2});
                                  var updated = original.RemoveVals(1).AddVals(3);
                                  System.Console.WriteLine(string.Join(',', original.vals));
                                  System.Console.WriteLine(string.Join(',', updated.vals));
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["1,2", "2,3"], generatedCode);
    }
}
