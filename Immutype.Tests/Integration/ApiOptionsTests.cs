namespace Immutype.Tests.Integration;

public class ApiOptionsTests
{
    [Fact]
    public void ShouldGenerateMethodsAndSkipContractsWhenApiIsDisabled()
    {
        // Given
        // The contracts are suppressed when the attributes come from another assembly, for example
        // a shared API package, so the test defines the attribute itself.
        const string statements = "System.Console.WriteLine(new Rec(33).WithVal(99));";

        // When
        var output = """
                     namespace Immutype
                     {
                         public class TargetAttribute : System.Attribute { }
                     }

                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int val);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            ImmutypeApi = "false",
            Statements = statements
        });

        // Then
        output.ShouldBe(["Rec { val = 99 }"], generatedCode);
        generatedCode.ShouldContain("WithVal");
        generatedCode.ShouldNotContain("Immutype.Components.Contracts.g.cs");
        generatedCode.ShouldNotContain("TargetAttribute");
    }

    [Fact]
    public void ShouldGenerateContractsWhenApiIsEnabled()
    {
        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int val);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            ImmutypeApi = "true",
            Statements = "System.Console.WriteLine(new Rec(33).WithVal(99));"
        });

        // Then
        output.ShouldBe(["Rec { val = 99 }"], generatedCode);
        generatedCode.ShouldContain("Immutype.Components.Contracts.g.cs");
        generatedCode.ShouldContain("WithVal");
    }
}
