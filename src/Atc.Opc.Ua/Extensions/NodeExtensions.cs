// ReSharper disable InvertIf
namespace Atc.Opc.Ua.Extensions;

internal static class NodeExtensions
{
    public static NodeVariable? MapToNodeVariableWithValue(
        this Node? node,
        string? parentNodeId,
        DataValue? nodeDataValue,
        ResolvedDataTypeInfo resolvedTypeInfo)
    {
        if (node is null)
        {
            return null;
        }

        var data = node.MapToNodeVariable(parentNodeId, resolvedTypeInfo);
        if (nodeDataValue is { } dataValue)
        {
            data.SampleValue = dataValue.WrappedValue.ToInvariantString() ?? dataValue.ToString();
        }

        return data;
    }

    public static NodeObject? MapToNodeObject(
        this Node? node,
        string? parentNodeId)
    {
        if (node is null)
        {
            return null;
        }

        var result = new NodeObject
        {
            NodeId = node.NodeId.ToString(),
            NodeIdentifier = node.NodeId.GetIdentifierText(),
            NodeClass = Enum<NodeClassType>.Parse(node.NodeClass.ToString()),
            DisplayName = node.DisplayName.Text ?? string.Empty,
        };

        if (!string.IsNullOrEmpty(parentNodeId))
        {
            result.ParentNodeId = parentNodeId;
        }

        return result;
    }

    /// <summary>
    /// Maps an OPC UA Node to a NodeVariable, with its data type as the resolver resolved it.
    /// </summary>
    /// <param name="node">The OPC UA node.</param>
    /// <param name="parentNodeId">The parent node ID.</param>
    /// <param name="resolvedTypeInfo">The data type, from <see cref="DataTypeInfoResolver"/>.</param>
    /// <returns>The NodeVariable.</returns>
    private static NodeVariable MapToNodeVariable(
        this Node node,
        string? parentNodeId,
        ResolvedDataTypeInfo resolvedTypeInfo)
    {
        var data = new NodeVariable
        {
            NodeId = node.NodeId.ToString(),
            NodeIdentifier = node.NodeId.GetIdentifierText(),
            NodeClass = Enum<NodeClassType>.Parse(node.NodeClass.ToString()),
            DisplayName = node.DisplayName.Text ?? string.Empty,
        };

        if (!string.IsNullOrEmpty(parentNodeId))
        {
            data.ParentNodeId = parentNodeId;
        }

        data.DataTypeOpcUa = resolvedTypeInfo.OpcUaDataType;
        data.DataTypeDotnet = resolvedTypeInfo.DotNetType;

        return data;
    }
}