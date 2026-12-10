//
// At least a portion of the code below was created using AI tool Claude Code.
//

namespace CsDepot.Tests;


public class HexFormatTests
{
    //
    // ══════════════════════════════════════════════════════════════════════
    // ── Prefixed ─────────────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Theory]
    [InlineData(0x00u, "0x00")]
    [InlineData(0x05u, "0x05")]
    [InlineData(0xFFu, "0xff")]
    [InlineData(0x100u, "0x0100")]
    [InlineData(0xFFFFu, "0xffff")]
    [InlineData(0x10000u, "0x00010000")]
    [InlineData(0xFFFFFFFFu, "0xffffffff")]
    public void Prefixed_WhenGivenValue_PadsToNarrowestWidth(UInt32 value, string expected)
    {
        Assert.Equal(expected, HexFormat.Prefixed(value));
    }


    [Fact]
    public void Prefixed_WhenGivenValueWithLetters_UsesLowercaseDigits()
    {
        Assert.Equal("0xabcd", HexFormat.Prefixed(0xABCDu));
    }
}
