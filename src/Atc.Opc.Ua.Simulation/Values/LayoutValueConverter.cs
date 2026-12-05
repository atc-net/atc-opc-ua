namespace Atc.Opc.Ua.Simulation.Values;

/// <summary>
/// Turns a layout's value for a variable of a built-in type or an enumeration into the server's value, e.g.
/// <c>21.5</c> for a <c>Float</c>, or <c>"Run"</c> into <c>8</c> for an enumeration with <c>Run</c> = 8.
/// </summary>
/// <remarks>
/// Without a value, a variable starts as a PLC's memory does: <c>0</c>, <c>false</c>, empty text, no date, and
/// <c>0</c> for an enumeration, even when <c>0</c> isn't one of its values. The layout's values were checked against
/// their types when the layout was read. A structure's value isn't converted here; it's composed from its members.
/// </remarks>
internal static class LayoutValueConverter
{
    /// <summary>
    /// Converts a layout's value, or gives the type's default when there's none.
    /// </summary>
    /// <param name="type">The variable's type: a built-in type or an enumeration.</param>
    /// <param name="value">The layout's value, e.g. <c>21.5</c>, or <see langword="null"/> for none.</param>
    /// <returns>The server's value, e.g. a <c>Float</c> of 21.5.</returns>
    /// <exception cref="ArgumentException">The type is a structure.</exception>
    public static Variant Convert(
        AddressSpaceType type,
        JsonElement? value)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (type.BuiltInType is { } builtInType)
        {
            return value is { } json
                ? FromJson(builtInType, json)
                : Default(builtInType);
        }

        if (type.DataType is { Kind: LayoutDataTypeKind.Enum } enumeration)
        {
            return new Variant(value is { } json ? EnumNumber(enumeration, json) : 0);
        }

        throw new ArgumentException(
            $"'{type.Name}' is a structure, whose value is composed from its members.",
            nameof(type));
    }

    private static Variant FromJson(
        BuiltInType type,
        JsonElement value)
        => type switch
        {
            BuiltInType.Boolean => new Variant(value.GetBoolean()),
            BuiltInType.SByte => new Variant(value.GetSByte()),
            BuiltInType.Byte => new Variant(value.GetByte()),
            BuiltInType.Int16 => new Variant(value.GetInt16()),
            BuiltInType.UInt16 => new Variant(value.GetUInt16()),
            BuiltInType.Int32 => new Variant(value.GetInt32()),
            BuiltInType.UInt32 => new Variant(value.GetUInt32()),
            BuiltInType.Int64 => new Variant(value.GetInt64()),
            BuiltInType.UInt64 => new Variant(value.GetUInt64()),
            BuiltInType.Float => new Variant(value.GetSingle()),
            BuiltInType.Double => new Variant(value.GetDouble()),
            BuiltInType.String => new Variant(value.GetString()!),
            BuiltInType.DateTime => new Variant(ParseDateTime(value.GetString()!)),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "A layout has no values of this type."),
        };

    /// <summary>
    /// What a variable starts with when the layout gives no value: what a PLC's memory holds before anything is
    /// written.
    /// </summary>
    private static Variant Default(BuiltInType type)
        => type switch
        {
            BuiltInType.Boolean => new Variant(false),
            BuiltInType.SByte => new Variant((sbyte)0),
            BuiltInType.Byte => new Variant((byte)0),
            BuiltInType.Int16 => new Variant((short)0),
            BuiltInType.UInt16 => new Variant((ushort)0),
            BuiltInType.Int32 => new Variant(0),
            BuiltInType.UInt32 => new Variant(0u),
            BuiltInType.Int64 => new Variant(0L),
            BuiltInType.UInt64 => new Variant(0UL),
            BuiltInType.Float => new Variant(0f),
            BuiltInType.Double => new Variant(0d),
            BuiltInType.String => new Variant(string.Empty),
            BuiltInType.DateTime => new Variant(DateTimeUtc.MinValue),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "A layout has no values of this type."),
        };

    /// <summary>
    /// A date and time from its text, e.g. <c>2026-11-26T07:45:30Z</c>; a time without an offset is in UTC.
    /// </summary>
    private static DateTimeUtc ParseDateTime(string text)
        => new(DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));

    /// <summary>
    /// An enumeration's number for a value given by its name, e.g. <c>"Run"</c>, or by its number, e.g. <c>8</c>.
    /// </summary>
    private static int EnumNumber(
        AddressSpaceDataType enumeration,
        JsonElement value)
        => value.ValueKind == JsonValueKind.Number
            ? value.GetInt32()
            : enumeration.Values[value.GetString()!];
}