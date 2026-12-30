<img src="Docs/Images/icon.png" width="72" height="72" alt="Immutype logo">

# Immutype

[![NuGet](https://img.shields.io/nuget/v/Immutype)](https://www.nuget.org/packages/Immutype)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
![GitHub Build](https://github.com/DevTeam/Immutype/actions/workflows/main.yml/badge.svg)

Immutype is a C# source generator that adds extension methods to records, structs, and classes marked with `[Immutype.Target]`. These methods return an updated instance and leave the original instance untouched.

## Quick start

In a C# console project, install the [Immutype NuGet package](https://www.nuget.org/packages/Immutype).

```sh
dotnet add package Immutype
```

Replace `Program.cs` with this example (C# 9 or later) and run `dotnet run`.

```csharp
using System;

var alice = new Person("Alice");
var updated = alice.AddFriends(new Person("Bob"));

Console.WriteLine(alice.Friends.Length);    // 0
Console.WriteLine(updated.Friends[0].Name); // Bob

[Immutype.Target]
internal record Person(string Name, params Person[] Friends);
```

In Visual Studio's Package Manager Console, use `Install-Package Immutype`.

## Generated methods

For instance, for the type Foo for the constructor parameter *__values__* of type ```IEnumerable<int>``` following extension methods are generated:

- ```Foo WithValues(this Foo it, params int[] values)``` - to replace values by the new ones using a method with variable number of arguments
- ```Foo WithValues(this Foo it, IEnumerable<int> values)``` - to replace values by the new ones
- ```Foo AddValues(this Foo it, params int[] values)``` - to add values using a method with variable number of arguments
- ```Foo AddValues(this Foo it, IEnumerable<int> values)``` - to add values
- ```Foo RemoveValues(this Foo it, params int[] values)``` - to remove one occurrence of every given value
- ```Foo RemoveValues(this Foo it, IEnumerable<int> values)``` - to remove one occurrence of every given value
- ```Foo RemoveAllValues(this Foo it, params int[] values)``` - to remove all occurrences of every given value
- ```Foo RemoveAllValuesWhere(this Foo it, Func<int, bool> values)``` - to remove all values matching a predicate
- ```Foo MapValues(this Foo it, Func<int, int> values)``` - to map every value by a function
- ```Foo InsertValues(this Foo it, int index, int value)``` - to insert a value at the position
- ```Foo ReplaceValues(this Foo it, int oldValue, int newValue)``` - to replace all occurrences of a value
- ```Foo ClearValues(this Foo it)``` - to clear all values

For the type Foo for the constructor parameter *__value__* of other types, like ```int```, with default value ```99``` following extension methods are generated:

- ```Foo WithValue(this Foo it, int value)``` - to replace a value by the new one
- ```Foo UpdateValue(this Foo it, Func<int, int> value)``` - to replace a value by the result of the function applied to the current one
- ```Foo WithDefaultValue(this Foo it)``` - to replace a value by the default value *__99__*

For every type marked with `[Immutype.Target]` that has at least one parameter with a default value, a single method resets all such parameters at once:

- ```Foo WithDefaults(this Foo it)``` - to replace every parameter with a default value by its default value

The extensions methods above are generating automatically for each ```public``` or ```internal``` type, like *__Foo__* marked by the attribute ```[Immutype.Target]``` in the static class named as *__FooExtensions__*. This generated class *__FooExtensions__* is static, has the same accessibility level and the same namespace like a target class *__Foo__*. A nested type is supported too: for the type *__Outer.Inner__* the methods are generated in the static class *__OuterInnerExtensions__* placed in the namespace of *__Outer__*. Each generated static extension method has two attributes:
- ```[MethodImpl(MethodImplOptions.AggressiveInlining)]``` - to encourage inlining
- ```[Pure]``` - to indicate that this method is pure, that is, it does not make any visible state changes

Immutype supports nullable reference and value types. It generates collection operations for these types.

- Arrays of the form `T[]`
- ```IEnumerable<T>```
- ```List<T>```
- ```IList<T>```
- ```IReadOnlyCollection<T>```
- ```IReadOnlyList<T>```
- ```ICollection<T>```
- ```HashSet<T>```
- ```ISet<T>```
- ```IReadOnlySet<T>```
- ```Queue<T>```
- ```Stack<T>```
- ```ImmutableList<T>```
- ```IImmutableList<T>```
- ```ImmutableArray<T>```
- ```ImmutableHashSet<T>```
- ```IImmutableSet<T>```
- ```ImmutableSortedSet<T>```
- ```ImmutableQueue<T>```
- ```IImmutableQueue<T>```
- ```ImmutableStack<T>```
- ```IImmutableStack<T>```
- ```FrozenSet<T>```

For `ImmutableSortedSet<T>` the generated methods return a sorted set with the same `KeyComparer` as the original one.

For a dictionary parameter the generated methods work with key/value pairs, so a caller writes `AddItems(("math", 5))` instead of building a whole dictionary. A pair with an existing key replaces its value.

- ```Foo WithItems(this Foo it, params (TKey Key, TValue Value)[] items)``` - to replace all pairs
- ```Foo WithItems(this Foo it, IEnumerable<(TKey Key, TValue Value)> items)``` - to replace all pairs from a sequence
- ```Foo AddItems(this Foo it, params (TKey Key, TValue Value)[] items)``` - to add pairs
- ```Foo AddItems(this Foo it, IEnumerable<(TKey Key, TValue Value)> items)``` - to add pairs from a sequence
- ```Foo UpdateItems(this Foo it, TKey key, Func<TValue, TValue> value)``` - to replace the value of the key by the result of the function applied to the current one; throws `KeyNotFoundException` when the key is missing
- ```Foo RemoveItemsKeys(this Foo it, params TKey[] items)``` - to remove pairs by their keys
- ```Foo RemoveItemsKeys(this Foo it, IEnumerable<TKey> items)``` - to remove pairs by their keys from a sequence
- ```Foo ClearItems(this Foo it)``` - to clear all pairs

These dictionary methods support `Dictionary<TKey, TValue>`, `IDictionary<TKey, TValue>`, `IReadOnlyDictionary<TKey, TValue>`, `ImmutableDictionary<TKey, TValue>`, `IImmutableDictionary<TKey, TValue>`, `ImmutableSortedDictionary<TKey, TValue>`, `ConcurrentDictionary<TKey, TValue>` and `FrozenDictionary<TKey, TValue>`.

For `ImmutableSortedDictionary<TKey, TValue>` the generated methods keep the `KeyComparer` and `ValueComparer` of the original dictionary, so an added pair whose key equals an existing key under the comparer replaces the value of that key.

## Options

The `[Immutype.Target]` attribute changes what is generated. Every property keeps the default behaviour when it is not set:

| Property | Default | Effect |
| --- | --- | --- |
| `Collections` | `true` | Generates the `Add`, `Remove`, `RemoveAll`, `RemoveAllWhere`, `Map`, `Insert` and `Replace` methods for collections and dictionaries |
| `Clear` | `true` | Generates the `Clear` and `WithDefault` methods |
| `Defaults` | `true` | Generates the `WithDefault` methods for parameters that have a default value and the `WithDefaults` method |
| `Prefix` | `"With"` | The prefix of the setter methods, for example `[Target(Prefix = "Set")]` gives `SetName` |
| `Pure` | `true` | Marks the generated methods with `[Pure]`; set to `false` when a member getter has side effects |
| `Inline` | `true` | Adds `MethodImplOptions.AggressiveInlining` to the generated methods |
| `NullGuard` | `true` | Throws `ArgumentNullException` for a null receiver and null reference arguments |
| `Setters` | `true` | Includes `set` members when a class without a constructor is copied through an object initializer; set to `false` to keep only `required` and `init` members |
| `Builder` | `false` | Generates a `ToBuilder` method and a builder class to apply several changes in one copy |

When a constructor parameter or a property is marked with `[Immutype.Ignore]`, it keeps its value and gets no generated method.

```csharp
[Immutype.Target(Prefix = "Set")]
public record Person(string Name, [Immutype.Ignore] string Cache);

person.SetName("Bob");
```

With `Builder = true` the type gets a `ToBuilder` method and a builder class, which collects changes and creates a single copy on `Build`:

```csharp
[Immutype.Target(Builder = true)]
public record Person(string Name, int Age = 0);

var builder = person.ToBuilder();
builder.Age = 16;
var updated = builder.Build();
```

## Diagnostics

When nothing is generated, the generator explains why with a warning. The most common cases come with a code fix:

| Id | Meaning | Code fix |
| --- | --- | --- |
| IMM0002 | The type is static, private or protected | — |
| IMM0003 | The type has no constructor with parameters and no settable member | Make the members `init`-only |
| IMM0004 | A constructor parameter has no property or field with the same name | Mark the parameter with `[Immutype.Ignore]` |

The text of the messages is localized. English, Russian, German, Spanish, French, Italian, Portuguese, Chinese, Japanese, Korean, Hindi, Bengali, Thai, Vietnamese, Indonesian, Arabic and Hebrew are available. The language follows the UI culture of the compiler by default, and the `ImmutypeCulture` property sets it explicitly, so the text does not depend on the culture of the build machine:

```xml
<PropertyGroup>
  <ImmutypeCulture>ru</ImmutypeCulture>
</PropertyGroup>
```

An unknown culture falls back to English. The diagnostics reference and the full list of options are in the [README](README.md).

## Compatibility

### Using the NuGet package

The published package requires Roslyn 4.3 or later. Use .NET SDK 6.0.400 or later for command-line builds, or Visual Studio 2022 17.3 or later. See the [Roslyn toolset version mapping](https://github.com/dotnet/roslyn/blob/main/docs/wiki/NuGet-packages.md#versioning).

Basic class and struct scenarios work with C# 6. Nullable reference annotations require C# 8, records require C# 9, and record structs require C# 10.

Union declarations require C# 15 and the .NET 11 SDK. See [Union types](#union-types) for an example.

Immutype runs at build time and adds no runtime dependency on the generator. Your target framework needs to provide the APIs used by the generated code, including LINQ for collection operations. Add a `System.Collections.Immutable` reference for immutable collections if your target framework requires it.

### Building Immutype from source

Install the .NET 11 SDK specified in [global.json](global.json). Run the tests from the repository root.

```sh
dotnet test Immutype.slnx
```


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

## Built with

<table>
<tr>
<td width="33%" valign="top" align="center">
  <img src="https://raw.githubusercontent.com/DevTeam/dotnet-matrix/afa683e8565b16e24b26b6df277d3244c4d50672/readme/built-with/pure-di.png" width="72" height="72" alt="Pure.DI logo">
  <h3><a href="https://github.com/DevTeam/Pure.DI">Pure.DI</a></h3>
  <p align="left">Wires the source generator's services together at compile time.</p>
  <p><a href="https://www.nuget.org/packages/Pure.DI">NuGet</a></p>
</td>
<td width="33%" valign="top" align="center">
  <img src="https://raw.githubusercontent.com/DevTeam/dotnet-matrix/afa683e8565b16e24b26b6df277d3244c4d50672/readme/built-with/csharp-interactive.png" width="72" height="72" alt="CSharp Interactive logo">
  <h3><a href="https://github.com/DevTeam/csharp-interactive">CSharp Interactive</a></h3>
  <p align="left">Automates builds, tests, and NuGet packaging across Roslyn versions.</p>
  <p><a href="https://www.nuget.org/packages/CSharpInteractive">NuGet</a></p>
</td>
<td width="33%" valign="top" align="center">
  <img src="https://raw.githubusercontent.com/DevTeam/dotnet-matrix/afa683e8565b16e24b26b6df277d3244c4d50672/readme/built-with/ai-client.svg" width="72" height="72" alt="AI Client logo">
  <h3><a href="https://github.com/DevTeam/AI.Client">AI Client</a></h3>
  <p align="left">Supports development with AI chat and MCP tools.</p>
  <p><a href="https://ai.dev-team.org/">Website</a></p>
</td>
</tr>
</table>
