// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedMember.Global
// ReSharper disable RedundantNameQualifier
// ReSharper disable CheckNamespace
// ReSharper disable ArrangeNamespaceBody
namespace Immutype.UsageScenarios.Tests.Builder
{
    using Shouldly;
    using Xunit;

    // $visible=true
    // $tag=1 Basics
    // $priority=08
    // $description=Builder
    // $header=With `Builder = true` the type gets a `ToBuilder` method and a builder class. The builder collects several changes and creates one copy on `Build`.
    // {
    [Immutype.Target(Builder = true)]
    internal record Person(string Name, int Age = 0);

    public class Builder
    {
    // }
        [Fact]
    // {
        public void Run()
        {
            var original = new Person("John", 15);
            var builder = original.ToBuilder();
            builder.Age = 42;
            builder.Name = "Bob";
            var updated = builder.Build();

            original.Age.ShouldBe(15);
            updated.Name.ShouldBe("Bob");
            updated.Age.ShouldBe(42);
        }
    // }
    }
}
