//
// At least a portion of the code below was created using AI tool Claude Code.
//

namespace CsDepot.Tests;


public class StringValidatorsTests
{
    //
    // ══════════════════════════════════════════════════════════════════════
    // ── NonBlank ─────────────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void NonBlank_WhenGivenText_ReturnsSuccessWithSameValue()
    {
        Result<string, string> result = StringValidators.NonBlank("Doe", "lastName");

        Assert.Equal("Doe", result.GetValue());
    }


    [Fact]
    public void NonBlank_WhenGivenTextWithSurroundingWhitespace_DoesNotTrim()
    {
        Result<string, string> result = StringValidators.NonBlank("  Doe  ", "lastName");

        Assert.Equal("  Doe  ", result.GetValue());
    }


    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    [InlineData("\u00A0")]  // No-break space
    public void NonBlank_WhenGivenBlankValue_ReturnsError(string value)
    {
        Result<string, string> result = StringValidators.NonBlank(value, "lastName");

        Assert.Equal("lastName must not be blank.", result.GetError());
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── MaxLengthInTextElements ──────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void MaxLengthInTextElements_WhenAtLimit_ReturnsSuccessWithSameValue()
    {
        Result<string, string> result = StringValidators.MaxLengthInTextElements("abc", 3, "lastName");

        Assert.Equal("abc", result.GetValue());
    }


    [Fact]
    public void MaxLengthInTextElements_WhenOverLimit_ReturnsError()
    {
        Result<string, string> result = StringValidators.MaxLengthInTextElements("abcd", 3, "lastName");

        Assert.Equal("lastName must not exceed 3 characters.", result.GetError());
    }


    [Fact]
    public void MaxLengthInTextElements_WhenGivenEmptyStringAndZeroLimit_ReturnsSuccess()
    {
        Result<string, string> result = StringValidators.MaxLengthInTextElements("", 0, "lastName");

        Assert.Equal("", result.GetValue());
    }


    [Theory]
    [InlineData("\U0001F44D\U0001F3FD")]                        // Thumbs up + skin tone modifier: 4 UTF-16 code units
    [InlineData("e\u0301")]                                     // "e" + combining acute accent: 2 UTF-16 code units
    [InlineData("\U0001F468\u200D\U0001F469\u200D\U0001F467")]  // Family emoji joined by zero-width joiners: 8 UTF-16 code units
    public void
    MaxLengthInTextElements_WhenGivenSinglePerceivedCharacter_CountsItAsOne(
        string value
    )
    {
        Result<string, string> result = StringValidators.MaxLengthInTextElements(value, 1, "lastName");

        Assert.True(result.IsSuccess);
    }


    [Fact]
    public void MaxLengthInTextElements_WhenGivenNegativeLimit_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => StringValidators.MaxLengthInTextElements("abc", -1, "lastName"));
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── MaxLengthInCodeUnits ─────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void MaxLengthInCodeUnits_WhenAtLimit_ReturnsSuccessWithSameValue()
    {
        Result<string, string> result = StringValidators.MaxLengthInCodeUnits("abc", 3, "lastName");

        Assert.Equal("abc", result.GetValue());
    }


    [Fact]
    public void MaxLengthInCodeUnits_WhenOverLimit_ReturnsError()
    {
        Result<string, string> result = StringValidators.MaxLengthInCodeUnits("abcd", 3, "lastName");

        Assert.Equal("lastName must not exceed 3 UTF-16 code units.", result.GetError());
    }


    [Fact]
    public void MaxLengthInCodeUnits_WhenGivenSurrogatePairs_CountsEachCodeUnit()
    {
        // Thumbs up + skin tone modifier is a single perceived character made of 4 UTF-16 code units.
        string thumbsUp = "\U0001F44D\U0001F3FD";

        Assert.True(StringValidators.MaxLengthInCodeUnits(thumbsUp, 4, "lastName").IsSuccess);
        Assert.True(StringValidators.MaxLengthInCodeUnits(thumbsUp, 3, "lastName").IsError);
    }


