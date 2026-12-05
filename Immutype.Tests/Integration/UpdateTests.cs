namespace Immutype.Tests.Integration;

public class UpdateTests
{
    [Fact]
    public void ShouldUpdateAValueWithAFunction()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).UpdateAge(age => age + 1).age);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int age);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["34"], generatedCode);
        generatedCode.ShouldContain("UpdateAge");
        generatedCode.ShouldContain("global::System.Func<int, int>");
    }

    [Fact]
    public void ShouldUpdateACollection()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {1, 2}).UpdateVals(vals => vals.Reverse().ToArray()).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Linq;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["2,1"], generatedCode);
        generatedCode.ShouldContain("global::System.Func<int[], int[]>");
    }

    [Fact]
    public void ShouldKeepTheOriginalInstance()
    {
        // Given
        const string statements = """
                                  var original = new Rec("John");
                                  var updated = original.UpdateName(name => name + "!");
                                  System.Console.WriteLine(original.Name);
                                  System.Console.WriteLine(updated.Name);
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(string Name);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["John", "John!"], generatedCode);
    }

    [Fact]
    public void ShouldGuardANullFunction()
    {
        // Given
        const string statements = """
                                  try
                                  {
                                      new Rec(33).UpdateAge(null);
                                  }
                                  catch (ArgumentNullException)
                                  {
                                      Console.WriteLine("guarded");
                                  }
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int age);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["guarded"], generatedCode);
        generatedCode.ShouldContain("if (age == default(global::System.Func<int, int>))");
    }
}
