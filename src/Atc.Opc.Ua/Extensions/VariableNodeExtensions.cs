namespace Atc.Opc.Ua.Extensions;

internal static class VariableNodeExtensions
{
    public static OpcUaDataType CreateBasicOpcUaDataType(
        this VariableNode variableNode)
    {
        ArgumentNullException.ThrowIfNull(variableNode);

        var builtInType = StandardDataTypes.GetBuiltInType(variableNode.DataType);
        var isBuiltIn = builtInType != BuiltInType.Null;

        return new OpcUaDataType
        {
            NodeId = variableNode.DataType.ToString(),
            Name = isBuiltIn ? builtInType.ToString() : variableNode.GetNonBuiltInTypeName(),
            DisplayName = isBuiltIn ? builtInType.ToString() : variableNode.GetNonBuiltInTypeName(),
            IdentifierType = variableNode.DataType.IdType.GetIdentifierTypeName(),
            Identifier = variableNode.DataType.GetIdentifierAsString(),
            Kind = isBuiltIn ? OpcUaTypeKind.Primitive : OpcUaTypeKind.Unknown,
            IsArray = variableNode.IsArray(),
        };
    }

    public static DotNetTypeDescriptor CreateBasicDotNetTypeDescriptor(
        this VariableNode variableNode)
    {
        ArgumentNullException.ThrowIfNull(variableNode);

        var builtInType = StandardDataTypes.GetBuiltInType(variableNode.DataType);
        var isBuiltIn = builtInType != BuiltInType.Null;
        var isArray = variableNode.IsArray();

        var clrType = isArray
            ? StandardDataTypes.GetTypeName(builtInType, variableNode.ValueRank.GetArrayDimensionCount())
            : StandardDataTypes.GetScalarTypeName(variableNode.DataType);

        if (!isArray)
        {
            return new DotNetTypeDescriptor
            {
                Kind = isBuiltIn ? DotNetTypeKind.Primitive : DotNetTypeKind.Unknown,
                Name = isBuiltIn ? builtInType.ToString() : variableNode.GetNonBuiltInTypeName(),
                ClrTypeName = clrType,
            };
        }

        var elementClrType = isBuiltIn
            ? StandardDataTypes.GetTypeName(builtInType, ValueRanks.Scalar)
            : "object";

        return new DotNetTypeDescriptor
        {
            Kind = DotNetTypeKind.Array,
            Name = clrType,
            ClrTypeName = clrType,
            ArrayElementType = new DotNetTypeDescriptor
            {
                Kind = isBuiltIn ? DotNetTypeKind.Primitive : DotNetTypeKind.Unknown,
                Name = isBuiltIn ? builtInType.ToString() : variableNode.GetNonBuiltInTypeName(),
                ClrTypeName = elementClrType,
            },
        };
    }

    /// <summary>
    /// Whether the variable is an array, by its ValueRank, see <see cref="ValueRankExtensions"/>.
    /// </summary>
    /// <param name="variableNode">The variable.</param>
    /// <returns><see langword="true"/> for an array.</returns>
    internal static bool IsArray(this VariableNode variableNode)
        => variableNode.ValueRank.IsArray();

    private static string GetNonBuiltInTypeName(this VariableNode variableNode)
    {
        var identifier = variableNode.DataType.GetIdentifierAsString();
        return string.IsNullOrEmpty(identifier) ? "N/A" : identifier;
    }
}