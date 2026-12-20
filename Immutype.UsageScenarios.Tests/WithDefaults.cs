// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedMember.Global
// ReSharper disable RedundantNameQualifier
// ReSharper disable CheckNamespace
// ReSharper disable ArrangeNamespaceBody
namespace Immutype.UsageScenarios.Tests.WithDefaults
{
    using Shouldly;
    using Xunit;

    // $visible=true
    // $tag=1 Basics
    // $priority=09
    // $description=Resetting all defaults
    // $header=The `WithDefaults` method resets every parameter that has a default value in one copy.
    // {
    [Immutype.Target]
    internal readonly record struct Person(string Name = "John", int Age = 17);

    public class WithDefaults
    {
    // }
        [Fact]
    // {
        public void Run()
        {
            var person = new Person("David", 15).WithDefaults();

            person.Name.ShouldBe("John");
            person.Age.ShouldBe(17);
        }
    // }
    }
}
