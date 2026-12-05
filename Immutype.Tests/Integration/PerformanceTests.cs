namespace Immutype.Tests.Integration;

public class PerformanceTests
{
    [Fact]
    public void ShouldAppendIntoTheCopiedList()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new List<int> {1, 2}).AddVals(3).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using Immutype;

                         [Target]
                         public record Rec(List<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["1,2,3"], generatedCode);
        generatedCode.ShouldContain("__items.AddRange(vals);");
        generatedCode.ShouldNotContain("Enumerable.Concat");
        generatedCode.ShouldNotContain("new global::System.Collections.Generic.List<int>(__items)");
    }

    [Fact]
    public void ShouldMaterializeAnArrayOnce()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {1, 2}).AddVals(3).vals));";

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
        output.ShouldBe(["1,2,3"], generatedCode);
        generatedCode.ShouldContain("__items.AddRange(vals);");
        generatedCode.ShouldNotContain("Enumerable.Concat");
    }
}
