namespace Immutype.Tests.Integration;

public class BuilderTests
{
    [Fact]
    public void ShouldApplySeveralChangesInOneCopy()
    {
        // Given
        const string statements = """
                                  var original = new Rec("John", 15);
                                  var builder = original.ToBuilder();
                                  builder.Age = 42;
                                  builder.Name = "Bob";
                                  var updated = builder.Build();
                                  System.Console.WriteLine(original);
                                  System.Console.WriteLine(updated);
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target(Builder = true)]
                         public record Rec(string Name, int Age);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Rec { Name = John, Age = 15 }", "Rec { Name = Bob, Age = 42 }"], generatedCode);
        generatedCode.ShouldContain("ToBuilder");
        generatedCode.ShouldContain("RecBuilder");
    }

    [Fact]
    public void ShouldKeepAnIgnoredMemberOfABuilderCopy()
    {
        // Given
        const string statements = """
                                  var original = new Rec("John", 15);
                                  var builder = original.ToBuilder();
                                  builder.Name = "Bob";
                                  System.Console.WriteLine(builder.Build());
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target(Builder = true)]
                         public record Rec(string Name, [Ignore] int Age);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Rec { Name = Bob, Age = 15 }"], generatedCode);
        generatedCode.ShouldContain("ToBuilder");
        generatedCode.ShouldNotContain("public int Age");
    }

    [Fact]
    public void ShouldBuildAClassWithInitMembers()
    {
        // Given
        const string statements = """
                                  var original = new Rec { Age = 33, Name = "John" };
                                  var builder = original.ToBuilder();
                                  builder.Age = 99;
                                  var updated = builder.Build();
                                  System.Console.WriteLine(original);
                                  System.Console.WriteLine(updated.Name + ":" + updated.Age);
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target(Builder = true)]
                         public class Rec
                         {
                             public int Age { get; init; }

                             public string Name { get; init; } = string.Empty;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Sample.Rec", "John:99"], generatedCode);
        generatedCode.ShouldContain("RecBuilder");
    }

    [Fact]
    public void ShouldNotGenerateABuilderByDefault()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithAge(99).Age);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int Age);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldNotContain("public static RecBuilder ToBuilder");
        generatedCode.ShouldNotContain("class RecBuilder");
    }
}
