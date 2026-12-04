namespace Immutype.Tests.Integration;

public class HintNameTests
{
    [Fact]
    public void ShouldGenerateDistinctHintNamesForDifferentArities()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec<int>(1).WithVal(2).val + new Rec2<int, string>(1, \"\").WithStr(\"abc\").str.Length);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;

                         [Immutype.Target]
                         public record Rec<T>(T val);

                         [Immutype.Target]
                         public record Rec2<T, U>(T val, U str);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["5"], generatedCode);
        generatedCode.ShouldContain("Sample.Rec`1.g.cs");
        generatedCode.ShouldContain("Sample.Rec2`2.g.cs");
        generatedCode.ShouldNotContain("already contains a definition");
    }

    [Fact]
    public void ShouldReadConstructorAndMembersFromOtherParts()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33, \"abc\").WithVal(99).Val + new Rec(33, \"abc\").WithStr(\"xyz\").Str);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;

                         [Immutype.Target]
                         public partial class Rec
                         {
                             public Rec(int val, string str)
                             {
                                 Val = val;
                                 Str = str;
                             }

                             public int Val { get; }

                             public string Str { get; }
                         }

                         public partial class Rec
                         {
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99xyz"], generatedCode);
        generatedCode.ShouldContain("WithStr");
        generatedCode.Split("static partial class RecExtensions").Length.ShouldBe(2);
    }

    [Fact]
    public void ShouldGenerateOnceWhenTheTypeHasSeveralParts()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99).Val);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;

                         [Immutype.Target]
                         public partial class Rec
                         {
                             public Rec(int val) => Val = val;

                             public int Val { get; }
                         }

                         public partial class Rec
                         {
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.Split("Sample.Rec`0.g.cs").Length.ShouldBe(2);
        generatedCode.ShouldNotContain("already contains a definition");
    }
}
