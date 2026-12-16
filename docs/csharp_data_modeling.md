# C# Data Modeling Guide

This guide covers how we model data in C#: domain types, DTOs, unions, and serialization. Where a rule has a reason, the reason is stated so exceptions can be judged sensibly.

The general coding guidelines in [AGENTS.md](../AGENTS.md) apply to all code, including the code referenced here. The working examples live in the repo:

| Example | Shows |
| --- | --- |
| [Person.cs](../libs/ExampleLib/Person.cs) | A domain type with invariants: private constructor, `Create`, members on the type, and a `PersonExt` class for collections |
| [PersonDto.cs](../libs/ExampleLib/PersonDto.cs) | A DTO and its mapping to and from `Person` |
| [Circle.cs](../libs/ExampleLib/Drawing/Circle.cs), [Rect.cs](../libs/ExampleLib/Drawing/Rect.cs), [Label.cs](../libs/ExampleLib/Drawing/Label.cs) | Domain types without invariants |
| [CircleDto.cs](../libs/ExampleLib/Drawing/CircleDto.cs), [RectDto.cs](../libs/ExampleLib/Drawing/RectDto.cs), [LabelDto.cs](../libs/ExampleLib/Drawing/LabelDto.cs) | Their DTOs |
| [Shape.cs](../libs/ExampleLib/Drawing/Shape.cs), [Drawable.cs](../libs/ExampleLib/Drawing/Drawable.cs) | Two domain unions sharing `Circle`; `Shape.Describe` matching over a union |
| [ShapeDto.cs](../libs/ExampleLib/Drawing/ShapeDto.cs), [DrawableDto.cs](../libs/ExampleLib/Drawing/DrawableDto.cs) | Their DTO unions and mapping |
| [JsonOptions.cs](../libs/CsDepot/JsonOptions.cs) | The shared serializer options |
| [UnionBase.cs](../libs/FnUtil/UnionBase.cs) | The base class of every union: the value, null rejection and equality |
| [UnionJsonConverter.cs](../libs/FnUtil/UnionJsonConverter.cs) | The JSON converter that reads and writes every DTO union |
| [TaggedJson.cs](../libs/FnUtil/TaggedJson.cs), [OptionJsonConverter.cs](../libs/FnUtil/OptionJsonConverter.cs), [ResultJsonConverter.cs](../libs/FnUtil/ResultJsonConverter.cs) | How `Option<T>` and `Result<TSuccess, TError>` are serialized |
| [UnionConventions.cs](../libs/CsDepot/UnionConventions.cs) | The union convention checks run by every assembly that defines unions |
| [UnionRegistration.spec.cs](../libs/ExampleLib.Tests/UnionRegistration.spec.cs) | The per-assembly registration test |
| [Person.spec.cs](../libs/ExampleLib.Tests/Person.spec.cs), [PersonDto.spec.cs](../libs/ExampleLib.Tests/PersonDto.spec.cs) | Domain type and DTO tests |
| [Shape.spec.cs](../libs/ExampleLib.Tests/Drawing/Shape.spec.cs), [ShapeDto.spec.cs](../libs/ExampleLib.Tests/Drawing/ShapeDto.spec.cs) | Domain union and DTO union tests |

## 1. Two kinds of type

Every data type is one of two kinds, and the two follow different rules:

| | Domain type | DTO |
| --- | --- | --- |
| Models | The problem: people, shapes, protocol values | A wire format: the JSON a service sends or stores |
| Name | The concept (`Person`) | The concept plus `Dto` (`PersonDto`) |
| Invariants | Enforced. Every instance is valid. | None. Any well-formed JSON deserializes. |
| Members | Factories, constants and pure operations live on the type | Data only |
| Serialized | Never | Always the thing that is serialized |

The two meet at the boundary. Incoming JSON deserializes into a DTO, and the DTO's `ToDomain` maps it into a domain type, validating as it goes. Outgoing data maps from the domain type with `FromDomain`, then serializes. Validation happens once, at that boundary, and every domain value after it is valid.

Domain types never reference DTOs, so the problem model does not depend on any wire format. DTOs reference their domain types only in their mapping code.

## 2. Rules for every type

