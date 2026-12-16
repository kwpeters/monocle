//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Globalization;
using FnUtil;
using static FnUtil.F;

namespace CsDepot;


/// <summary>
/// Reusable string checks.  Each validator only checks its input; it never
/// modifies it.  On success the input is returned unchanged so validators can
/// be chained with Bind.  To clean up input before validating it, see
/// <see cref="StringNormalizers"/>.
/// <para>
/// The ASCII checks come in two classes of character: printable ASCII, <c>0x20</c> to
/// <c>0x7E</c>, and visible ASCII, <c>0x21</c> to <c>0x7E</c>, which excludes the space.
/// Both exclude the control characters, including <c>0x7F</c>.  The
/// <c>IndexOfNon...</c> methods check bytes, and return the index of the first byte that
/// fails, or -1, so that a caller can report where.
/// </para>
/// </summary>
public static class StringValidators
{
    //------------------------------------------------------------------------------
    // Constants
    //------------------------------------------------------------------------------

    private const char FirstPrintableChar = ' ';
    private const char FirstVisibleChar = '!';
    private const char LastVisibleChar = '~';

    //------------------------------------------------------------------------------
    // Static methods
    //------------------------------------------------------------------------------

    /// <summary>
    /// Fails if the value is empty or consists only of whitespace.
    /// </summary>
    /// <param name="value">The string to check</param>
    /// <param name="fieldName">The name used to identify the value in the error message</param>
    public static Result<string, string>
    NonBlank(string value, string fieldName) =>
        string.IsNullOrWhiteSpace(value) ?
            Error($"{fieldName} must not be blank.") :
            Success(value);


    /// <summary>
    /// Fails if the value contains more than <paramref name="maxLength"/>
    /// user-perceived characters (extended grapheme clusters).  For example,
    /// "👍🏽" and "e" followed by a combining accent each count as one.
    ///
    /// Use this for limits that are communicated to people, such as "at most
    /// 40 characters."
    /// </summary>
    /// <param name="value">The string to check</param>
    /// <param name="maxLength">The maximum number of text elements allowed</param>
    /// <param name="fieldName">The name used to identify the value in the error message</param>
    public static Result<string, string>
    MaxLengthInTextElements(string value, int maxLength, string fieldName)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);

        return new StringInfo(value).LengthInTextElements > maxLength ?
            Error(string.Create(CultureInfo.InvariantCulture, $"{fieldName} must not exceed {maxLength} characters.")) :
            Success(value);
    }


    /// <summary>
    /// Fails if the value contains more than <paramref name="maxLength"/>
    /// UTF-16 code units (that is, if <c>value.Length</c> exceeds the limit).
    /// For example, "👍🏽" counts as four.
    ///
    /// Use this for limits imposed by storage that measures length in UTF-16
    /// code units, such as .NET buffers or SQL Server nvarchar columns.
    /// </summary>
    /// <param name="value">The string to check</param>
    /// <param name="maxLength">The maximum number of UTF-16 code units allowed</param>
    /// <param name="fieldName">The name used to identify the value in the error message</param>
    public static Result<string, string>
    MaxLengthInCodeUnits(string value, int maxLength, string fieldName)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);

        return value.Length > maxLength ?
            Error(string.Create(CultureInfo.InvariantCulture, $"{fieldName} must not exceed {maxLength} UTF-16 code units.")) :
            Success(value);
    }


    /// <summary>
    /// Fails if the value has a character outside visible ASCII, <c>0x21</c> to <c>0x7E</c>.
    /// The space is not visible.  An empty value passes.
    /// </summary>
    /// <param name="value">The string to check</param>
    /// <param name="fieldName">The name used to identify the value in the error message</param>
    public static Result<string, string>
    VisibleAscii(string value, string fieldName) =>
        value.AsSpan().ContainsAnyExceptInRange(FirstVisibleChar, LastVisibleChar) ?
            Error($"{fieldName} must use only visible ASCII characters (0x21 to 0x7E), which exclude the space.") :
            Success(value);


    /// <summary>
    /// Fails if the value has a character outside printable ASCII, <c>0x20</c> to <c>0x7E</c>.
    /// The space is printable.  An empty value passes.
    /// </summary>
    /// <param name="value">The string to check</param>
    /// <param name="fieldName">The name used to identify the value in the error message</param>
    public static Result<string, string>
    PrintableAscii(string value, string fieldName) =>
        value.AsSpan().ContainsAnyExceptInRange(FirstPrintableChar, LastVisibleChar) ?
            Error($"{fieldName} must use only printable ASCII characters (0x20 to 0x7E).") :
            Success(value);


    /// <summary>
    /// The index of the first byte that is not visible ASCII, <c>0x21</c> to <c>0x7E</c>,
    /// or -1 if every byte is.
    /// </summary>
    /// <param name="bytes">The bytes to check</param>
    public static int
    IndexOfNonVisibleAscii(ReadOnlySpan<byte> bytes) =>
        bytes.IndexOfAnyExceptInRange((byte)FirstVisibleChar, (byte)LastVisibleChar);


    /// <summary>
    /// The index of the first byte that is not printable ASCII, <c>0x20</c> to <c>0x7E</c>,
    /// or -1 if every byte is.
    /// </summary>
    /// <param name="bytes">The bytes to check</param>
    public static int
    IndexOfNonPrintableAscii(ReadOnlySpan<byte> bytes) =>
        bytes.IndexOfAnyExceptInRange((byte)FirstPrintableChar, (byte)LastVisibleChar);
}
