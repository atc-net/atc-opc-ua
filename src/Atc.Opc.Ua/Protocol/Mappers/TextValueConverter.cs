namespace Atc.Opc.Ua.Protocol.Mappers;

/// <summary>
/// Converts text into a value of an OPC UA built-in type, in the format the library gives values as text: a number
/// with a <c>.</c> as decimal point and no thousands separator, <c>True</c> or <c>False</c>, a date and time in ISO
/// 8601, a Guid, and an enum as its number.
/// </summary>
/// <example>
/// <c>"21.5"</c> for a Float, <c>"-3"</c> for an Int32, <c>"True"</c> for a Boolean, <c>"8"</c> for an enum, and
/// <c>"2026-11-30T08:00:00Z"</c> for a DateTime. <c>"21,5"</c> isn't a valid Float.
/// </example>
internal static class TextValueConverter
{
    private const DateTimeStyles UtcDateTimeStyles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;

    /// <summary>
    /// Whether text can be converted into a value of the built-in type.
    /// </summary>
    /// <param name="builtInType">The built-in type, e.g. <see cref="BuiltInType.Float"/>.</param>
    /// <returns>
    /// <see langword="true"/> for Boolean, the integer types, Float, Double, String, DateTime, Guid and an enum.
    /// </returns>
    public static bool IsSupported(BuiltInType builtInType)
        => builtInType is BuiltInType.Boolean
            or BuiltInType.SByte or BuiltInType.Byte
            or BuiltInType.Int16 or BuiltInType.UInt16
            or BuiltInType.Int32 or BuiltInType.UInt32
            or BuiltInType.Int64 or BuiltInType.UInt64
            or BuiltInType.Float or BuiltInType.Double
            or BuiltInType.String or BuiltInType.DateTime or BuiltInType.Guid
            or BuiltInType.Enumeration;

    /// <summary>
    /// Converts text into a value of the built-in type.
    /// </summary>
    /// <param name="builtInType">The built-in type, e.g. <see cref="BuiltInType.Float"/>.</param>
    /// <param name="text">The text, e.g. <c>"21.5"</c>.</param>
    /// <param name="value">The value, e.g. the Float 21.5; an enum's is its number, as an Int32.</param>
    /// <returns>
    /// <see langword="false"/> when the text isn't a valid value of the type, or the type can't be converted from
    /// text, see <see cref="IsSupported"/>.
    /// </returns>
    /// <remarks>A date and time without a time zone is read as UTC, and one with an offset is converted to UTC.</remarks>
    public static bool TryToVariant(
        BuiltInType builtInType,
        string text,
        out Variant value)
    {
        var culture = CultureInfo.InvariantCulture;

        // Each case gives whether the text parsed, and the value it parsed to.
        var (isValid, result) = builtInType switch
        {
            BuiltInType.Boolean => (bool.TryParse(text, out var boolean), new Variant(boolean)),
            BuiltInType.SByte => (sbyte.TryParse(text, NumberStyles.Integer, culture, out var sbyteValue), new Variant(sbyteValue)),
            BuiltInType.Byte => (byte.TryParse(text, NumberStyles.Integer, culture, out var byteValue), new Variant(byteValue)),
            BuiltInType.Int16 => (short.TryParse(text, NumberStyles.Integer, culture, out var int16), new Variant(int16)),
            BuiltInType.UInt16 => (ushort.TryParse(text, NumberStyles.Integer, culture, out var uint16), new Variant(uint16)),
            BuiltInType.Int32 or BuiltInType.Enumeration => (int.TryParse(text, NumberStyles.Integer, culture, out var int32), new Variant(int32)),
            BuiltInType.UInt32 => (uint.TryParse(text, NumberStyles.Integer, culture, out var uint32), new Variant(uint32)),
            BuiltInType.Int64 => (long.TryParse(text, NumberStyles.Integer, culture, out var int64), new Variant(int64)),
            BuiltInType.UInt64 => (ulong.TryParse(text, NumberStyles.Integer, culture, out var uint64), new Variant(uint64)),
            BuiltInType.Float => (float.TryParse(text, NumberStyles.Float, culture, out var single), new Variant(single)),
            BuiltInType.Double => (double.TryParse(text, NumberStyles.Float, culture, out var number), new Variant(number)),
            BuiltInType.String => (true, new Variant(text)),
            BuiltInType.DateTime => (DateTime.TryParse(text, culture, UtcDateTimeStyles, out var dateTime), new Variant(dateTime)),
            BuiltInType.Guid => (Guid.TryParse(text, out var guid), new Variant(new Uuid(guid))),
            _ => (false, default),
        };

        value = isValid ? result : default;
        return isValid;
    }
}