- Data types are `sealed record class` types. Do not use `record struct`, because `default(T)` bypasses `required` and constructors and yields null reference-type fields.
- All records are `sealed` unless they are deliberately a base type (a union).
- Records are immutable. Properties have `get` and `init` (or `private init`) accessors only. Operations never mutate their inputs; "modifying" operations return a new instance made with a `with` expression.
- Optional values are `Option<T>`, never `T?`. Operations that can fail return `Result<TSuccess, TError>`. Compose them with FnUtil's `Bind`, `MapSuccess`, `Map` and `Match`.
- Use `decimal` for money and other exact quantities. Use `double` only for measurements where floating point is acceptable.

### 2.1 Nominal vs. positional records

| Use | For |
| --- | --- |
| **Nominal** records (named properties) | Domain entities, DTOs, anything with two or more fields, and every type with invariants |
| **Positional** records | Single-value wrappers without invariants (union cases, strongly typed IDs) and small value-like types whose parameters have distinct types, so that argument-order mistakes cannot compile |

Reasons for nominal as the default: call sites are self-documenting, adding or reordering a field cannot silently change the meaning of existing code, and attributes sit directly on properties. A positional record's primary constructor is public, so a type with invariants is always nominal.

## 3. Domain types

### 3.1 Members live on the type

A domain type carries its own behavior. Static factories (`Create`), constants, static instances, and pure instance methods are members of the record, so callers write `Person.Create(...)`, `circle.Area` and `person.WithLastName(...)`. Order them as AGENTS.md describes.

- A cheap derived value with no arguments may be a get-only computed property (`circle.Area`, `person.FullName`). Anything that takes arguments, can fail, or does real work is a method.
- An operation on a type that cannot be given members goes in a static `<Type>Ext` class, declared as an extension method in the same file as the type it concerns. These types are collections (`IEnumerable<Person>`, in `PersonExt.FindByLastName`), delegates, and types from other assemblies.
- Stateful components that must own resources (native handles, connections, channels) are a separate category, not data types. Keep them small, and keep their domain logic in domain types.

### 3.2 Types without invariants

When every combination of property values is valid, the type **may** be publicly constructible with `required` `{ get; init; }` properties, or positional when section 2.1 allows. See [Circle.cs](../libs/ExampleLib/Drawing/Circle.cs).

It may instead follow the pattern in section 3.3: a private constructor and a static factory method, even though the factory cannot fail.
Reasons to choose this include giving the construction a name (`Order.Create(id)`), and being able to add an invariant later without changing every call site.
Whether the factory returns the type itself or a `Result<T, string>` is the author's choice.
Return a `Result` when an invariant is likely to be added, so that adding it changes no signatures.

### 3.3 Types with invariants

When some values are invalid, make invalid instances impossible to create. See [Person.cs](../libs/ExampleLib/Person.cs).

1. Declare a **private constructor** that takes every property value as a parameter. The compiler then makes every caller supply them all.
2. Declare properties as **`{ get; private init; }`**. Code outside the type cannot set them or use `with` on them. Code inside the type can use `with`.
3. Provide a static **`Create`** factory on the type that validates its inputs and returns `Result<T, string>`. It is the only public way to get an instance.
4. Write "modifying" operations to validate the new value first, then copy: `ValidateName(lastName, ...).MapSuccess((last) => this with { LastName = last })`.

A closed set of predefined instances (an enumeration-like type whose values carry data) follows the same pattern. It exposes its instances as `static readonly` fields on the type and, in place of `Create`, a lookup such as `TryFromCode` that returns `Option<T>`.
A set that must also accept other values is different: see section 3.5.

### 3.4 Domain types and unions

A union holds domain types as its cases, and the domain types know nothing about the unions that hold them.
Because of that, one domain type can be a case of any number of unions.
`Circle` is a case of both `Shape` and `Drawable`, with no wrapper in either.

A domain type **may** use a union as the type of a property, a parameter or a return value. For example, a `Port` can hold a `LinkAddress` union. The union stays a separate type that wraps other domain types through its cases. The domain type refers to the union only as a value it holds or passes, never as something it derives from or is a case of.

### 3.5 Types with well-known instances

Some values come from an outside specification or a device.
The specification names a few of them, but other values must still be accepted,
such as class codes, driver types and port types.
This is an open set, unlike the closed set in section 3.3, whose lookup rejects values it does not know.

Expose each well-known value as a `static readonly` field of the type.
What `Create` does next depends on what an instance holds.

