namespace Atc.Opc.Ua.Protocol.Mappers;

/// <summary>
/// The .NET type name of each built-in type, as the library names them.
/// </summary>
/// <remarks>
/// Consumers store these names and map them to their own types, so they're fixed here rather than taken from the
/// OPC UA stack, whose own types can change between its versions. The snapshot tests in
/// <c>test/Atc.Opc.Ua.Tests/Snapshots</c> check every name.
/// </remarks>
internal static class StandardDataTypes
{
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
    /// The .NET type name of a single value of a built-in type, e.g. <c>int</c> for Int32.
    /// </summary>
    /// <param name="builtInType">The built-in type.</param>
    /// <returns>The type name.</returns>
    public static string GetTypeName(BuiltInType builtInType)
        => BuiltInTypeNames.TryGetValue(builtInType, out var name)
            ? name
            : BuiltInTypeNames[BuiltInType.Null];
}