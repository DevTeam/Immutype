namespace Immutype.Tests.Integration;

public class DefaultsTests
{
    [Fact]
    public void ShouldResetAllDefaultsInOneCall()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(\"Bob\", 42).WithDefaults());";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(string Name = "John", int Age = 17);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Rec { Name = John, Age = 17 }"], generatedCode);
        generatedCode.ShouldContain("public static global::Sample.Rec WithDefaults(");
    }

    [Fact]
    public void ShouldKeepAnIgnoredParameterWithADefault()
    {
        // Given
        const string statements = """
                                  var original = new Rec("Bob", 42);
                                  var updated = original.WithDefaults();
                                  System.Console.WriteLine(original);
                                  System.Console.WriteLine(updated);
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(string Name = "John", [Ignore] int Age = 17);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Rec { Name = Bob, Age = 42 }", "Rec { Name = John, Age = 42 }"], generatedCode);
        generatedCode.ShouldContain("WithDefaults");
        generatedCode.ShouldNotContain("WithDefaultAge");
    }

    [Fact]
    public void ShouldResetDefaultsOfAnInitializerCopy()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec { Age = 42, Name = \"Bob\" }.WithDefaults());";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             public int Age { get; init; } = 17;

                             public string Name { get; init; } = "John";
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Sample.Rec"], generatedCode);
        generatedCode.ShouldContain("WithDefaults");
    }

    [Fact]
    public void ShouldNotGenerateWithDefaultsWhenDefaultsAreDisabled()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(42).WithAge(99).Age);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target(Defaults = false)]
                         public record Rec(int Age = 17);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldNotContain(" WithDefaults(");
        generatedCode.ShouldNotContain(" WithDefaultAge(");
    }
}
