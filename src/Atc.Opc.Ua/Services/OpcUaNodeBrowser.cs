// ReSharper disable InvertIf
namespace Atc.Opc.Ua.Services;

/// <summary>
/// Provides lazy, single-level address space browsing and attribute reading
/// for OPC UA nodes.
/// </summary>
[SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Data type names are best effort.")]
public partial class OpcUaNodeBrowser : IOpcUaNodeBrowser
{
    private const string NotConnectedMessage = "The client isn't connected. Call ConnectAsync first.";

    private readonly ILogger<OpcUaNodeBrowser> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="OpcUaNodeBrowser"/> class.
    /// </summary>
    /// <param name="loggerFactory">The loggers, or <see langword="null"/> for no logging.</param>
    public OpcUaNodeBrowser(ILoggerFactory? loggerFactory = null)
        => logger = (loggerFactory ?? NullLoggerFactory.Instance).CreateLogger<OpcUaNodeBrowser>();

    /// <inheritdoc/>
    public Task<IList<NodeBrowseResult>> BrowseChildrenAsync(
        IOpcUaClient client,
        string parentNodeId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentException.ThrowIfNullOrWhiteSpace(parentNodeId);

        return InvokeBrowseChildrenAsync(GetSession(client), parentNodeId.Trim(), cancellationToken).NormalizeCancellation(cancellationToken);
    }

    /// <inheritdoc/>
    public Task<NodeAttributeSet?> ReadNodeAttributesAsync(
        IOpcUaClient client,
        string nodeId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);

        return InvokeReadNodeAttributesAsync(GetSession(client), nodeId.Trim(), cancellationToken).NormalizeCancellation(cancellationToken);
    }

    /// <summary>
    /// The client's session, for the calls that need a connection.
    /// </summary>
    /// <param name="client">The client.</param>
    /// <returns>The connected session.</returns>
    /// <exception cref="InvalidOperationException">The client isn't connected.</exception>
    private static ISession GetSession(IOpcUaClient client)
        => client.IsConnected() && client.Session is { } session
            ? session
            : throw new InvalidOperationException(NotConnectedMessage);

    /// <summary>
    /// Browses one level below the node.
    /// </summary>
    /// <param name="session">The connected session.</param>
    /// <param name="parentNodeId">The node whose children are browsed.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The children.</returns>
    private async Task<IList<NodeBrowseResult>> InvokeBrowseChildrenAsync(
        ISession session,
        string parentNodeId,
        CancellationToken cancellationToken)
    {
        LogBrowseChildren(parentNodeId);

        var browser = BrowserFactory.GetForwardBrowser(session);
        var references = await browser.BrowseAsync(NodeIdParser.Parse(parentNodeId, nameof(parentNodeId)), cancellationToken);

        var results = new List<NodeBrowseResult>(references.Count);
        var variables = new List<(NodeBrowseResult Result, NodeId NodeId)>();

        foreach (var reference in references.ToList())
        {
            var nodeClass = reference.NodeClass.ToNodeClassType();

            var browseResult = new NodeBrowseResult
            {
                NodeId = reference.NodeId.ToString(),
                DisplayName = reference.DisplayName.Text ?? string.Empty,
                BrowseName = reference.BrowseName.Name ?? string.Empty,
                NodeClass = nodeClass,
                HasChildren = nodeClass is NodeClassType.Object or NodeClassType.Variable,
            };

            results.Add(browseResult);

            var nodeId = ExpandedNodeId.ToNodeId(reference.NodeId, session.NamespaceUris);
            if (nodeClass == NodeClassType.Variable && !nodeId.IsNull)
            {
                variables.Add((browseResult, nodeId));
            }
        }

        await SetDataTypeNamesAsync(session, variables, cancellationToken);

        LogBrowseChildrenSucceeded(parentNodeId, results.Count);
        return results;
    }

    /// <summary>
    /// Reads the node's attributes, and for a variable its value, data type and access level.
    /// </summary>
    /// <param name="session">The connected session.</param>
    /// <param name="nodeId">The node.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The attributes, or <see langword="null"/> when the node doesn't exist.</returns>
    private async Task<NodeAttributeSet?> InvokeReadNodeAttributesAsync(
        ISession session,
        string nodeId,
        CancellationToken cancellationToken)
    {
        LogReadAttributes(nodeId);

        Node? node;

        try
        {
            node = await session.ReadNodeAsync(NodeIdParser.Parse(nodeId, nameof(nodeId)), cancellationToken);
        }
        catch (ServiceResultException ex) when (ex.StatusCode == StatusCodes.BadNodeIdUnknown)
        {
            node = null;
        }

        if (node is null)
        {
            return null;
        }

        var attributes = new NodeAttributeSet
        {
            NodeId = nodeId,
            DisplayName = node.DisplayName.Text ?? string.Empty,
            BrowseName = node.BrowseName.Name ?? string.Empty,
            NodeClass = node.NodeClass.ToNodeClassType(),
            Description = node.Description.Text,
        };

        if (node is VariableNode variableNode)
        {
            await PopulateVariableAttributesAsync(
                session,
                nodeId,
                variableNode,
                attributes,
                cancellationToken);
        }

        LogReadAttributesSucceeded(nodeId);
        return attributes;
    }

    private static async Task PopulateVariableAttributesAsync(
        ISession session,
        string nodeId,
        VariableNode variableNode,
        NodeAttributeSet attributes,
        CancellationToken cancellationToken)
    {
        // Read value with timestamps
        ReadValueId[] nodesToRead =
        [
            new()
            {
                NodeId = NodeIdParser.Parse(nodeId, nameof(nodeId)),
                AttributeId = Attributes.Value,
            },
        ];

        var readResponse = await session.ReadAsync(
            requestHeader: null,
            0,
            TimestampsToReturn.Both,
            nodesToRead,
            cancellationToken);

        if (readResponse?.Results.Count > 0)
        {
            var dataValue = readResponse.Results[0];
            attributes.Value = dataValue.WrappedValue.ToInvariantString();
            attributes.StatusCode = dataValue.StatusCode.Code;
            attributes.ServerTimestamp = dataValue.ServerTimestamp.ToTimestamp();
        }

        // Resolve data type name
        var dataTypeId = variableNode.DataType;
        if (!dataTypeId.IsNull)
        {
            try
            {
                var (names, errors) = await session.ReadDisplayNameAsync([dataTypeId], cancellationToken);
                attributes.DataTypeName = ServiceResult.IsGood(errors[0]) ? names[0] : null;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested && !ex.IsConnectionFailure())
            {
                // Best-effort: DataType name resolution is not critical
            }
        }

        // Access level
        attributes.AccessLevel = variableNode.AccessLevel;
        attributes.UserAccessLevel = variableNode.UserAccessLevel;
        attributes.IsWritable = (variableNode.AccessLevel & AccessLevels.CurrentWrite) != 0;
    }

    /// <summary>
    /// Sets the data type name of the variables, best effort: in 2 reads, one for their data types, e.g. <c>i=10</c>,
    /// and one for the names of those data types, e.g. <c>Float</c>. A name the server can't give stays
    /// <see langword="null"/>.
    /// </summary>
    /// <param name="session">The connected session.</param>
    /// <param name="variables">The variables, with the node id to read each one's data type from.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    private static async Task SetDataTypeNamesAsync(
        ISession session,
        IReadOnlyList<(NodeBrowseResult Result, NodeId NodeId)> variables,
        CancellationToken cancellationToken)
    {
        if (variables.Count == 0)
        {
            return;
        }

        try
        {
            // Read 1: the variables, for their data types, e.g. i=10 for Float; NodeId.Null when the server can't give it.
            var (nodes, _) = await session.ReadNodesAsync(
                [.. variables.Select(x => x.NodeId)],
                NodeClass.Variable,
                ct: cancellationToken);

            var dataTypeIds = new NodeId[variables.Count];
            for (var i = 0; i < variables.Count; i++)
            {
                dataTypeIds[i] = nodes[i] is VariableNode variableNode ? variableNode.DataType : NodeId.Null;
            }

            List<NodeId> distinct = [.. dataTypeIds.Where(x => !x.IsNull).Distinct()];
            if (distinct.Count == 0)
            {
                return;
            }

            // Read 2: the names of those data types, e.g. Float.
            var (names, errors) = await session.ReadDisplayNameAsync([.. distinct], cancellationToken);

            var nameById = new Dictionary<NodeId, string>(distinct.Count);
            for (var i = 0; i < distinct.Count; i++)
            {
                if (ServiceResult.IsGood(errors[i]))
                {
                    nameById[distinct[i]] = names[i];
                }
            }

            for (var i = 0; i < variables.Count; i++)
            {
                variables[i].Result.DataTypeName = nameById.GetValueOrDefault(dataTypeIds[i]);
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && !ex.IsConnectionFailure())
        {
            // Best-effort: data type resolution is not critical for browsing
        }
    }
}