**The instance is only its identifying value** (for example `DtlDriverType`, a record around a `UInt16`).
`Create` accepts any value that the type allows and builds a new instance.
Value equality does the rest: `Create(known)` equals the static instance, so no lookup is needed.
Do not return the static instance from `Create`, because it changes nothing a caller can observe.

**The well-known instances carry more than the value** (for example `CipClassId`, whose predefined instances have a name).
`Create` must return the predefined instance for a known value, or its data would be wrong.
All of these rules apply:

1. Expose each well-known instance as a `static readonly` field.
2. `Create` returns the predefined instance for a known value, and a new instance for any other value.
   Return a `Result` when `Create` can reject values.
3. Equality stays by value, so it never depends on which instance `Create` returned.
   The data of an unknown value is derived from the value by a fixed rule (`Class ID 0x64`),
   so an instance made from the value alone equals the predefined instance.
4. The data of a predefined instance must match its value.
   Register the instances through one helper, such as `CreateKnown`, that throws when a value is predefined twice.
   That is a programming error, and the throw makes it fail at startup.
   A `switch` on constants gets this check from the compiler, which rejects a duplicate case.
5. For a few values, a `switch` on constants in `Create` is enough.
   For many, use a dictionary from value to instance.
   Declare the dictionary before the static fields that register into it, because static fields initialize in textual order.
6. Test that `Create` returns the same instance for each known value (`Assert.Same`),
   that an unknown value equals an instance built by the same rule and has the derived data,
   and that each predefined instance has the data its value calls for.

## 4. DTOs

A DTO is the exact shape of a wire format. See [PersonDto.cs](../libs/ExampleLib/PersonDto.cs).

Create a DTO when a domain type first crosses a JSON boundary. A domain type that is never serialized has no DTO. Adding a DTO later also requires DTOs for everything it contains: each property whose type is a domain type, and, for a domain union, a DTO union with a DTO for every case's payload.

- The name is the concept's name plus `Dto`: `PersonDto`, `CircleDto`, `ShapeDto`. The suffix is how `UnionConventions` tells DTO unions from domain unions, so it is required.
- Properties are public, `required` and `{ get; init; }`. A missing property then fails deserialization instead of silently becoming `default`.
- The record holds data only: no methods and no computed properties. Everything on it is serialized.
- Property types are primitives, other DTOs, DTO unions, collections of those, and `Option<T>`/`Result<TSuccess, TError>` of those. An optional field is a `required Option<T>` property (section 6.4).
- Mapping lives in a static `<Type>DtoExt` class in the same file as the DTO:
  - `public static TDto FromDomain(T value)` builds the DTO from the domain type.
  - `public static Result<T, string> ToDomain(this TDto dto)` builds the domain type, through its `Create` when it has invariants. It returns a `Result` even when the domain type has no invariants today, so adding one later changes no signatures and union mapping composes uniformly.

## 5. Unions

A union is a closed set of cases, written as a C# 15 class-based union.
This replaces TypeScript's `A | B | C`.
Each case is an existing type, and a value of a case type converts to the union implicitly:

```csharp
[Union]
public sealed class Shape : UnionBase
{
    public Shape(Circle value) : base(value) { }
    public Shape(Rect value) : base(value) { }


    public string Describe() => this switch {
        Circle { Radius: double r } => $"Circle, radius {r}",
        Rect { Width: double w, Height: double h } => $"{w} x {h} rectangle",
    };
}

Shape shape = new Circle { Radius = 2 };
```

The `[Union]` attribute makes the compiler treat the class as a union,
so it converts a case to the union and checks every `switch` for exhaustiveness.
[UnionBase](../libs/FnUtil/UnionBase.cs) holds the value, rejects a null case, and supplies value equality and `ToString`,
so a union declares only its constructors.
C# 15 also has a `union Shape(Circle, Rect);` declaration, which makes a struct.
We do not use it, because a struct can be `default`, which holds no case and which the compiler does not flag.
A class is a reference type, so `null` and `default` are nullable-analysis warnings,
and a built union always holds a case.

A **domain union** (`Shape`) has domain types as its cases, and is a domain type itself.
A **DTO union** (`ShapeDto`) has DTOs as its cases, and is the wire format of its domain union.
It mirrors the domain union case for case.

