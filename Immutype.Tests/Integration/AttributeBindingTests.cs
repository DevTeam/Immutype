namespace Immutype.Tests.Integration;

public class AttributeBindingTests
{
    [Fact]
    public void ShouldIgnoreATargetAttributeFromAnotherNamespace()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).val);";

        // When
        var output = """
                     namespace Other
                     {
                         public class TargetAttribute : System.Attribute { }
                     }

                     namespace Sample
                     {
                         using Other;

                         [Target]
                         public record Rec(int val);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["33"], generatedCode);
        generatedCode.ShouldNotContain("WithVal");
        generatedCode.ShouldNotContain("RecExtensions");
    }

    [Fact]
    public void ShouldIgnoreAFullyQualifiedTargetAttributeFromAnotherNamespace()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).val);";

        // When
        var output = """
                     namespace Other
                     {
                         public class TargetAttribute : System.Attribute { }
                     }

                     namespace Sample
                     {
                         [Other.Target]
                         public record Rec(int val);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["33"], generatedCode);
        generatedCode.ShouldNotContain("WithVal");
        generatedCode.ShouldNotContain("RecExtensions");
    }

    [Fact]
    public void ShouldKeepAParameterWithAnIgnoreAttributeFromAnotherNamespace()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33, 44).WithHidden(99).hidden);";

        // When
        var output = """
                     namespace Other
                     {
                         public class IgnoreAttribute : System.Attribute { }
                     }

                     namespace Sample
                     {
                         using Immutype;

                         [Target]
                         public record Rec(int val, [Other.Ignore] int hidden);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("WithHidden");
    }

    [Fact]
    public void ShouldKeepAPositionalPropertyWithAnIgnoreAttributeFromAnotherNamespace()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33, 44).WithHidden(99).hidden);";

        // When
        var output = """
                     namespace Other
                     {
                         public class IgnoreAttribute : System.Attribute { }
                     }

                     namespace Sample
                     {
                         using Immutype;

                         [Target]
                         public record Rec(int val, [property: Other.Ignore] int hidden);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("WithHidden");
    }

    [Fact]
    public void ShouldKeepAPropertyWithAnIgnoreAttributeFromAnotherNamespace()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec { Age = 33, Cache = 44 }.WithCache(99).Cache);";

        // When
        var output = """
                     namespace Other
                     {
                         public class IgnoreAttribute : System.Attribute { }
                     }

                     namespace Sample
                     {
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             public int Age { get; init; }

                             [Other.Ignore]
                             public int Cache { get; init; }
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("WithCache");
    }
}
