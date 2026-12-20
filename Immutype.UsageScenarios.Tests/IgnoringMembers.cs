// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedMember.Global
// ReSharper disable RedundantNameQualifier
// ReSharper disable CheckNamespace
// ReSharper disable ArrangeNamespaceBody
namespace Immutype.UsageScenarios.Tests.IgnoringMembers
{
    using Shouldly;
    using Xunit;

    // $visible=true
    // $tag=1 Basics
    // $priority=12
    // $description=Ignoring members
    // $header=A property marked with `[Immutype.Ignore]` keeps its value and gets no generated method. With `Setters = false` a class copied through an object initializer keeps only its `required` and `init` members.
    // {
    [Immutype.Target(Setters = false)]
    internal class Person
    {
        public string Name { get; init; } = "John";

        public int Age { get; set; }

        [Immutype.Ignore]
        public string Cache { get; init; } = "empty";
    }

    public class IgnoringMembers
    {
    // }
        [Fact]
    // {
        public void Run()
        {
            var person = new Person { Name = "David", Cache = "warm" }
                .WithName("Bob");

            person.Name.ShouldBe("Bob");
            person.Cache.ShouldBe("warm");
        }
    // }
    }
}
