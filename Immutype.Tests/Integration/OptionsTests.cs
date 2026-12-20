namespace Immutype.Tests.Integration;

public class OptionsTests
{
    [Fact]
    public void ShouldApplyThePrefixOption()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).SetVal(99).val);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target(Prefix = "Set")]
                         public record Rec(int val);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("SetVal");
        generatedCode.ShouldNotContain("WithVal");
    }

    [Fact]
    public void ShouldSkipAnIgnoredMember()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33, 44).WithVal(99));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int val, [Ignore] int hidden);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Rec { val = 99, hidden = 44 }"], generatedCode);
        generatedCode.ShouldContain("WithVal");
        generatedCode.ShouldNotContain("WithHidden");
    }

    [Fact]
    public void ShouldKeepAnIgnoredPropertyOfAnInitializerCopy()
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

                             [Ignore]
                             public string Name { get; init; } = string.Empty;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["John"], generatedCode);
        generatedCode.ShouldContain("WithAge");
        generatedCode.ShouldNotContain("WithName");
        generatedCode.ShouldContain("new global::Sample.Rec { Age = age, Name = it.Name }");
    }

    [Fact]
    public void ShouldSkipSetMembersWhenDisabled()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec { Age = 33, Name = \"John\" }.WithName(\"Bob\").Name);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target(Setters = false)]
                         public class Rec
                         {
                             public int Age { get; set; }

                             public string Name { get; init; } = string.Empty;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Bob"], generatedCode);
        generatedCode.ShouldContain("WithName");
        generatedCode.ShouldNotContain("WithAge");
    }

    [Fact]
    public void ShouldSkipCollectionsWhenDisabled()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {33}).WithVals(new[] {99}).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using Immutype;

                         [Target(Collections = false)]
                         public record Rec(IEnumerable<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("WithVals");
        generatedCode.ShouldNotContain("AddVals");
        generatedCode.ShouldNotContain("RemoveVals");
    }

    [Fact]
    public void ShouldEmitNeitherPureNorInliningWhenDisabled()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99).val);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target(Pure = false, Inline = false, Clear = false, Defaults = false)]
                         public record Rec(int val = 5);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldNotContain("PureAttribute");
        generatedCode.ShouldNotContain("MethodImplAttribute");
        generatedCode.ShouldNotContain("WithDefaultVal");
    }

    [Fact]
    public void ShouldNotGuardNullsWhenDisabled()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(\"abc\").WithVal(null).val ?? \"null\");";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target(NullGuard = false)]
                         public record Rec(string val);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["null"], generatedCode);
        generatedCode.ShouldNotContain("throw new global::System.ArgumentNullException");
    }
}
