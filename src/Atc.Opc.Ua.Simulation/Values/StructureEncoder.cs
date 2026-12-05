namespace Atc.Opc.Ua.Simulation.Values;

/// <summary>
/// Packs a structure variable's value from its members' values, the way a client unpacks it with the structure's
/// definition: field after field in the definition's order, a nested structure's fields inline.
/// </summary>
/// <example>
/// A <c>Slot</c> with <c>deviceId</c> (String), <c>deviceValue</c> (Float) and <c>lastSeen</c> (a DTL) becomes the
/// bytes of the text's length and its UTF-8, then the Float, then the DTL's <c>YEAR</c>, <c>MONTH</c>, …, wrapped with
/// the NodeId of the <c>Slot</c>'s encoding, e.g. <c>ns=2;s=SlotType.DefaultBinary</c>.
/// </example>
internal static class StructureEncoder
{
    /// <summary>
    /// Packs a structure variable's value.
    /// </summary>
    /// <param name="structure">The structure variable, e.g. <c>Line.slot</c>, with its members as children.</param>
    /// <param name="memberValue">The current value of a member of a built-in type or an enumeration.</param>
    /// <param name="context">The server's message context, for the encoder.</param>
    /// <returns>The value, packed, with the NodeId of the structure's encoding.</returns>
    /// <exception cref="ArgumentException">The variable isn't a structure.</exception>
    public static ExtensionObject Encode(
        AddressSpaceNode structure,
        Func<AddressSpaceNode, Variant> memberValue,
        IServiceMessageContext context)
    {
        ArgumentNullException.ThrowIfNull(structure);
        ArgumentNullException.ThrowIfNull(memberValue);
        ArgumentNullException.ThrowIfNull(context);

        if (structure.DataType is not { IsStructure: true, DataType: { } dataType })
        {
            throw new ArgumentException($"'{structure.NodeId}' isn't a structure.", nameof(structure));
        }

        using var encoder = new BinaryEncoder(context);
        WriteFields(encoder, structure, dataType, memberValue);
        var body = encoder.CloseAndReturnBuffer();

        return new ExtensionObject(
            new ExpandedNodeId(dataType.EncodingNodeId!.Value),
            ByteString.From(body.AsSpan()));
    }

    /// <summary>
    /// Writes a structure's fields in its definition's order, each from the member of the same name.
    /// </summary>
    private static void WriteFields(
        BinaryEncoder encoder,
        AddressSpaceNode structure,
        AddressSpaceDataType dataType,
        Func<AddressSpaceNode, Variant> memberValue)
    {
        foreach (var field in dataType.Fields)
        {
            var member = structure.Children.Single(child => child.Name == field.Name);

            if (field.Type.DataType is { Kind: LayoutDataTypeKind.Structure } nested)
            {
                WriteFields(encoder, member, nested, memberValue);
            }
            else
            {
                WriteValue(encoder, field.Type, memberValue(member));
            }
        }
    }

    /// <summary>
    /// Writes one value of a built-in type, or an enumeration's number as an Int32.
    /// </summary>
    private static void WriteValue(
        BinaryEncoder encoder,
        AddressSpaceType type,
        Variant value)
    {
        switch (type.ValueType)
        {
            case BuiltInType.Boolean:
                encoder.WriteBoolean(fieldName: null, value.GetBoolean());
                break;
            case BuiltInType.SByte:
                encoder.WriteSByte(fieldName: null, value.GetSByte());
                break;
            case BuiltInType.Byte:
                encoder.WriteByte(fieldName: null, value.GetByte());
                break;
            case BuiltInType.Int16:
                encoder.WriteInt16(fieldName: null, value.GetInt16());
                break;
            case BuiltInType.UInt16:
                encoder.WriteUInt16(fieldName: null, value.GetUInt16());
                break;
            case BuiltInType.Int32:
                encoder.WriteInt32(fieldName: null, value.GetInt32());
                break;
            case BuiltInType.UInt32:
                encoder.WriteUInt32(fieldName: null, value.GetUInt32());
                break;
            case BuiltInType.Int64:
                encoder.WriteInt64(fieldName: null, value.GetInt64());
                break;
            case BuiltInType.UInt64:
                encoder.WriteUInt64(fieldName: null, value.GetUInt64());
                break;
            case BuiltInType.Float:
                encoder.WriteFloat(fieldName: null, value.GetFloat());
                break;
            case BuiltInType.Double:
                encoder.WriteDouble(fieldName: null, value.GetDouble());
                break;
            case BuiltInType.String:
                encoder.WriteString(fieldName: null, value.GetString());
                break;
            case BuiltInType.DateTime:
                encoder.WriteDateTime(fieldName: null, value.GetDateTime());
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), type.Name, "A layout has no values of this type.");
        }
    }
}