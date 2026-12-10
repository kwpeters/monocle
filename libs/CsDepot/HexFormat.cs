//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Globalization;

namespace CsDepot;


/// <summary>
/// Formats numbers as hexadecimal text.
/// </summary>
public static class HexFormat
{
    //------------------------------------------------------------------------------
    // Static methods
    //------------------------------------------------------------------------------

    /// <summary>
    /// Formats a value as <c>0x</c> followed by lowercase hex digits, padded
    /// with zeros to the narrowest of 2, 4 or 8 digits that holds the value.
    /// For example, 0x5 becomes <c>0x05</c>, 0x100 becomes <c>0x0100</c> and
    /// 0x10000 becomes <c>0x00010000</c>.  The culture does not affect the result.
    /// </summary>
    /// <param name="value">The value to format</param>
    public static string Prefixed(UInt32 value)
    {
        int numDigits = value <= 0xFF ? 2 : value <= 0xFFFF ? 4 : 8;
        return "0x" + value.ToString($"x{numDigits}", CultureInfo.InvariantCulture);
    }
}
