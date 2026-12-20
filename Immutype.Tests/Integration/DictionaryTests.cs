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
    public void ShouldUpdateAValueByKey()
    {
        // Given
        const string statements = """
                                  var rec = new Rec(new Dictionary<string, int> { ["math"] = 5 }).UpdateItems("math", value => value + 1);
                                  System.Console.WriteLine(rec.items["math"]);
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
        output.ShouldBe(["6", "math"], generatedCode);
        generatedCode.ShouldContain("UpdateItems");
    }

    [Fact]
    public void ShouldThrowForAMissingKeyWhenUpdating()
    {
        // Given
        const string statements = """
                                  try
                                  {
                                      new Rec(new Dictionary<string, int>()).UpdateItems("math", value => value);
                                  }
                                  catch (KeyNotFoundException)
                                  {
                                      System.Console.WriteLine("missing");
                                  }
                                  try
                                  {
                                      new Rec(new Dictionary<string, int> { ["math"] = 5 }).UpdateItems("math", null);
                                  }
                                  catch (ArgumentNullException error)
                                  {
                                      System.Console.WriteLine(error.ParamName);
                                  }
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
        output.ShouldBe(["missing", "__value"], generatedCode);
    }

    [Fact]
    public void ShouldAcceptSequencePairsAndKeys()
    {
        // Given
        const string statements = """
                                  IEnumerable<(string Key, int Value)> pairs = new[] { ("a", 1), ("b", 2) };
                                  IEnumerable<string> keys = new[] { "a" };
                                  var rec = new Rec(new Dictionary<string, int> { ["math"] = 5 }).WithItems(pairs);
                                  System.Console.WriteLine(string.Join(',', rec.items.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}")));
                                  rec = rec.AddItems(pairs).RemoveItemsKeys(keys);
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
        output.ShouldBe(["a=1,b=2", "b=2"], generatedCode);
        generatedCode.ShouldContain("IEnumerable<(string Key, int Value)> items");
        generatedCode.ShouldContain("IEnumerable<string> items");
    }

    [Fact]
    public void ShouldKeepSortedAndConcurrentDictionaries()
    {
        // Given
        const string statements = """
                                  var sorted = new Rec(ImmutableSortedDictionary<string, int>.Empty).AddItems(("a", 1)).AddItems(("b", 2));
                                  System.Console.WriteLine(string.Join(',', sorted.items.Keys));
                                  var concurrent = new ConcurrentRec(new System.Collections.Concurrent.ConcurrentDictionary<string, int>()).AddItems(("a", 1));
                                  System.Console.WriteLine(concurrent.items["a"]);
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
                         public record Rec(ImmutableSortedDictionary<string, int> items);

                         [Target]
                         public record ConcurrentRec(System.Collections.Concurrent.ConcurrentDictionary<string, int> items);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["a,b", "1"], generatedCode);
        generatedCode.ShouldContain("ImmutableSortedDictionary.CreateRange<string, int>");
        generatedCode.ShouldContain("new global::System.Collections.Concurrent.ConcurrentDictionary<string, int>");
    }

    [Fact]
    public void ShouldKeepComparersOfAnImmutableSortedDictionary()
    {
        // Given
        const string statements = """
                                  var original = ImmutableSortedDictionary.Create<string, int>(StringComparer.OrdinalIgnoreCase, EqualityComparer<int>.Default).SetItem("a", 1);
                                  var rec = new Rec(original);
                                  var added = rec.AddItems(("A", 2), ("B", 3));
                                  System.Console.WriteLine(string.Join(',', added.items.Select(pair => $"{pair.Key}={pair.Value}")));
                                  System.Console.WriteLine(added.items.KeyComparer.Equals(StringComparer.OrdinalIgnoreCase));
                                  System.Console.WriteLine(added.items.ValueComparer.Equals(EqualityComparer<int>.Default));
                                  var updated = rec.UpdateItems("A", value => value + 10);
                                  System.Console.WriteLine(updated.items["a"]);
                                  System.Console.WriteLine(updated.items.KeyComparer.Equals(StringComparer.OrdinalIgnoreCase));
                                  var cleared = rec.ClearItems();
                                  System.Console.WriteLine(cleared.items.Count);
                                  System.Console.WriteLine(cleared.items.KeyComparer.Equals(StringComparer.OrdinalIgnoreCase));
                                  System.Console.WriteLine(cleared.items.ValueComparer.Equals(EqualityComparer<int>.Default));
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using System.Collections.Immutable;
                         using System.Linq;
                         using Immutype;

                         [Target]
                         public record Rec(ImmutableSortedDictionary<string, int> items);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["a=2,B=3", "True", "True", "11", "True", "0", "True", "True"], generatedCode);
        generatedCode.ShouldContain("KeyComparer");
        generatedCode.ShouldContain("ValueComparer");
    }

    [Fact]
    public void ShouldKeepTheKeyComparerOfANullableImmutableSortedDictionary()
    {
        // Given
        const string statements = """
                                  var rec = new Rec(null);
                                  var added = rec.AddItems(("A", 1));
                                  System.Console.WriteLine(added.items!["A"]);
                                  System.Console.WriteLine(added.items!.KeyComparer.Equals(Comparer<string>.Default));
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
                         public record Rec(ImmutableSortedDictionary<string, int>? items);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            NullableContextOptions = Microsoft.CodeAnalysis.NullableContextOptions.Enable,
            Statements = statements
        });

        // Then
        output.ShouldBe(["1", "True"], generatedCode);
        generatedCode.ShouldContain("ImmutableSortedDictionary<string, int>.Empty");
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
