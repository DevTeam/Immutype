namespace Immutype.Tests.Integration;

public class SemanticModelTests
{
    [Fact]
    public void ShouldNotTreatACustomTypeNamedListAsACollection()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(new MyApp.List<int> { 1, 2 }).WithVals(new MyApp.List<int> { 3 }).vals.Count);";

        // When
        var output = """
                     namespace MyApp
                     {
                         public class List<T> : System.Collections.Generic.List<T> { }
                     }

                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(MyApp.List<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["1"], generatedCode);
        generatedCode.ShouldContain("WithVals");
        generatedCode.ShouldNotContain("AddVals");
    }

    [Fact]
    public void ShouldTreatTheSystemListAsACollection()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new System.Collections.Generic.List<int> { 1 }).AddVals(2).vals));";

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
        output.ShouldBe(["1,2"], generatedCode);
        generatedCode.ShouldContain("AddVals");
    }

    [Fact]
    public void ShouldUseTheDeclaredMemberCasing()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(33, \"abc\").WithText(\"xyz\").Value);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public class Rec
                         {
                             public Rec(int vALUE, string text)
                             {
                                 Value = vALUE;
                                 Text = text;
                             }

                             public int Value { get; }

                             public string Text { get; }
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["33"], generatedCode);
        generatedCode.ShouldContain("it.Value");
    }
}
