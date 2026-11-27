namespace Atc.Opc.Ua.Simulation.Layout;

/// <summary>
/// The OPC UA built-in types a layout's variables and fields can have, and the check that a JSON value fits one.
/// </summary>
internal static class LayoutBuiltInTypes
{
    private static readonly FrozenDictionary<string, BuiltInType> Types = new Dictionary<string, BuiltInType>(StringComparer.Ordinal)
    {
        ["Boolean"] = BuiltInType.Boolean,
        ["SByte"] = BuiltInType.SByte,
        ["Byte"] = BuiltInType.Byte,
        ["Int16"] = BuiltInType.Int16,
        ["UInt16"] = BuiltInType.UInt16,
        ["Int32"] = BuiltInType.Int32,
        ["UInt32"] = BuiltInType.UInt32,
        ["Int64"] = BuiltInType.Int64,
        ["UInt64"] = BuiltInType.UInt64,
        ["Float"] = BuiltInType.Float,
        ["Double"] = BuiltInType.Double,
        ["String"] = BuiltInType.String,
        ["DateTime"] = BuiltInType.DateTime,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// Gets the built-in type with a name.
    /// </summary>
    /// <param name="name">The name, e.g. <c>Float</c>.</param>
    /// <param name="type">The built-in type.</param>
    /// <returns>Whether the name is a built-in type a layout can use.</returns>
    public static bool TryGet(
        string name,
        out BuiltInType type)
        => Types.TryGetValue(name, out type);

    /// <summary>
    /// Checks that a JSON value fits a built-in type, its range included.
    /// </summary>
    /// <param name="type">The built-in type.</param>
    /// <param name="value">The JSON value.</param>
    /// <returns>The problem, or <see langword="null"/> when the value fits.</returns>
    public static string? CheckValue(
        BuiltInType type,
        JsonElement value)
    {
        var fits = type switch
        {
            BuiltInType.Boolean => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
            BuiltInType.SByte => value.ValueKind == JsonValueKind.Number && value.TryGetSByte(out _),
            BuiltInType.Byte => value.ValueKind == JsonValueKind.Number && value.TryGetByte(out _),
            BuiltInType.Int16 => value.ValueKind == JsonValueKind.Number && value.TryGetInt16(out _),
            BuiltInType.UInt16 => value.ValueKind == JsonValueKind.Number && value.TryGetUInt16(out _),
            BuiltInType.Int32 => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _),
            BuiltInType.UInt32 => value.ValueKind == JsonValueKind.Number && value.TryGetUInt32(out _),
            BuiltInType.Int64 => value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _),
            BuiltInType.UInt64 => value.ValueKind == JsonValueKind.Number && value.TryGetUInt64(out _),
            BuiltInType.Float => value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out var single) && float.IsFinite(single),
            BuiltInType.Double => value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) && double.IsFinite(number),
            BuiltInType.String => value.ValueKind == JsonValueKind.String,
            BuiltInType.DateTime => value.ValueKind == JsonValueKind.String &&
                                    DateTimeOffset.TryParse(value.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
            _ => false,
        };

        return fits
            ? null
            : $"{Describe(value)} isn't a valid {type}{Example(type)}";
    }

    /// <summary>
    /// A JSON value as it's written, shortened.
    /// </summary>
    /// <param name="value">The JSON value.</param>
    /// <returns>The value's text.</returns>
    public static string Describe(JsonElement value)
    {
        var text = value.GetRawText();
        return text.Length <= 40
            ? text
            : string.Concat(text.AsSpan(0, 40), "…");
    }

    private static string Example(BuiltInType type)
        => type switch
        {
            BuiltInType.Boolean => " (true or false)",
            BuiltInType.DateTime => ", e.g. \"2026-11-26T07:45:30Z\"",
            BuiltInType.String => " (text in quotes)",
            _ => " (a number in its range)",
        };
}