    [Fact]
    public void MaxLengthInCodeUnits_WhenGivenNegativeLimit_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => StringValidators.MaxLengthInCodeUnits("abc", -1, "lastName"));
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── VisibleAscii ─────────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Theory]
    [InlineData("")]
    [InlineData("!")]
    [InlineData("~")]
    [InlineData("plc-1.example")]
    public void VisibleAscii_WhenGivenVisibleCharacters_ReturnsSuccessWithSameValue(string value)
    {
        Result<string, string> result = StringValidators.VisibleAscii(value, "host");

        Assert.Equal(value, result.GetValue());
    }


    [Theory]
    [InlineData(" ")]           // 0x20, the character just before the range
    [InlineData("a b")]
    [InlineData("a\tb")]
    [InlineData("\u007F")]      // DEL, the character just after the range
    [InlineData("caf\u00E9")]
    public void VisibleAscii_WhenGivenACharacterOutsideTheRange_ReturnsError(string value)
    {
        Result<string, string> result = StringValidators.VisibleAscii(value, "host");

        Assert.Equal(
            "host must use only visible ASCII characters (0x21 to 0x7E), which exclude the space.",
            result.GetError());
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── PrintableAscii ───────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("~")]
    [InlineData("AB_ETH-1")]
    [InlineData("a b")]
    public void PrintableAscii_WhenGivenPrintableCharacters_ReturnsSuccessWithSameValue(string value)
    {
        Result<string, string> result = StringValidators.PrintableAscii(value, "name");

        Assert.Equal(value, result.GetValue());
    }


    [Theory]
    [InlineData("a\u001Fb")]    // the character just before the range
    [InlineData("a\tb")]
    [InlineData("\u007F")]      // DEL, the character just after the range
    [InlineData("caf\u00E9")]
    public void PrintableAscii_WhenGivenACharacterOutsideTheRange_ReturnsError(string value)
    {
        Result<string, string> result = StringValidators.PrintableAscii(value, "name");

        Assert.Equal("name must use only printable ASCII characters (0x20 to 0x7E).", result.GetError());
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── IndexOfNonVisibleAscii ───────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void IndexOfNonVisibleAscii_WhenEveryByteIsVisible_ReturnsMinusOne()
    {
        Assert.Equal(-1, StringValidators.IndexOfNonVisibleAscii([0x21, 0x41, 0x7E]));
        Assert.Equal(-1, StringValidators.IndexOfNonVisibleAscii([]));
    }


    [Theory]
    [InlineData(new byte[] { 0x41, 0x20, 0x42 }, 1)]       // a space
    [InlineData(new byte[] { 0x41, 0x42, 0x7F }, 2)]       // DEL
    [InlineData(new byte[] { 0x41, 0xFF, 0x20 }, 1)]       // the first of two
    [InlineData(new byte[] { 0x00 }, 0)]
    public void IndexOfNonVisibleAscii_WhenAByteIsNotVisible_ReturnsTheIndexOfTheFirst(byte[] bytes, int expected)
    {
        Assert.Equal(expected, StringValidators.IndexOfNonVisibleAscii(bytes));
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── IndexOfNonPrintableAscii ─────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void IndexOfNonPrintableAscii_WhenEveryByteIsPrintable_ReturnsMinusOne()
    {
        Assert.Equal(-1, StringValidators.IndexOfNonPrintableAscii([0x20, 0x41, 0x7E]));
        Assert.Equal(-1, StringValidators.IndexOfNonPrintableAscii([]));
    }


    [Theory]
    [InlineData(new byte[] { 0x41, 0x1F, 0x42 }, 1)]
    [InlineData(new byte[] { 0x41, 0x42, 0x7F }, 2)]
    [InlineData(new byte[] { 0x41, 0x80, 0x1F }, 1)]       // the first of two
    [InlineData(new byte[] { 0x00 }, 0)]
    public void IndexOfNonPrintableAscii_WhenAByteIsNotPrintable_ReturnsTheIndexOfTheFirst(byte[] bytes, int expected)
    {
        Assert.Equal(expected, StringValidators.IndexOfNonPrintableAscii(bytes));
    }
}