FnUtil's `Option<T>` and `Result<TSuccess, TError>` are library primitives, not examples of this section.
They are `closed record class` hierarchies whose cases are internal,
created through `F.Some()`, `F.none`, `F.Success()` and `F.Error()`,
and handled with `Match` and `Bind` rather than pattern matching.
`closed` makes the compiler check every `switch` over them, as it does for a union.
They are not class-based unions because a union's cases must be public and would cost a second allocation per value
([option_result_spike.md](../plans/2026_12_08-unions/option_result_spike.md)).
They share the DTO union wire format (section 6.4) but not the rules below.
Leave their structure as it is, and model unions on `Shape`.

### 5.1 Rules (both kinds)

1. Declare the union as `[Union] public sealed class Name : UnionBase`,
   with one public constructor per case type, each taking the case as `value` and passing it to `base`.
2. Every case type is a record with no public setters, as section 2 requires of every data type.
   `UnionConventions` checks this (section 7.1).
3. A case is identified only by its type.
   Two cases that would carry the same payload type with different meanings need a record of their own each, so that their types differ.
4. Read a union only by pattern matching on its case types.
   Never read its `Value` property, which is an `object?`.
5. A `switch` over a union lists every case, with no discard arm and no `null` arm.
   The compiler reports CS8509 when a case is missing, and the build treats that as an error.
6. A union is never null.
   The nullable analysis flags `null`, `default` and `FirstOrDefault()` assigned to a union, so do not suppress that warning.
   The compiler does not flag an unfilled slot, so never leave one:
   no `new Shape[n]` that is not completely filled, no `Array.Resize` that adds slots, and no default `ImmutableArray` element.
   A null union makes a `switch` over it throw `SwitchExpressionException`.
   Collections built from existing values, such as `ImmutableArray<Shape>`, `params Shape[]` and collection expressions, never hold a null element and are fine.
7. A union has no `with`.
   To change a payload, change the record and convert it again (section 5.4).
8. Two unions are equal when they are the same union type and their payloads are equal,
   which is why every case type is a record.
   `ToString` prints the payload.

### 5.2 Domain unions

- The cases are domain types, never DTOs.
- A domain union carries no JSON attributes. Its DTO union carries them.
- Behavior that spans the cases is a method on the union, written as a `switch` on `this` (see `Shape.Describe` in [Shape.cs](../libs/ExampleLib/Drawing/Shape.cs)).
  Matching rules are in section 5.4.

### 5.3 DTO unions

See [ShapeDto.cs](../libs/ExampleLib/Drawing/ShapeDto.cs).

- The name is the domain union's name plus `Dto`.
  It has one case per domain union case, and each case is the DTO of that domain type.
- It carries `[JsonConverter(typeof(UnionJsonConverter))]`, and nothing else for JSON (section 6.1).
- `<Union>DtoExt.FromDomain` and `ToDomain` map between the two unions, each a `switch` with one arm per case.
  `ToDomain` maps the payload with its own `ToDomain`, then converts it to the domain union:
  `circleDto.ToDomain().MapSuccess(Shape (Circle circle) => circle)`.
  The explicit lambda return type makes the conversion to the union happen.

### 5.4 Construction, updating and matching

```csharp
Shape shape = new Circle { Radius = 2 };

// A union has no with.  Change the payload, then convert it again.
if (shape is Circle circle)
{
    Shape bigger = circle with { Radius = 5 };
}
```

Every `switch` over a union has one arm per case type, written as a type pattern, a declaration pattern, or a property pattern on the case type.
It has no discard arm.
When a case is added to a union, the compiler flags every `switch` that does not handle it, so no search is needed.
Each such `switch` has a unit test that exercises every case (section 7).

### 5.5 Ad hoc unions

For an operation that returns a value or an error, use FnUtil's `Result<TSuccess, TError>`.
For a value that may be absent, use `Option<T>`.
Model any other combination as a `union`.
Do not use union libraries such as OneOf or Dunet.

## 6. Serialization

Only DTOs and DTO unions are serialized. A domain type reaches JSON through its DTO's `FromDomain`, and comes back through `ToDomain`.

### 6.1 Wire format

DTO unions are serialized by `UnionJsonConverter`, which is attached to each one with `[JsonConverter(typeof(UnionJsonConverter))]` and needs no registration.
The format is:

