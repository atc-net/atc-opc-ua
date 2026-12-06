namespace Atc.Opc.Ua.Services;

/// <summary>
/// Provides functionality to interact with an OPC UA server for writing node variables.
/// </summary>
[SuppressMessage("Design", "MA0048:File name must match type name", Justification = "OK - By Design")]
[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "OK")]
public partial class OpcUaClient
{
    /// <inheritdoc/>
    public Task WriteNodeAsync(
        string nodeId,
        object value,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);

        List<WriteValue> nodesToWriteCollection = [BuildWriteValue(nodeId.Trim(), value, nameof(value))];

        return WriteNodeValueCollectionAsync(nodesToWriteCollection, cancellationToken).NormalizeCancellation(cancellationToken);
    }

    /// <inheritdoc/>
    public Task WriteNodeTextAsync(
        string nodeId,
        string text,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        ArgumentNullException.ThrowIfNull(text);

        return InvokeWriteNodeTextAsync(nodeId.Trim(), text, cancellationToken).NormalizeCancellation(cancellationToken);
    }

    /// <inheritdoc/>
    public Task WriteNodesAsync(
        IDictionary<string, object> nodesToWrite,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(nodesToWrite);

        if (nodesToWrite.Count == 0)
        {
            throw new ArgumentException("At least one node to write is needed.", nameof(nodesToWrite));
        }

        if (nodesToWrite.Keys.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("A node id is missing or blank.", nameof(nodesToWrite));
        }

        var nodesToWriteCollection = new List<WriteValue>(nodesToWrite.Count);
        foreach (var (nodeId, value) in nodesToWrite)
        {
            nodesToWriteCollection.Add(BuildWriteValue(nodeId.Trim(), value, nameof(nodesToWrite)));
        }

        return WriteNodeValueCollectionAsync(nodesToWriteCollection, cancellationToken).NormalizeCancellation(cancellationToken);
    }

    /// <summary>
    /// Reads the variable's data type, converts the text by it, and writes the value.
    /// </summary>
    /// <param name="nodeId">The variable.</param>
    /// <param name="text">The value as text.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <exception cref="ArgumentException">
    /// The node isn't a variable, its data type can't be written as text, or the text isn't a valid value of it.
    /// </exception>
    /// <exception cref="ServiceResultException">The variable doesn't exist, or the server rejected the value.</exception>
    private async Task InvokeWriteNodeTextAsync(
        string nodeId,
        string text,
        CancellationToken cancellationToken)
    {
        EnsureConnected();

        var node = await ReadNodeOrDefaultAsync(nodeId, cancellationToken)
                   ?? throw new ServiceResultException(StatusCodes.BadNodeIdUnknown, $"Node '{nodeId}' doesn't exist.");

        if (node is not VariableNode variable)
        {
            throw WrongNodeClass(nodeId, node.NodeClass, NodeClass.Variable, nameof(nodeId));
        }

        // A value rank of 0 or more is an array; below 0, the variable holds a single value.
        if (variable.ValueRank >= ValueRanks.OneOrMoreDimensions)
        {
            throw new ArgumentException($"Node '{nodeId}' is an array, which can't be written as text.", nameof(nodeId));
        }

        // The built-in type the value is sent as, e.g. Enumeration for an enum of the server's own
        var builtInType = await TypeInfo.GetBuiltInTypeAsync(variable.DataType, CurrentSession.TypeTree, cancellationToken);
        if (!TextValueConverter.IsSupported(builtInType))
        {
            throw new ArgumentException($"Node '{nodeId}' has the data type {builtInType}, which can't be written as text.", nameof(nodeId));
        }

        if (!TextValueConverter.TryToVariant(builtInType, text, out var value))
        {
            throw new ArgumentException(
                builtInType == BuiltInType.Enumeration
                    ? $"'{text}' isn't a valid value for node '{nodeId}'; an enum value is written as its number."
                    : $"'{text}' isn't a valid {builtInType} for node '{nodeId}'.",
                nameof(text));
        }

        List<WriteValue> nodesToWriteCollection =
        [
            new()
            {
                NodeId = variable.NodeId,
                AttributeId = Attributes.Value,
                Value = new DataValue(value),
            },
        ];

        await WriteNodeValueCollectionAsync(nodesToWriteCollection, cancellationToken);
    }

    /// <summary>
    /// Writes the values in one call, and checks the server's result for every node.
    /// </summary>
    /// <param name="nodesToWriteCollection">The nodes and values to write.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <exception cref="ServiceResultException">The server rejected a value, with the first failed node's status code.</exception>
    private async Task WriteNodeValueCollectionAsync(
        List<WriteValue> nodesToWriteCollection,
        CancellationToken cancellationToken)
    {
        EnsureConnected();

        var writeResponse = await CurrentSession.WriteAsync(requestHeader: null, nodesToWriteCollection, cancellationToken);
        if (writeResponse is null || writeResponse.Results.Count != nodesToWriteCollection.Count)
        {
            throw new ServiceResultException(StatusCodes.BadUnexpectedError, "The server didn't return a result for every node written.");
        }

        List<(NodeId NodeId, uint Code)> failed = [.. nodesToWriteCollection
            .Zip(writeResponse.Results.ToArray() ?? [], (node, result) => (node.NodeId, result.Code))
            .Where(x => StatusCode.IsBad(x.Code))];

        if (failed.Count == 0)
        {
            return;
        }

        var details = string.Join(", ", failed.Select(x => $"'{x.NodeId}': {GetStatusCodeName(x.Code) ?? $"0x{x.Code:X8}"}"));
        throw new ServiceResultException(failed[0].Code, $"Writing failed for {details}.");
    }

    /// <summary>
    /// Builds the WriteValue for a node.
    /// </summary>
    /// <param name="nodeId">The node identifier.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="paramName">The caller's parameter, for an exception.</param>
    /// <returns>A WriteValue object ready for being sent to the server.</returns>
    /// <exception cref="ArgumentException">The node id isn't valid, or the value's type has no OPC UA type.</exception>
    private static WriteValue BuildWriteValue(
        string nodeId,
        object value,
        string paramName)
        => new()
        {
            NodeId = NodeIdParser.Parse(nodeId, paramName),
            AttributeId = Attributes.Value,
            Value = new DataValue(VariantExtensions.ToVariant(value, paramName)),
        };
}