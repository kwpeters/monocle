//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FnUtil;


/// <summary>
/// Creates the JSON converter for a class-based C# 15 union (a class that derives from
/// <see cref="UnionBase"/>).  It is attached to the union with [JsonConverter], so it
/// works with any JsonSerializerOptions without being registered:
/// <code>
/// [JsonConverter(typeof(UnionJsonConverter))]
/// [Union]
/// public sealed class ShapeDto : UnionBase
/// {
///     public ShapeDto(CircleDto value) : base(value) { }
///     public ShapeDto(RectDto value) : base(value) { }
/// }
/// </code>
///
/// Unions use the tagged format described in <see cref="TaggedJson"/>:
/// <code>
/// { "kind": "circle", "value": { "radius": 2 } }
/// </code>
/// The "kind" of a case is the name of its type, without a trailing "Dto", with
/// the first letter in lower case: CircleDto is "circle".  It is the same in
/// every union that has that case.  "kind" may appear in any position.  A JSON
/// null, an unknown or duplicated "kind", and a missing or null "value" are all
/// rejected, and so is writing a null union.
/// </summary>
public sealed class UnionJsonConverter : JsonConverterFactory
{
    //------------------------------------------------------------------------------
    // Instance methods
    //------------------------------------------------------------------------------

    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert is { IsClass: true, IsAbstract: false } && typeof(UnionBase).IsAssignableFrom(typeToConvert);


    public override JsonConverter
    CreateConverter(
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        Type converterType = typeof(UnionJsonConverter<>).MakeGenericType(typeToConvert);

        return Activator.CreateInstance(converterType) as JsonConverter ??
            throw new UnreachableException($"Could not create {converterType}.");
    }
}


/// <summary>
/// Reads and writes one union type.
/// </summary>
#pragma warning disable CA1812      // Created through reflection by UnionJsonConverter.
internal sealed class UnionJsonConverter<TUnion> : JsonConverter<TUnion>
#pragma warning restore CA1812
    where TUnion : UnionBase
{
    //------------------------------------------------------------------------------
    // Static methods
    //------------------------------------------------------------------------------

    private static List<UnionCase>
    FindCases()
    {
        List<UnionCase> cases = [];

        // A union class has one public constructor per case type, each with one
        // parameter: the payload.
        foreach (ConstructorInfo constructor in typeof(TUnion).GetConstructors(BindingFlags.Public | BindingFlags.Instance))
        {
            ParameterInfo[] parameters = constructor.GetParameters();
            if (parameters.Length != 1)
            {
                continue;
            }

            Type payloadType = parameters[0].ParameterType;
            string kind = KindOf(payloadType);
            if (cases.Exists((existing) => existing.Kind == kind))
            {
                throw new InvalidOperationException(
                    $"Two cases of {typeof(TUnion)} have the JSON kind \"{kind}\".");
            }

            cases.Add(new UnionCase(payloadType, kind, constructor));
        }

        return cases;
    }


    // The type's name without a trailing "Dto", with the first letter lower-cased.
    private static string
    KindOf(
        Type payloadType
    )
    {
        const string DtoSuffix = "Dto";

        string name = payloadType.Name;
        if (name.Length > DtoSuffix.Length && name.EndsWith(DtoSuffix, StringComparison.Ordinal))
        {
            name = name[..^DtoSuffix.Length];
        }

        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    // JsonDocument keeps both of two properties with the same name, which would make
    // the case that a reader picks depend on the order, so reject them.
    private static void
    RejectDuplicateProperties(
        JsonElement tagged,
        Type typeToConvert
    )
    {
        foreach (string name in new[] { TaggedJson.KindProperty, TaggedJson.ValueProperty })
        {
            int count = 0;
            foreach (JsonProperty property in tagged.EnumerateObject())
            {
                if (property.NameEquals(name))
                {
                    count++;
                }
            }

            if (count > 1)
            {
                throw new JsonException($"A JSON {typeToConvert} has more than one \"{name}\" property.");
            }
        }
    }

    //------------------------------------------------------------------------------
    // Instance fields
    //------------------------------------------------------------------------------

    private readonly List<UnionCase> _cases = FindCases();

    //------------------------------------------------------------------------------
    // Properties
    //------------------------------------------------------------------------------

    // Have Read() and Write() see a null, instead of the serializer, so that it is
    // rejected rather than becoming a null union.
    public override bool HandleNull => true;

    //------------------------------------------------------------------------------
    // Instance methods
    //------------------------------------------------------------------------------

    public override TUnion
    Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using JsonDocument document = TaggedJson.ParseObject(ref reader, typeToConvert);
        JsonElement tagged = document.RootElement;
        RejectDuplicateProperties(tagged, typeToConvert);
        JsonElement kind = TaggedJson.Kind(tagged, typeToConvert);

        foreach (UnionCase unionCase in this._cases)
        {
            if (!kind.ValueEquals(unionCase.Kind))
            {
                continue;
            }

            object payload = TaggedJson.ReadValue(tagged, unionCase.PayloadType, typeToConvert, options);
            return (TUnion)unionCase.Constructor.Invoke([payload]);
        }

        throw TaggedJson.UnknownKind(kind, typeToConvert);
    }


    public override void
    Write(Utf8JsonWriter writer, TUnion value, JsonSerializerOptions options)
    {
        // HandleNull makes the serializer call Write for a null union.
        if (value is null)
        {
            throw new JsonException($"Cannot write a null {typeof(TUnion).Name}.");
        }

        object payload = value.Value;

        UnionCase unionCase =
            this._cases.Find((candidate) => candidate.PayloadType == payload.GetType()) ??
            this._cases.Find((candidate) => candidate.PayloadType.IsInstanceOfType(payload)) ??
            throw new JsonException($"{payload.GetType()} is not a case of {typeof(TUnion).Name}.");

        TaggedJson.WriteCase(writer, unionCase.Kind, payload, unionCase.PayloadType, options);
    }

    //------------------------------------------------------------------------------
    // Nested types
    //------------------------------------------------------------------------------

    // One case of the union: its payload type, its "kind", and the constructor that
    // wraps a payload in the union.
    private sealed record class UnionCase(Type PayloadType, string Kind, ConstructorInfo Constructor);
}
