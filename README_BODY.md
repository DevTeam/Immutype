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
dotnet test Immutype.sln
```

