
## Usage Scenarios

- Basics
  - [Sample scenario](#sample-scenario)
  - [Array](#array)
  - [Applying defaults](#applying-defaults)
  - [Clearing](#clearing)
  - [Immutable collection](#immutable-collection)
  - [Removing](#removing)
  - [Generic types](#generic-types)
  - [Nullable collection](#nullable-collection)
  - [Set](#set)
  - [Record with constructor](#record-with-constructor)
  - [Explicit constructor choice](#explicit-constructor-choice)
  - [Union types](#union-types)
  - [Builder](#builder)
  - [Resetting all defaults](#resetting-all-defaults)
  - [Element operations](#element-operations)
  - [Dictionary operations](#dictionary-operations)
  - [Ignoring members](#ignoring-members)

### Sample scenario



``` CSharp
[Immutype.Target]
internal record Person(
    string Name,
    bool HasPassport = true,
    int Age = 0,
    ImmutableArray<Person> Friends = default);

public class SampleScenario
{
    public void Run()
    {
        var john = new Person("John", false, 15)
            .AddFriends(
                new Person("David").WithAge(16),
                new Person("James").WithAge(17)
                    .WithFriends(new Person("Tyler").WithAge(16)));
            
        john.Friends.Length.ShouldBe(2);

        john = john.WithAge(16).WithDefaultHasPassport();
        john.Age.ShouldBe(16);
        john.HasPassport.ShouldBeTrue();

        john = john.AddFriends(
            new Person("Daniel").WithAge(17),
            new Person("Sophia").WithAge(18));
        
        john.Friends.Length.ShouldBe(4);
            
        john = john.RemoveFriends(new Person("David").WithAge(16));

        john.Friends.Length.ShouldBe(3);
    }
}
```



### Array



``` CSharp
[Immutype.Target]
internal readonly record struct Person(string Name, int Age = 0, params Person[] Friends);

public class Array
{ 
    public void Run()
    {
        var john = new Person("John")
            .WithAge(15)
            .AddFriends(new Person("David").WithAge(16))
            .AddFriends(
                new Person("James"),
                new Person("Daniel").WithAge(17));
        
        john.Friends.Length.ShouldBe(3);
    }
}
```



### Applying defaults



``` CSharp
[Immutype.Target]
internal readonly record struct Person(string Name = "John", int Age = 17);

public class ApplyingDefaults
{
    public void Run()
    {
        var john = new Person("David", 15)
            .WithDefaultAge()
            .WithDefaultName();
        
        john.Name.ShouldBe("John");
        john.Age.ShouldBe(17);
    }
}
```



### Clearing



``` CSharp
[Immutype.Target]
internal readonly record struct Person(
    string Name,
    int Age = 0,
    params Person[] Friends);

public class Clearing
{
    public void Run()
    {
        var john = new Person("John",15, new Person("David").WithAge(16))
            .AddFriends(new Person("James"));

        john = john.ClearFriends();
        
        john.Friends.Length.ShouldBe(0);
    }
}
```



### Immutable collection



``` CSharp
[Immutype.Target]
internal readonly struct Person
{
    public readonly string Name;
    public readonly int Age;
    public readonly IImmutableList<Person> Friends;

    public Person(
        string name,
        int age = 0,
        IImmutableList<Person>? friends = null)
    {
        Name = name;
        Age = age;
        Friends = friends ?? ImmutableList<Person>.Empty;
    }
}

public class ImmutableCollection
{
    public void Run()
    {
        var john = new Person("John",15)
            .WithFriends(
                new Person("David").WithAge(16),
                new Person("James").WithAge(17))
            .AddFriends(
                new Person("David").WithAge(22));
        
        john.Friends.Count.ShouldBe(3);
    }
}
```



### Removing



``` CSharp
[Immutype.Target]
internal readonly record struct Person(
    string Name,
    int Age = 0,
    params Person[] Friends);

public class Removing
{
    public void Run()
    {
        var john = new Person("John",15, new Person("David").WithAge(16))
            .AddFriends(new Person("James"));

        john = john.RemoveFriends(new Person("James"));
        
        john.Friends.Length.ShouldBe(1);
    }
}
```



### Generic types

It is possible to use generic types including any generic constraints.

``` CSharp
[Immutype.Target]
internal record Person<TAge>(string Name, TAge Age = default, IEnumerable<Person<TAge>>? Friends = null) 
    where TAge : struct;

public class GenericTypes
{ 
    public void Run()
    {
        var john = new Person<int>("John")
            .WithAge(15)
            .WithFriends(new Person<int>("David").WithAge(16))
            .AddFriends(
                new Person<int>("James"),
                new Person<int>("Daniel").WithAge(17));
        
        john.Friends?.Count().ShouldBe(3);
    }
}
```



### Nullable collection



``` CSharp
[Immutype.Target]
internal record Person(
    string Name,
    int? Age = null,
    ICollection<Person>? Friends = null);

public class NullableCollection
{
    public void Run()
    {
        var john = new Person("John",15)
            .AddFriends(
                new Person("David").WithAge(16),
                new Person("James").WithAge(17)
                    .WithFriends(new Person("Tyler").WithAge(16)));
        
        john.Friends?.Count.ShouldBe(2);
    }
}
```



### Set



``` CSharp
[Immutype.Target]
internal record Person(
    string Name,
    int Age = 0,
    ISet<Person>? Friends = null);

public class Set
{
    public void Run()
    {
        var john = new Person("John",15)
            .AddFriends(
                new Person("David").WithAge(16),
                new Person("David").WithAge(16),
                new Person("James").WithAge(17)
                    .WithFriends(new Person("Tyler").WithAge(16)));
        
        john.Friends?.Count.ShouldBe(2);
    }
}
```



### Record with constructor



``` CSharp
[Immutype.Target]
internal record Person
{
    public Person(
        string name,
        int? age = null,
        ICollection<Person>? friends = null)
    {
        Name = name;
        Age = age;
        Friends = friends;
    }

    public string Name { get; }

    public int? Age { get; }

    public ICollection<Person>? Friends { get; }

    public void Deconstruct(
        out string name,
        out int? age,
        out ICollection<Person>? friends)
    {
        name = Name;
        age = Age;
        friends = Friends;
    }
}

public class RecordWithConstructor
{
    public void Run()
    {
        var john = new Person("John",15)
            .WithFriends(
                new Person("David").WithAge(16),
                new Person("James").WithAge(17)
                    .WithFriends(new Person("Tyler").WithAge(16)));
        
        john.Friends?.Count.ShouldBe(2);
    }
}
```



### Explicit constructor choice



``` CSharp
[Immutype.Target]
internal readonly struct Person
{
    public readonly string Name;
    public readonly int Age;
    public readonly IImmutableList<Person> Friends;

    // You can explicitly select a constructor by marking it with the [Immutype.Target] attribute
    [Immutype.Target]
    public Person(
        string name,
        int age = 0,
        IImmutableList<Person>? friends = null)
    {
        Name = name;
        Age = age;
        Friends = friends ?? ImmutableList<Person>.Empty;
    }
    
    public Person(
        string name,
        int age,
        IImmutableList<Person>? friends,
        int someArg = 99)
    {
        Name = name;
        Age = age;
        Friends = friends ?? ImmutableList<Person>.Empty;
    }
}

public class ExplicitConstructorChoice
{
    public void Run()
    {
        var john = new Person("John",15)
            .WithFriends(
                new Person("David").WithAge(16),
                new Person("James").WithAge(17))
            .AddFriends(
                new Person("David").WithAge(22));
        
        john.Friends.Count.ShouldBe(3);
    }
}
```



### Union types

Mark a union with `[Immutype.Target]` to generate a `WithValue` overload for each case type. A union can also be a record parameter, where the usual `With` method accepts its case types through C# union conversions.

``` CSharp
[Immutype.Target]
internal union Contact(string, long);

[Immutype.Target]
internal record Person(string Name, Contact PreferredContact);

public class Union
{
    public void Run()
    {
        Contact email = "alice@example.com";
        var phone = email.WithValue(123456789L);
        var alice = new Person("Alice", email);
        var updated = alice.WithPreferredContact(123456789L);

        (email is "alice@example.com").ShouldBeTrue();
        (phone is 123456789L).ShouldBeTrue();
        (phone.WithValue("alice@example.com") is "alice@example.com").ShouldBeTrue();
        (alice.PreferredContact is "alice@example.com").ShouldBeTrue();
        (updated.PreferredContact is 123456789L).ShouldBeTrue();
        updated.Name.ShouldBe("Alice");
    }
}
```



### Builder

With `Builder = true` the type gets a `ToBuilder` method and a builder class. The builder collects several changes and creates one copy on `Build`.

``` CSharp
[Immutype.Target(Builder = true)]
internal record Person(string Name, int Age = 0);

public class Builder
{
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
```



### Resetting all defaults

The `WithDefaults` method resets every parameter that has a default value in one copy.

``` CSharp
[Immutype.Target]
internal readonly record struct Person(string Name = "John", int Age = 17);

public class WithDefaults
{
    public void Run()
    {
        var person = new Person("David", 15).WithDefaults();

        person.Name.ShouldBe("John");
        person.Age.ShouldBe(17);
    }
```



### Element operations

For collections the generator creates `RemoveAllWhere` to remove the items matching a predicate and `Map` to apply a function to every item.

``` CSharp
[Immutype.Target]
internal record Person(string Name, params int[] Scores);

public class ElementOperations
{
    public void Run()
    {
        var person = new Person("John", 3, 7, 2)
            .RemoveAllScoresWhere(score => score < 3)
            .MapScores(score => score * 10);

        person.Scores.ShouldBe([30, 70]);
    }
```



### Dictionary operations

The dictionary methods also accept sequences of pairs and keys, and `UpdateItems` changes the value of a key by a function.

``` CSharp
[Immutype.Target]
internal record Person(string Name, Dictionary<string, int> Scores);

public class DictionaryOperations
{
    public void Run()
    {
        IEnumerable<(string Key, int Value)> pairs = new[] { ("math", 5), ("art", 4) };
        var person = new Person("John", new Dictionary<string, int>())
            .WithScores(pairs)
            .UpdateScores("math", score => score + 1);

        person.Scores["math"].ShouldBe(6);
        person.Scores["art"].ShouldBe(4);
    }
```



### Ignoring members

A property marked with `[Immutype.Ignore]` keeps its value and gets no generated method. With `Setters = false` a class copied through an object initializer keeps only its `required` and `init` members.

``` CSharp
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
    public void Run()
    {
        var person = new Person { Name = "David", Cache = "warm" }
            .WithName("Bob");

        person.Name.ShouldBe("Bob");
        person.Cache.ShouldBe("warm");
    }
```

