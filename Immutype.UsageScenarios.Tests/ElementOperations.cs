// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedMember.Global
// ReSharper disable RedundantNameQualifier
// ReSharper disable CheckNamespace
// ReSharper disable ArrangeNamespaceBody
namespace Immutype.UsageScenarios.Tests.ElementOperations
{
    using System.Linq;
    using Shouldly;
    using Xunit;

    // $visible=true
    // $tag=1 Basics
    // $priority=10
    // $description=Element operations
    // $header=For collections the generator creates `RemoveAllWhere` to remove the items matching a predicate and `Map` to apply a function to every item.
    // {
    [Immutype.Target]
    internal record Person(string Name, params int[] Scores);

    public class ElementOperations
    {
    // }
        [Fact]
    // {
        public void Run()
        {
            var person = new Person("John", 3, 7, 2)
                .RemoveAllScoresWhere(score => score < 3)
                .MapScores(score => score * 10);

            person.Scores.ShouldBe([30, 70]);
        }
    // }
    }
}
