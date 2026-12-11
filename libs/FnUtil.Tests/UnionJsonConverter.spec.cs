//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FnUtil.Tests;


public sealed record class AlphaDto
{
    public required int N { get; init; }
}


public sealed record class BetaDto
{
    public required string Text { get; init; }
}


// Has the same contents as AlphaDto, so that a test can tell two cases apart that
// look alike.
public sealed record class TwinDto
{
    public required int N { get; init; }
}


[JsonConverter(typeof(UnionJsonConverter))]
[Union]
public sealed class TestUnionDto : UnionBase
{
    public TestUnionDto(AlphaDto value) : base(value) { }
    public TestUnionDto(BetaDto value) : base(value) { }
    public TestUnionDto(TwinDto value) : base(value) { }
}


public class UnionJsonConverterTests
{
    //------------------------------------------------------------------------------
    // Static fields
    //------------------------------------------------------------------------------

    // FnUtil cannot reference CsDepot (CsDepot references FnUtil), so these tests
    // cannot use CsDepot.JsonOptions.Default.  These options match its strict
    // handling of missing and null values.
    private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web) {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    //------------------------------------------------------------------------------
    // Static methods
    //------------------------------------------------------------------------------

    // One sample per case.  Add a sample whenever a case is added to the fixture union.
    public static TheoryData<TestUnionDto>
    Samples() =>
        new(
            new AlphaDto { N = 1 },
            new BetaDto { Text = "hi" },
            new TwinDto { N = 1 }
        );

    //------------------------------------------------------------------------------
    // Instance methods
    //------------------------------------------------------------------------------

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── UnionJsonConverter.CanConvert ────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Theory]
    [InlineData(typeof(TestUnionDto), true)]
    [InlineData(typeof(int), false)]
    [InlineData(typeof(Option<int>), false)]
    [InlineData(typeof(AlphaDto), false)]
    [InlineData(typeof(UnionBase), false)]
    public void CanConvert_WhenGivenType_ReturnsWhetherItIsAUnion(Type type, bool expected)
    {
        Assert.Equal(expected, new UnionJsonConverter().CanConvert(type));
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── Write ────────────────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Theory]
    [InlineData("""{"kind":"alpha","value":{"n":1}}""")]
    [InlineData("""{"kind":"beta","value":{"text":"hi"}}""")]
    [InlineData("""{"kind":"twin","value":{"n":1}}""")]
    public void Serialize_WhenDeserialized_RoundTripsTheJsonText(string json)
    {
        TestUnionDto union = JsonSerializer.Deserialize<TestUnionDto>(json, _options)!;

        Assert.Equal(json, JsonSerializer.Serialize(union, _options));
    }


    [Theory]
    [MemberData(nameof(Samples))]
    public void Serialize_WhenDeserialized_RoundTripsTheValue(TestUnionDto union)
    {
        string json = JsonSerializer.Serialize(union, _options);

        Assert.Equal(union, JsonSerializer.Deserialize<TestUnionDto>(json, _options));
    }


    [Fact]
    public void Serialize_WhenGivenAlpha_WritesKindAndValue()
    {
        TestUnionDto union = new AlphaDto { N = 1 };

        Assert.Equal("""{"kind":"alpha","value":{"n":1}}""", JsonSerializer.Serialize(union, _options));
    }


    [Fact]
    public void Serialize_WhenGivenNullUnion_Throws()
    {
        JsonException exception =
            Assert.Throws<JsonException>(() => JsonSerializer.Serialize((TestUnionDto)null!, _options));

        Assert.Contains(nameof(TestUnionDto), exception.Message, StringComparison.Ordinal);
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── Read ─────────────────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void Deserialize_WhenKindIsLast_Succeeds()
    {
        TestUnionDto union = JsonSerializer.Deserialize<TestUnionDto>("""{"value":{"n":1},"kind":"alpha"}""", _options)!;

        Assert.Equal<TestUnionDto>(new AlphaDto { N = 1 }, union);
    }


    [Theory]
    [InlineData("""{"kind":"gamma","value":{"n":1}}""")]            // unknown kind
    [InlineData("""{"kind":"alpha"}""")]                              // missing value
    [InlineData("""{"kind":"alpha","value":null}""")]                 // null value
    [InlineData("""{"value":{"n":1}}""")]                             // missing kind
    [InlineData("""{"kind":7,"value":{"n":1}}""")]                    // kind is not a string
    [InlineData("""{"kind":"alpha","kind":"twin","value":{"n":1}}""")] // duplicate kind
    [InlineData("""{"kind":"alpha","value":{"n":1},"value":{"n":2}}""")] // duplicate value
    [InlineData("""[1]""")]                                           // not an object
    [InlineData("""5""")]                                             // not an object
    [InlineData("""null""")]                                          // null
    public void Deserialize_WhenJsonIsMalformed_Throws(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<TestUnionDto>(json, _options));
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── Equality of the fixture union ────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void Equals_WhenCasesDifferButContentsLookAlike_IsFalse()
    {
        TestUnionDto alpha = new AlphaDto { N = 1 };
        TestUnionDto twin = new TwinDto { N = 1 };

        Assert.NotEqual(alpha, twin);
    }
}
