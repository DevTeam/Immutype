

// ReSharper disable StringLiteralTypo

namespace Immutype.Tests.Integration;

public class CommentsTests
{
    [Fact]
    public void ShouldGenerateCommentWhenEnumerable()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {33}).WithValues(99, 66).values));";

        // When
        var output = """
                     
                                 namespace Sample
                                 {
                                     using System;
                                     using System.Collections.Generic;
                                     using Immutype;
                     
                                     [Target]
                                     public record Rec(
                                         // AbcComment
                                         IEnumerable<int> values);
                                 }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe([
            "99,66"
        ], generatedCode);
        
        generatedCode.Contains("/// Set <c>Values</c>. AbcComment").ShouldBeTrue();
        generatedCode.Contains("/// <param name=\"it\">The original instance.</param>").ShouldBeTrue();
        generatedCode.Contains("/// <param name=\"values\"><c>Values</c> to be changed in the copy of the instance.</param>").ShouldBeTrue();
        generatedCode.Contains("/// <returns>The modified copy of the original instance.</returns>").ShouldBeTrue();
    }
    
    [Fact]
    public void ShouldGenerateComment()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99));";

        // When
        var output = """
                     
                                 namespace Sample
                                 {
                                     using System;
                                     
                                     [Immutype.TargetAttribute()]
                                     public record Rec(
                                         // AbcComment
                                         int val);
                                 }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe([
            "Rec { val = 99 }"
        ], generatedCode);
        
        generatedCode.Contains("/// Set <c>Val</c>. AbcComment").ShouldBeTrue();
        generatedCode.Contains("<param name=\"it\">The original instance.</param>").ShouldBeTrue();
        generatedCode.Contains("<param name=\"val\"><c>Val</c> to be changed in the copy of the instance.</param>").ShouldBeTrue();
        generatedCode.Contains("<returns>The modified copy of the original instance.</returns>").ShouldBeTrue();
    }
    
    [Fact]
    public void ShouldGenerateCommentWhenSeveralLines()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99));";

        // When
        var output = """
                     
                                 namespace Sample
                                 {
                                     using System;
                                     
                                     [Immutype.TargetAttribute()]
                                     public record Rec(
                                         // AbcComment
                                         // Xyz
                                         int val);
                                 }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe([
            "Rec { val = 99 }"
        ], generatedCode);
        
        generatedCode.Contains("/// Set <c>Val</c>. AbcComment").ShouldBeTrue();
        generatedCode.Contains("/// Xyz").ShouldBeTrue();
        generatedCode.Contains("<param name=\"it\">The original instance.</param>").ShouldBeTrue();
        generatedCode.Contains("<param name=\"val\"><c>Val</c> to be changed in the copy of the instance.</param>").ShouldBeTrue();
        generatedCode.Contains("<returns>The modified copy of the original instance.</returns>").ShouldBeTrue();
    }
    
    [Fact]
    public void ShouldGenerateCommentFromDoc()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99));";

        // When
        var output = """
                     
                                 namespace Sample
                                 {
                                     using System;
                                     
                                     [Immutype.TargetAttribute()]
                                     /// <summary>
                                     /// Som text
                                     /// </summary>
                                     /// <param name="val">AbcComment</param>                
                                     public record Rec(
                                         int val);
                                 }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe([
            "Rec { val = 99 }"
        ], generatedCode);
        
        generatedCode.Contains("/// Set <c>Val</c>. AbcComment").ShouldBeTrue();
        generatedCode.Contains("<param name=\"it\">The original instance.</param>").ShouldBeTrue();
        generatedCode.Contains("<param name=\"val\"><c>Val</c> to be changed in the copy of the instance.</param>").ShouldBeTrue();
        generatedCode.Contains("<returns>The modified copy of the original instance.</returns>").ShouldBeTrue();
    }
    
    [Fact]
    public void ShouldGenerateCommentFromDocAndSimple()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99));";

        // When
        var output = """
                     
                                 namespace Sample
                                 {
                                     using System;
                                     
                                     [Immutype.TargetAttribute()]
                                     /// <summary>
                                     /// Som text
                                     /// </summary>
                                     /// <param name="val">AbcComment</param>                
                                     public record Rec(
                                         // Xyz
                                         int val);
                                 }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe([
            "Rec { val = 99 }"
        ], generatedCode);
        
        generatedCode.Contains("/// Set <c>Val</c>. AbcComment").ShouldBeTrue();
        generatedCode.Contains("/// Xyz").ShouldBeTrue();
        generatedCode.Contains("/// <param name=\"it\">The original instance.</param>").ShouldBeTrue();
        generatedCode.Contains("/// <param name=\"val\"><c>Val</c> to be changed in the copy of the instance.</param>").ShouldBeTrue();
        generatedCode.Contains("/// <returns>The modified copy of the original instance.</returns>").ShouldBeTrue();
    }

    [Fact]
    public void ShouldGenerateCommentsFromClassMembers()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33, \"Abc\").WithVal(99).Val);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             /// <summary>
                             /// The value summary.
                             /// </summary>
                             public int Val { get; }

                             // The string comment
                             public string Str { get; }

                             public Rec(
                                 // Param comment
                                 int val,
                                 string str)
                             {
                                 Val = val;
                                 Str = str;
                             }
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("/// Set <c>Val</c>. Param comment");
        generatedCode.ShouldContain("/// The value summary.");
        generatedCode.ShouldContain("/// Set <c>Str</c>. The string comment");
        generatedCode.ShouldContain("/// <param name=\"val\"><c>Val</c> to be changed in the copy of the instance.</param>");
        generatedCode.ShouldContain("/// <returns>The modified copy of the original instance.</returns>");
    }

    [Fact]
    public void ShouldGenerateCommentsFromInitializerProperties()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec { Age = 33, Name = \"Abc\" }.WithAge(99).Age);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             /// <summary>
                             /// The age summary.
                             /// </summary>
                             public int Age { get; init; }

                             // The name comment
                             public string Name { get; init; } = string.Empty;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("/// Set <c>Age</c>. The age summary.");
        generatedCode.ShouldContain("/// Set <c>Name</c>. The name comment");
        generatedCode.ShouldContain("/// <param name=\"age\"><c>Age</c> to be changed in the copy of the instance.</param>");
        generatedCode.ShouldContain("/// <returns>The modified copy of the original instance.</returns>");
    }

    [Fact]
    public void ShouldGenerateCommentsFromFields()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99).Val);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             // The value field comment
                             public readonly int Val;

                             public Rec(int val) => Val = val;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("/// Set <c>Val</c>. The value field comment");
        generatedCode.ShouldContain("/// <param name=\"val\"><c>Val</c> to be changed in the copy of the instance.</param>");
    }

    [Fact]
    public void ShouldNotRepeatTheSameCommentLine()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99).Val);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             // Same comment
                             public int Val { get; }

                             public Rec(
                                 // Same comment
                                 int val) => Val = val;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.Split("Same comment").Length.ShouldBe(3);
        generatedCode.ShouldNotContain("/// Same comment");
    }

    [Fact]
    public void ShouldSurviveMalformedDocComment()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99).Val);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             /// <summary>
                             /// Broken <b>comment
                             /// </summary>
                             public int Val { get; }

                             public Rec(
                                 // Param comment
                                 int val) => Val = val;
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("/// Set <c>Val</c>. Param comment");
        generatedCode.ShouldContain("/// Broken <b>comment");
    }

    [Fact]
    public void ShouldReadDocParamFromConstructor()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99).Val);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             /// <param name="val">Constructor param comment</param>
                             public Rec(int val) => Val = val;

                             public int Val { get; }
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("/// Set <c>Val</c>. Constructor param comment");
        generatedCode.ShouldContain("/// <param name=\"val\"><c>Val</c> to be changed in the copy of the instance.</param>");
    }
}