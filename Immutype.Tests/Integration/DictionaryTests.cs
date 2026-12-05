namespace Immutype.Tests.Integration;

public class DictionaryTests
{
    [Fact]
    public void ShouldAddPairsToADictionary()
    {
        // Given
        const string statements = """
                                  var rec = new Rec(new Dictionary<string, int> { ["math"] = 5 }).AddItems(("art", 4));
                                  System.Console.WriteLine(string.Join(',', rec.items.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}")));
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using System.Linq;
                         using Immutype;

                         [Target]
                         public record Rec(Dictionary<string, int> items);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["art=4,math=5"], generatedCode);
        generatedCode.ShouldContain("AddItems");
    }

    [Fact]
    public void ShouldReplaceAValueOfAnExistingKey()
    {
        // Given
        const string statements = """
                                  var rec = new Rec(new Dictionary<string, int> { ["math"] = 5 }).AddItems(("math", 6));
                                  System.Console.WriteLine(rec.items["math"]);
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using Immutype;

                         [Target]
                         public record Rec(Dictionary<string, int> items);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["6"], generatedCode);
    }

    [Fact]
    public void ShouldRemoveKeys()
    {
        // Given
        const string statements = """
                                  var rec = new Rec(new Dictionary<string, int> { ["math"] = 5, ["art"] = 4 }).RemoveItemsKeys("math");
                                  System.Console.WriteLine(string.Join(',', rec.items.Keys));
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using Immutype;

                         [Target]
                         public record Rec(Dictionary<string, int> items);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["art"], generatedCode);
    }

    [Fact]
    public void ShouldKeepAnImmutableDictionary()
    {
        // Given
        const string statements = """
                                  var rec = new Rec(ImmutableDictionary<string, int>.Empty).AddItems(("math", 5)).ClearItems();
                                  System.Console.WriteLine(rec.items.Count);
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using System.Collections.Immutable;
                         using Immutype;

                         [Target]
                         public record Rec(ImmutableDictionary<string, int> items);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["0"], generatedCode);
        generatedCode.ShouldContain("ImmutableDictionary.CreateRange<string, int>");
    }

    [Fact]
    public void ShouldKeepAFrozenDictionary()
    {
        // Given
        const string statements = """
                                  var rec = new Rec(System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(new Dictionary<string, int> { ["math"] = 5 })).AddItems(("art", 4));
                                  System.Console.WriteLine(rec.items.Count);
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using System.Collections.Frozen;
                         using Immutype;

                         [Target]
                         public record Rec(FrozenDictionary<string, int> items);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["2"], generatedCode);
        generatedCode.ShouldContain("ToFrozenDictionary");
    }

    [Fact]
    public void ShouldNotTreatACustomTypeNamedDictionaryAsADictionary()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(new MyApp.Dictionary()).WithItems(new MyApp.Dictionary()).items.GetType().Name);";

        // When
        var output = """
                     namespace MyApp
                     {
                         public class Dictionary { }
                     }

                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(MyApp.Dictionary items);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["Dictionary"], generatedCode);
        generatedCode.ShouldNotContain("AddItems");
    }
}
