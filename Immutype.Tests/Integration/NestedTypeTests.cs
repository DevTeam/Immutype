namespace Immutype.Tests.Integration;

public class NestedTypeTests
{
    [Fact]
    public void ShouldGenerateForANestedRecord()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Host.Item(\"John\").WithName(\"Bob\").Name);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         public static class Host
                         {
                             [Target]
                             public record Item(string Name);
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Bob"], generatedCode);
        generatedCode.ShouldContain("static partial class HostItemExtensions");
        generatedCode.ShouldContain("this global::Sample.Host.Item it");
        generatedCode.ShouldContain("Sample.Host.Item`0.g.cs");
    }

    [Fact]
    public void ShouldGenerateForANestedTypeOfAGenericHost()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Host<int>.Item(33).WithValue(99).Value);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         public static class Host<T>
                         {
                             [Target]
                             public record Item(T Value);
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("this global::Sample.Host<T>.Item it");
        generatedCode.ShouldContain("Sample.Host.Item`1.g.cs");
    }

    [Fact]
    public void ShouldKeepTheNestedTypeInsideItsNamespace()
    {
        // Given
        const string statements = "System.Console.WriteLine(Outer.Inner.CreateItem.Invoke(33).WithValue(99).Value);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         public static class Outer
                         {
                             public static class Inner
                             {
                                 [Target]
                                 public class CreateItem
                                 {
                                     public CreateItem(int value) => Value = value;

                                     public static CreateItem Invoke(int value) => new CreateItem(value);

                                     public int Value { get; }
                                 }
                             }
                         }
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["99"], generatedCode);
        generatedCode.ShouldContain("static partial class OuterInnerCreateItemExtensions");
        generatedCode.ShouldContain("this global::Sample.Outer.Inner.CreateItem it");
    }
}
