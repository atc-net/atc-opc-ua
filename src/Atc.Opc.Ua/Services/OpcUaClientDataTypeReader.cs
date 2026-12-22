namespace Atc.Opc.Ua.Services;

/// <summary>
/// Provides functionality for reading OPC UA DataType definitions.
/// </summary>
[SuppressMessage("Design", "MA0048:File name must match type name", Justification = "OK - By Design")]
public partial class OpcUaClient
{
    /// <inheritdoc/>
    public Task<OpcUaEnumDataType?> ReadEnumDataTypeAsync(
        string dataTypeNodeId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataTypeNodeId);

        return InvokeReadEnumDataTypeAsync(dataTypeNodeId.Trim(), nameof(dataTypeNodeId), cancellationToken).NormalizeCancellation(cancellationToken);
    }

    /// <inheritdoc/>
    public Task<IList<OpcUaEnumDataType>> ReadEnumDataTypesAsync(
        string[] dataTypeNodeIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dataTypeNodeIds);

        if (dataTypeNodeIds.Length == 0)
        {
            throw new ArgumentException("At least one DataType node id is needed.", nameof(dataTypeNodeIds));
        }

        if (dataTypeNodeIds.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("A DataType node id is missing or blank.", nameof(dataTypeNodeIds));
        }

        return InvokeReadEnumDataTypesAsync([.. dataTypeNodeIds.Select(x => x.Trim())], cancellationToken)
            .NormalizeCancellation(cancellationToken);
    }

    /// <summary>
    /// Reads an enum DataType, trying its DataTypeDefinition, then its EnumValues, then its EnumStrings.
    /// </summary>
    /// <param name="dataTypeNodeId">The DataType node, e.g. <c>i=852</c>.</param>
    /// <param name="paramName">The public call's parameter that gave the node, for an exception.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The enum DataType, or <see langword="null"/> when the node doesn't exist.</returns>
    /// <exception cref="ArgumentException">The node isn't a DataType, or isn't an enumeration.</exception>
    private async Task<OpcUaEnumDataType?> InvokeReadEnumDataTypeAsync(
        string dataTypeNodeId,
        string paramName,
        CancellationToken cancellationToken)
    {
        EnsureConnected();

        LogSessionReadEnumDataType(dataTypeNodeId);

        var readNode = await ReadNodeOrDefaultAsync(dataTypeNodeId, paramName, cancellationToken);
        if (readNode is null)
        {
            return null;
        }

        if (readNode.NodeClass != NodeClass.DataType)
        {
            throw WrongNodeClass(dataTypeNodeId, readNode.NodeClass, NodeClass.DataType, paramName);
        }

        var enumDataType = new OpcUaEnumDataType
        {
            NodeId = dataTypeNodeId,
            Name = readNode.BrowseName.Name ?? string.Empty,
            DisplayName = readNode.DisplayName.Text ?? string.Empty,
            Description = readNode.Description.Text ?? string.Empty,
        };

        var enumMembers = await enumMemberResolver.ResolveAsync(CurrentSession, readNode.NodeId, cancellationToken)
            ?? throw new ArgumentException($"DataType '{dataTypeNodeId}' isn't an enumeration, or has no enum definition.", paramName);

        enumDataType.Members = enumMembers.Members;
        enumDataType.HasEnumValues = enumMembers.HasEnumValues;
        LogSessionReadEnumDataTypeSucceeded(dataTypeNodeId, enumDataType.Members.Count);

        return enumDataType;
    }

    /// <summary>
    /// Reads several enum DataTypes, one at a time.
    /// </summary>
    /// <param name="dataTypeNodeIds">The DataType nodes.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The enum DataTypes, in the order of <paramref name="dataTypeNodeIds"/>; a node that doesn't exist is left out, with a warning.</returns>
    private async Task<IList<OpcUaEnumDataType>> InvokeReadEnumDataTypesAsync(
        string[] dataTypeNodeIds,
        CancellationToken cancellationToken)
    {
        EnsureConnected();

        var result = new List<OpcUaEnumDataType>(dataTypeNodeIds.Length);
        foreach (var dataTypeNodeId in dataTypeNodeIds)
        {
            var enumDataType = await InvokeReadEnumDataTypeAsync(dataTypeNodeId, nameof(dataTypeNodeIds), cancellationToken);
            if (enumDataType is null)
            {
                LogSessionNodeLeftOut(dataTypeNodeId);
                continue;
            }

            result.Add(enumDataType);
        }

        return result;
    }
}