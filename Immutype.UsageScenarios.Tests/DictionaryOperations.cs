// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedMember.Global
// ReSharper disable RedundantNameQualifier
// ReSharper disable CheckNamespace
// ReSharper disable ArrangeNamespaceBody
namespace Immutype.UsageScenarios.Tests.DictionaryOperations
{
    using System.Collections.Generic;
    using Shouldly;
    using Xunit;

    // $visible=true
    // $tag=1 Basics
    // $priority=11
    // $description=Dictionary operations
    // $header=The dictionary methods also accept sequences of pairs and keys, and `UpdateItems` changes the value of a key by a function.
    // {
    [Immutype.Target]
    internal record Person(string Name, Dictionary<string, int> Scores);

    public class DictionaryOperations
    {
    // }
        [Fact]
    // {
        public void Run()
        {
            IEnumerable<(string Key, int Value)> pairs = new[] { ("math", 5), ("art", 4) };
            var person = new Person("John", new Dictionary<string, int>())
                .WithScores(pairs)
                .UpdateScores("math", score => score + 1);

            person.Scores["math"].ShouldBe(6);
            person.Scores["art"].ShouldBe(4);
        }
    // }
    }
}
