namespace Atc.Opc.Ua.Protocol.Mappers;

/// <summary>
/// The built-in type and .NET type name of each standard DataType, as the library names them.
/// </summary>
/// <remarks>
/// Consumers store these names and map them to their own types, so they're fixed here rather than taken from the
/// OPC UA stack, whose own types can change between its versions. The snapshot tests in
/// <c>test/Atc.Opc.Ua.Tests/Snapshots</c> check every name.
/// </remarks>
internal static class StandardDataTypes
{
    /// <summary>
    /// The built-in type of each namespace-0 DataType that has one, by numeric id. Subtypes such as Duration or UtcTime
    /// have their base's built-in type.
    /// </summary>
    private static readonly FrozenDictionary<uint, BuiltInType> BuiltInTypes = new Dictionary<uint, BuiltInType>
    {
        [1] = BuiltInType.Boolean, // Boolean
        [2] = BuiltInType.SByte, // SByte
        [3] = BuiltInType.Byte, // Byte
        [4] = BuiltInType.Int16, // Int16
        [5] = BuiltInType.UInt16, // UInt16
        [6] = BuiltInType.Int32, // Int32
        [7] = BuiltInType.UInt32, // UInt32
        [8] = BuiltInType.Int64, // Int64
        [9] = BuiltInType.UInt64, // UInt64
        [10] = BuiltInType.Float, // Float
        [11] = BuiltInType.Double, // Double
        [12] = BuiltInType.String, // String
        [13] = BuiltInType.DateTime, // DateTime
        [14] = BuiltInType.Guid, // Guid
        [15] = BuiltInType.ByteString, // ByteString
        [16] = BuiltInType.XmlElement, // XmlElement
        [17] = BuiltInType.NodeId, // NodeId
        [18] = BuiltInType.ExpandedNodeId, // ExpandedNodeId
        [19] = BuiltInType.StatusCode, // StatusCode
        [20] = BuiltInType.QualifiedName, // QualifiedName
        [21] = BuiltInType.LocalizedText, // LocalizedText
        [22] = BuiltInType.ExtensionObject, // Structure
        [23] = BuiltInType.DataValue, // DataValue
        [24] = BuiltInType.Variant, // BaseDataType
        [25] = BuiltInType.DiagnosticInfo, // DiagnosticInfo
        [29] = BuiltInType.Enumeration, // Enumeration
        [30] = BuiltInType.ByteString, // Image
        [288] = BuiltInType.UInt32, // IntegerId
        [289] = BuiltInType.UInt32, // Counter
        [290] = BuiltInType.Double, // Duration
        [291] = BuiltInType.String, // NumericRange
        [294] = BuiltInType.DateTime, // UtcTime
        [295] = BuiltInType.String, // LocaleId
        [311] = BuiltInType.ByteString, // ApplicationInstanceCertificate
        [388] = BuiltInType.NodeId, // SessionAuthenticationToken
        [521] = BuiltInType.ByteString, // ContinuationPoint
        [2000] = BuiltInType.ByteString, // ImageBMP
        [2001] = BuiltInType.ByteString, // ImageGIF
        [2002] = BuiltInType.ByteString, // ImageJPG
        [2003] = BuiltInType.ByteString, // ImagePNG
        [11737] = BuiltInType.UInt64, // BitFieldMaskDataType
        [12877] = BuiltInType.String, // NormalizedString
        [12878] = BuiltInType.String, // DecimalString
        [12879] = BuiltInType.String, // DurationString
        [12880] = BuiltInType.String, // TimeString
        [12881] = BuiltInType.String, // DateString
        [16307] = BuiltInType.ByteString, // AudioDataType
        [17588] = BuiltInType.UInt32, // Index
        [20998] = BuiltInType.UInt32, // VersionTime
    }.ToFrozenDictionary();

    /// <summary>
    /// The .NET type name of a single value of each built-in type.
    /// </summary>
    private static readonly FrozenDictionary<BuiltInType, string> BuiltInTypeNames = new Dictionary<BuiltInType, string>
    {
        [BuiltInType.Null] = "Variant",
        [BuiltInType.Boolean] = "bool",
        [BuiltInType.SByte] = "sbyte",
        [BuiltInType.Byte] = "byte",
        [BuiltInType.Int16] = "short",
        [BuiltInType.UInt16] = "ushort",
        [BuiltInType.Int32] = "int",
        [BuiltInType.UInt32] = "uint",
        [BuiltInType.Int64] = "long",
        [BuiltInType.UInt64] = "ulong",
        [BuiltInType.Float] = "float",
        [BuiltInType.Double] = "double",
        [BuiltInType.String] = "string",
        [BuiltInType.DateTime] = "DateTime",
        [BuiltInType.Guid] = "Uuid",
        [BuiltInType.ByteString] = "byte[]",
        [BuiltInType.XmlElement] = "XmlElement",
        [BuiltInType.NodeId] = "NodeId",
        [BuiltInType.ExpandedNodeId] = "ExpandedNodeId",
        [BuiltInType.StatusCode] = "StatusCode",
        [BuiltInType.QualifiedName] = "QualifiedName",
        [BuiltInType.LocalizedText] = "LocalizedText",
        [BuiltInType.ExtensionObject] = "ExtensionObject",
        [BuiltInType.DataValue] = "DataValue",
        [BuiltInType.Variant] = "Variant",
        [BuiltInType.DiagnosticInfo] = "DiagnosticInfo",
        [BuiltInType.Number] = "Variant",
        [BuiltInType.Integer] = "Variant",
        [BuiltInType.UInteger] = "Variant",
        [BuiltInType.Enumeration] = "int",
    }.ToFrozenDictionary();

    /// <summary>
    /// The built-in type of a DataType, or <see cref="BuiltInType.Null"/> when it isn't a standard DataType with one.
    /// </summary>
    /// <param name="dataType">The DataType's node id.</param>
    /// <returns>The built-in type.</returns>
    public static BuiltInType GetBuiltInType(NodeId dataType)
        => TryGetStandardId(dataType, out var id) && BuiltInTypes.TryGetValue(id, out var builtInType)
            ? builtInType
            : BuiltInType.Null;

    /// <summary>
    /// The .NET type name of a single value of a built-in type, e.g. <c>int</c> for Int32.
    /// </summary>
    /// <param name="builtInType">The built-in type.</param>
    /// <returns>The type name.</returns>
    public static string GetTypeName(BuiltInType builtInType)
        => BuiltInTypeNames.TryGetValue(builtInType, out var name)
            ? name
            : BuiltInTypeNames[BuiltInType.Null];

    private static bool TryGetStandardId(
        NodeId dataType,
        out uint id)
    {
        id = 0;
        return !dataType.IsNull &&
               dataType.NamespaceIndex == 0 &&
               dataType.IdType == IdType.Numeric &&
               dataType.TryGetValue(out id);
    }
}