```json
{ "kind": "circle", "value": { "radius": 2 } }
```

- The discriminator property is always `kind`, and the payload property is always `value`.
- The `kind` string is the **lowerCamelCase name of the case type without its `Dto` suffix** (`CircleDto` -> `"circle"`).
  It comes from the type's name, so it is **identical in every union** that has that case.
- `kind` may appear in any position.
- Reading rejects a JSON null, a missing or non-string `kind`, an unknown `kind`, a duplicated `kind` or `value`, and a missing or null `value`.
  Writing rejects a null union.
- TypeScript types are **generated from the DTO definitions**, never written by hand.
  The generated form of a DTO union is `{ kind: "circle"; value: CircleDto }`.
- Flat (internally tagged) payloads such as `{"kind":"circle","radius":2}` need a custom converter.
  They are used only when an external contract demands them, and each such union is documented as an exception.
- Two cases of one union must not produce the same `kind`.
  `UnionJsonConverter` throws when it is created for such a union.

### 6.2 Shared serializer options

All serialization uses `CsDepot.JsonOptions.Default` ([JsonOptions.cs](../libs/CsDepot/JsonOptions.cs)), which needs .NET 9 or later. Use that one instance everywhere, and configure any host framework's serializer (for example, ASP.NET Core) with the same settings. `JsonSerializerDefaults.Web` supplies camelCase property names, which produces `value`, `radius`, and so on.

### 6.3 Serialize against the union type

Serialize and deserialize using the DTO union type, so that the `kind` discriminator is written and read:

```csharp
string json = JsonSerializer.Serialize<ShapeDto>(ShapeDtoExt.FromDomain(shape), JsonOptions.Default);
Option<ShapeDto> dto = JsonSerializer.Deserialize<ShapeDto>(json, JsonOptions.Default).ToOption();
```

- Malformed JSON throws `JsonException`, including an unknown `kind`.
  For a closed union, failing loudly is the intended behavior.
- `UnionJsonConverter` finds a union's cases by reflection over its constructors.
  Native AOT and trimmed apps are not covered by the repo's tests, so check them before relying on this there.

### 6.4 Optional values and results

An optional field in a DTO is a `required Option<T>` property. `Option<T>` and `Result<TSuccess, TError>` use the same tagged `kind`/`value` format as DTO unions. Their converters ([OptionJsonConverter.cs](../libs/FnUtil/OptionJsonConverter.cs), [ResultJsonConverter.cs](../libs/FnUtil/ResultJsonConverter.cs)) are attached to the types, so they need no registration:

```csharp
public sealed record class ContactDto
{
    public required string Name { get; init; }
    public required Option<string> MiddleName { get; init; }
}
```

```json
{ "name": "Jane", "middleName": { "kind": "some", "value": "Q" } }
{ "name": "Jane", "middleName": { "kind": "none" } }
```

| Value | JSON |
| --- | --- |
| `Some(x)` | `{ "kind": "some", "value": x }` |
| `None` | `{ "kind": "none" }` |
| `Success(x)` | `{ "kind": "success", "value": x }` |
| `Error(e)` | `{ "kind": "error", "value": e }` |

- Values nest to any depth. `Some(none)` is `{ "kind": "some", "value": { "kind": "none" } }`, so `Option<Option<T>>` round-trips.
- The property must always appear in the JSON. Because it is `required`, a missing property fails deserialization, even when the value is `None`.
- `null` is never valid: not in place of an `Option` or `Result`, and not as a `value`. A `Result` that wraps null is rejected when written, because it could not be read back.
- `kind` may appear in any position, as with unions.
- The generated TypeScript type is `{ kind: "some"; value: string } | { kind: "none" }`. TypeScript's `?.` and `??` do not work on it, so TypeScript consumers need a shared `Option` helper module (`map`, `withDefault`, and so on) rather than handling each field by hand.

## 7. Required unit tests

These tests are **mandatory**. Name tests `Method_WhenCondition_ExpectedResult`, and order them to match the members under test.

### 7.1 Registration test (one per assembly that defines unions)

Every assembly that defines one or more unions has a `UnionRegistrationTests` class in its test project.
Copy [UnionRegistration.spec.cs](../libs/ExampleLib.Tests/UnionRegistration.spec.cs) and set `_targetAssembly` to any type from the assembly under test.
Add it in the same change that gives an assembly its first union.

