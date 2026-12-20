namespace Immutype.Tests.Integration;

public class SequenceTests
{
    [Fact]
    public void ShouldRemoveOneOccurrence()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {3, 1, 3, 2, 2}).RemoveVals(1).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["3,3,2,2"], generatedCode);
    }

    [Fact]
    public void ShouldRemoveEveryOccurrence()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {3, 1, 3, 2, 2}).RemoveAllVals(3, 2).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["1"], generatedCode);
    }

    [Fact]
    public void ShouldInsertAnItem()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {3, 1, 2}).InsertVals(1, 9).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["3,9,1,2"], generatedCode);
    }

    [Fact]
    public void ShouldReplaceEveryOccurrence()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(new[] {3, 1, 3, 2}).ReplaceVals(3, 9).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["9,1,9,2"], generatedCode);
    }

    [Fact]
    public void ShouldKeepAnImmutableCollection()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(ImmutableList.Create(1, 2)).RemoveVals(1).InsertVals(0, 0).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Immutable;
                         using Immutype;

                         [Target]
                         public record Rec(ImmutableList<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["0,2"], generatedCode);
        generatedCode.ShouldContain("ImmutableList.CreateRange<int>");
    }

    [Fact]
    public void ShouldKeepAnImmutableHashSet()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(ImmutableHashSet.Create(1, 2)).AddVals(2, 3).RemoveVals(1).vals.OrderBy(val => val)));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Linq;
                         using System.Collections.Immutable;
                         using Immutype;

                         [Target]
                         public record Rec(ImmutableHashSet<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["2,3"], generatedCode);
        generatedCode.ShouldContain("ImmutableHashSet.CreateRange<int>");
    }

    [Fact]
    public void ShouldKeepAnImmutableSortedSet()
    {
        // Given
        const string statements = "System.Console.WriteLine(string.Join(',', new Rec(ImmutableSortedSet.Create(3, 1)).AddVals(2).vals));";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Immutable;
                         using Immutype;

                         [Target]
                         public record Rec(ImmutableSortedSet<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["1,2,3"], generatedCode);
        generatedCode.ShouldContain("ImmutableSortedSet.CreateRange<int>");
    }

    [Fact]
    public void ShouldKeepTheComparerOfAnImmutableSortedSet()
    {
        // Given
        const string statements = """
                                  var descending = System.Collections.Generic.Comparer<int>.Create((left, right) => right.CompareTo(left));
                                  var original = ImmutableSortedSet.Create(descending, 1, 3);
                                  var rec = new Rec(original);
                                  var added = rec.AddVals(2);
                                  System.Console.WriteLine(string.Join(',', added.vals));
                                  System.Console.WriteLine(added.vals.KeyComparer.Equals(descending));
                                  var mapped = rec.MapVals(val => val * 10);
                                  System.Console.WriteLine(string.Join(',', mapped.vals));
                                  System.Console.WriteLine(mapped.vals.KeyComparer.Equals(descending));
                                  var cleared = rec.ClearVals();
                                  System.Console.WriteLine(cleared.vals.Count);
                                  System.Console.WriteLine(cleared.vals.KeyComparer.Equals(descending));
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
                         public record Rec(ImmutableSortedSet<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["3,2,1", "True", "30,10", "True", "0", "True"], generatedCode);
        generatedCode.ShouldContain("ImmutableSortedSet.CreateRange<int>");
        generatedCode.ShouldContain("KeyComparer");
    }

    [Fact]
    public void ShouldKeepTheComparerOfAnImmutableSortedSetInWith()
    {
        // Given
        const string statements = """
                                  var descending = System.Collections.Generic.Comparer<int>.Create((left, right) => right.CompareTo(left));
                                  var rec = new Rec(ImmutableSortedSet.Create(descending, 1, 2));
                                  var with = rec.WithVals(3, 4);
                                  System.Console.WriteLine(string.Join(',', with.vals));
                                  System.Console.WriteLine(with.vals.KeyComparer.Equals(descending));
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
                         public record Rec(ImmutableSortedSet<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["4,3", "True"], generatedCode);
        generatedCode.ShouldContain("KeyComparer");
    }

    [Fact]
    public void ShouldKeepAFrozenSet()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(System.Collections.Frozen.FrozenSet.ToFrozenSet(new[] {1, 2})).AddVals(3).vals.Count);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Frozen;
                         using Immutype;

                         [Target]
                         public record Rec(FrozenSet<int> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["3"], generatedCode);
        generatedCode.ShouldContain("FrozenSet.ToFrozenSet<int>");
    }

    [Fact]
    public void ShouldKeepAReadOnlySet()
    {
        // Given
        const string statements = "System.Console.WriteLine(new Rec(new System.Collections.Generic.HashSet<string> {\"a\"}).AddVals(\"b\").vals.Count);";

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using System.Collections.Generic;
                         using Immutype;

                         [Target]
                         public record Rec(IReadOnlySet<string> vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["2"], generatedCode);
        generatedCode.ShouldContain("AddVals");
    }

    [Fact]
    public void ShouldNotChangeTheOriginalInstance()
    {
        // Given
        const string statements = """
                                  var original = new Rec(new[] {1, 2});
                                  var updated = original.RemoveVals(1).AddVals(3);
                                  System.Console.WriteLine(string.Join(',', original.vals));
                                  System.Console.WriteLine(string.Join(',', updated.vals));
                                  """;

        // When
        var output = """
                     namespace Sample
                     {
                         using System;
                         using Immutype;

                         [Target]
                         public record Rec(int[] vals);
                     }
                     """.Run(out var generatedCode, new RunOptions
        {
            Statements = statements
        });

        // Then
        output.ShouldBe(["1,2", "2,3"], generatedCode);
    }
}
