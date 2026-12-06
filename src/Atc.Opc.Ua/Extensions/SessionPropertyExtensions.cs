namespace Atc.Opc.Ua.Extensions;

/// <summary>
/// Reads a node's attributes and properties from the server, every time, so the answer is never an old one. A property
/// is a variable a node points to with HasProperty, e.g. a method's InputArguments or an enum DataType's EnumValues.
/// The methods don't catch errors; each caller decides what a failure means.
/// </summary>
internal static class SessionPropertyExtensions
{
    /// <summary>
    /// Reads a property's value: finds the property by its browse name, then reads its value.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="nodeId">The node that has the property.</param>
    /// <param name="propertyName">The property's browse name, e.g. <see cref="BrowseNames.InputArguments"/>.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>
    /// The value, or <see cref="Variant.Null"/> when the node has no such property, or the server gives a bad status for
    /// its value.
    /// </returns>
    /// <exception cref="ServiceResultException">The browse failed, e.g. with <c>BadNodeIdUnknown</c> for a node that doesn't exist.</exception>
    public static async Task<Variant> ReadPropertyValueAsync(
        this ISession session,
        NodeId nodeId,
        string propertyName,
        CancellationToken cancellationToken)
    {
        var browser = new Browser(session)
        {
            BrowseDirection = BrowseDirection.Forward,
            ReferenceTypeId = ReferenceTypeIds.HasProperty,
            IncludeSubtypes = true,
            NodeClassMask = (int)NodeClass.Variable,
        };

        var references = await browser.BrowseAsync(nodeId, cancellationToken);

        NodeId? propertyNodeId = null;
        foreach (var reference in references)
        {
            if (string.Equals(reference.BrowseName.Name, propertyName, StringComparison.Ordinal))
            {
                propertyNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, session.NamespaceUris);
                break;
            }
        }

        return propertyNodeId is null
            ? Variant.Null
            : await session.ReadAttributeAsync(propertyNodeId.Value, Attributes.Value, cancellationToken);
    }

    /// <summary>
    /// Reads one attribute of one node.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="nodeId">The node.</param>
    /// <param name="attributeId">The attribute, e.g. <see cref="Attributes.Value"/>.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The value, or <see cref="Variant.Null"/> when the server gives none or a bad status.</returns>
    public static async Task<Variant> ReadAttributeAsync(
        this ISession session,
        NodeId nodeId,
        uint attributeId,
        CancellationToken cancellationToken)
    {
        ReadValueId[] nodesToRead =
        [
            new()
            {
                NodeId = nodeId,
                AttributeId = attributeId,
            },
        ];

        var readResponse = await session.ReadAsync(
            requestHeader: null,
            0,
            TimestampsToReturn.Neither,
            nodesToRead,
            cancellationToken);

        if (readResponse.Results.Count == 0 ||
            StatusCode.IsBad(readResponse.Results[0].StatusCode))
        {
            return Variant.Null;
        }

        return readResponse.Results[0].WrappedValue;
    }
}