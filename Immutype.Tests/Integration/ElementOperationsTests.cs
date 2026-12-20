namespace Immutype.Tests.Integration;

public class ElementOperationsTests
{
    [Fact]
    public void ShouldRemoveItemsByPredicate()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {3, 1, 4, 2}).RemoveAllValsWhere(val => val > 2).vals));";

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
        output.ShouldBe(["1,2"], generatedCode);
        generatedCode.ShouldContain("RemoveAllValsWhere");
        generatedCode.ShouldContain("global::System.Func<int, bool>");
    }

    [Fact]
    public void ShouldMapEveryItem()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {1, 2, 3}).MapVals(val => val * 10).vals));";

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
        output.ShouldBe(["10,20,30"], generatedCode);
        generatedCode.ShouldContain("MapVals");
        generatedCode.ShouldContain("global::System.Func<int, int>");
    }

    [Fact]
    public void ShouldGuardANullPredicateAndMapper()
    {
        // Given
        const string statements = """
                                  var rec = new Rec(new[] {1, 2});
                                  foreach (var operation in new Action[]
                                  {
                                      () => rec.RemoveAllValsWhere(null),
                                      () => rec.MapVals(null)
                                  })
                                  {
                                      try { operation(); }
                                      catch (ArgumentNullException error) { Console.WriteLine(error.ParamName); }
                                  }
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
        output.ShouldBe(["vals", "vals"], generatedCode);
    }

    [Fact]
    public void ShouldMapNullableAndImmutableCollections()
    {
        // Given
        const string statements = """
                                  var nullables = new Rec(new[] {1, 2}).MapVals(val => val + 1);
                                  System.Console.WriteLine(string.Join(',', nullables.vals!));
                                  var immutable = new ImmutableRec(ImmutableList.Create(1, 2)).MapVals(val => val + 1);
                                  System.Console.WriteLine(string.Join(',', immutable.vals));
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using System.Collections.Immutable;
                         using Immutype;

                         [Target]
                         public record Rec(IList<int>? vals);

                         [Target]
                         public record ImmutableRec(ImmutableList<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            NullableContextOptions = Microsoft.CodeAnalysis.NullableContextOptions.Enable,
            Statements = statements
        });

        // Then
        output.ShouldBe(["2,3", "2,3"], generatedCode);
        generatedCode.ShouldContain("ImmutableList.CreateRange<int>");
    }
}
