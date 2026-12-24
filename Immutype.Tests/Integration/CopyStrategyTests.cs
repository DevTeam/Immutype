namespace Immutype.Tests.Integration;

public class CopyStrategyTests
{
    [Fact]
    public void ShouldCopyAPositionalRecordWithAWithExpression()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33, \"John\").WithAge(99));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int Age, string Name);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Rec { Age = 99, Name = John }"], generatedCode);
        generatedCode.ShouldContain("it with { Age = age }");
        generatedCode.ShouldNotContain("new global::Sample.Rec(");
    }

    [Fact]
    public void ShouldCopyAClassWithInitMembers()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec { Age = 33, Name = \"John\" }.WithAge(99).Name);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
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
        output.ShouldBe(["John"], generatedCode);
        generatedCode.ShouldContain("new global::Sample.Rec { Age = age, Name = it.Name }");
        generatedCode.ShouldContain("WithName");
        generatedCode.ShouldContain("it.Age");
    }

    [Fact]
    public void ShouldCopyAClassWithoutConstructorsThroughAnInitializer()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec { Age = 33 }.WithAge(99).Age);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             public int Age { get; set; }

                             public string Name { get; set; } = string.Empty;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("new global::Sample.Rec { Age = age, Name = it.Name }");
    }

    [Fact]
    public void ShouldKeepTheConstructorOfARecordWithAnExplicitConstructor()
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
                         public record Rec
                         {
                             public Rec(int age) => Age = age;

                             public int Age { get; }
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("new global::Sample.Rec(age)");
        generatedCode.ShouldNotContain("with {");
    }

    [Fact]
    public void ShouldNotDropAnIgnoredMemberOfAnInitializerCopy()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec { Age = 33, Name = \"John\" }.WithAge(99));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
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
        output.ShouldBe(["Sample.Rec"], generatedCode);
    }

    [Fact]
    public void ShouldCopyARecordWithAGetOnlyRedeclaredProperty()
    {
        // Given
        const string statements = """
                                  var original = new CommandLine("C:\\tools\\tool.exe", "C:\\work");
                                  System.Console.WriteLine(original.ShortName);
                                  var updated = original.WithWorkingDirectory("D:\\work");
                                  System.Console.WriteLine(updated.ShortName);
                                  System.Console.WriteLine(updated.WorkingDirectory);
                                  System.Console.WriteLine(original.WithShortName("custom").ShortName);
                                  System.Console.WriteLine(original.WithDefaultShortName().ShortName);
                                  System.Console.WriteLine(original.WithDefaults().ShortName);
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public partial record CommandLine(
                             string ExecutablePath,
                             string WorkingDirectory,
                             string ShortName = "")
                         {
                             public string ShortName { get; } = string.IsNullOrWhiteSpace(ShortName)
                                 ? System.IO.Path.GetFileNameWithoutExtension(ExecutablePath)
                                 : ShortName;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe([
            "tool",
            "tool",
            "D:\\work",
            "custom",
            "tool",
            "tool"
        ], generatedCode);
        generatedCode.ShouldContain("new global::Sample.CommandLine(");
        generatedCode.ShouldNotContain("with {");
    }

    [Fact]
    public void ShouldCopyARecordWithAPrivateSetterThroughTheConstructor()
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
                         public partial record Rec(int Age)
                         {
                             public int Age { get; private set; } = Age;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("new global::Sample.Rec(");
        generatedCode.ShouldNotContain("with {");
    }
}