The test calls [UnionConventions](../libs/CsDepot/UnionConventions.cs).
It finds each union class by its `IUnion` interface.
A union whose name ends in `Dto` is checked as a DTO union, and any other union as a domain union.
It reports:

- for every union: a class that is not `sealed`, has no `[Union]` attribute or does not derive from `UnionBase`;
  a case type that is not a record, a public property whose setter is not `init`-only, and a public field that is not `readonly`
- for a domain union: a JSON attribute, and a case type that is a DTO
- for a DTO union: a missing `[JsonConverter(typeof(UnionJsonConverter))]`, and a case type that is not a DTO

Limits:

- The checks cover only the assembly passed in. Each assembly with unions needs its own test.
- They check structure, not behavior, and not that a DTO union mirrors its domain union.
  The mapping test in section 7.5 covers that.
- CI must run `dotnet test` and block merges on failure.
  The tests protect nothing if they are not run.

### 7.2 Domain types

See [Person.spec.cs](../libs/ExampleLib.Tests/Person.spec.cs).

- For `Create`, one test for success and one for each kind of failure.
- A test for each operation, including each failure of an operation that returns a `Result`.
- For a type whose well-known instances carry data, the tests listed in section 3.5.

### 7.3 Domain unions

See [Shape.spec.cs](../libs/ExampleLib.Tests/Drawing/Shape.spec.cs).

- A `Samples()` member with one instance of every case. Add a sample whenever a case is added. The DTO union's mapping test uses it.
- A test for every case of every `switch` on the union.

### 7.4 DTOs

See [PersonDto.spec.cs](../libs/ExampleLib.Tests/PersonDto.spec.cs). All serialization tests use `JsonOptions.Default`.

- A round-trip test that also checks the JSON text.
- A malformed-input test for a missing property and a null property. If the serializer options ever lose `RespectRequiredConstructorParameters` or `RespectNullableAnnotations`, this test fails.
- Tests for `FromDomain`, for `ToDomain` success, and for each way `ToDomain` can fail.

### 7.5 DTO unions

See [ShapeDto.spec.cs](../libs/ExampleLib.Tests/Drawing/ShapeDto.spec.cs). All serialization tests use `JsonOptions.Default`.

- A `Samples()` member with one instance of every case, and a round-trip test over it.
- A test that a case is written as `kind` and `value`.
- A malformed-input test for a missing `value`, a null `value`, and an unknown `kind`.
- A mapping round-trip test (domain -> DTO -> JSON -> DTO -> domain) driven by the **domain** union's `Samples()`.
  A domain case with no matching DTO case fails to compile in the mapper's `switch`, and this test checks that the values survive.

## 8. Checklists

### Adding a domain type

1. Create the record in its own file, following section 3.2 or 3.3.
2. Put its factories, constants and pure operations on the type (section 3.1).
   If it has well-known values, follow section 3.5.
3. Add its spec file (section 7.2).

### Adding a DTO

1. Create `{Type}Dto` in its own file, following section 4.
2. Add `{Type}DtoExt` with `FromDomain` and `ToDomain` in the same file.
3. Add its spec file (section 7.4).

### Adding a union

1. Create the domain union: `[Union] public sealed class {Name} : UnionBase`,
   with one public constructor per case type.
   Every case type is a record with no public setters.
2. Put behavior that spans the cases in the union's body (section 5.2).
3. If it is serialized, create `{Name}Dto` with `[JsonConverter(typeof(UnionJsonConverter))]` and the DTO of each case type.
   Add `{Name}DtoExt` with `FromDomain` and `ToDomain`.
4. Confirm the assembly's test project has `UnionRegistrationTests` (section 7.1); add it if this is the assembly's first union.
5. Add spec files for the domain union (section 7.3) and the DTO union (section 7.5).

### Adding a case to an existing union

1. Add a constructor for the case type to the domain union.
2. If the union has a DTO union, add the DTO of that type to it.
   The `kind` follows from the type's name.
3. Build.
   The compiler flags every `switch` on both unions that lacks an arm (CS8509), including the mapping arms in `{Name}DtoExt`.
   Add an explicit arm to each.
4. Add a sample to both unions' `Samples()`, and a test for each new `switch` arm.
5. Run `dotnet test`.
