// ReSharper disable InvertIf
namespace Atc.Opc.Ua.Resolvers;

/// <summary>
/// Reads an enum DataType's members from the server: from its DataTypeDefinition attribute (OPC UA 1.04+), else its
/// EnumValues property, else its EnumStrings property. The first that gives members wins.
/// </summary>
internal sealed partial class EnumMemberResolver
{
    private readonly ILogger logger;

    public EnumMemberResolver(ILogger logger)
        => this.logger = logger;

    /// <summary>
    /// Reads the members of an enum DataType.
    /// </summary>
    /// <param name="session">The session to read with.</param>
    /// <param name="dataTypeNodeId">The DataType node.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>
    /// The members, or <see langword="null"/> when the DataType isn't an enum, or none of the three gives members.
    /// </returns>
    public async Task<EnumMembers?> ResolveAsync(
        ISession session,
        NodeId dataTypeNodeId,
        CancellationToken cancellationToken)
        => await TryReadDataTypeDefinitionAsync(session, dataTypeNodeId, cancellationToken)
           ?? await TryReadEnumValuesPropertyAsync(session, dataTypeNodeId, cancellationToken)
           ?? await TryReadEnumStringsPropertyAsync(session, dataTypeNodeId, cancellationToken);

    /// <summary>
    /// Tries to read the DataTypeDefinition attribute (OPC UA 1.04+).
    /// </summary>
    private async Task<EnumMembers?> TryReadDataTypeDefinitionAsync(
        ISession session,
        NodeId dataTypeNodeId,
        CancellationToken cancellationToken)
    {
        try
        {
            var value = await ReadValueAsync(session, dataTypeNodeId, Attributes.DataTypeDefinition, cancellationToken);
            if (value is { } definition &&
                definition.TryGetStructure<EnumDefinition>(out EnumDefinition? enumDefinition))
            {
                var members = new List<OpcUaEnumMember>(enumDefinition.Fields.Count);
                foreach (var field in enumDefinition.Fields)
                {
                    members.Add(new OpcUaEnumMember
                    {
                        Value = field.Value,
                        Name = field.Name ?? string.Empty,
                        DisplayName = field.DisplayName.Text ?? field.Name ?? string.Empty,
                        Description = field.Description.Text ?? string.Empty,
                    });
                }

                return ToEnumMembers(members, hasEnumValues: true);
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && !ex.IsConnectionFailure())
        {
            LogReadDataTypeDefinitionFailed(ex, dataTypeNodeId.ToString());
        }

        return null;
    }

    /// <summary>
    /// Tries to read the EnumValues property (ExtensionObject[] containing EnumValueType), e.g. on
    /// SimaticOperatingState.
    /// </summary>
    private async Task<EnumMembers?> TryReadEnumValuesPropertyAsync(
        ISession session,
        NodeId dataTypeNodeId,
        CancellationToken cancellationToken)
    {
        try
        {
            var enumValuesNodeId = await FindPropertyNodeIdAsync(session, dataTypeNodeId, "EnumValues", cancellationToken);
            if (enumValuesNodeId is null)
            {
                return null;
            }

            var value = await ReadValueAsync(session, enumValuesNodeId.Value, Attributes.Value, cancellationToken);
            if (value is { } enumValues &&
                enumValues.TryGetValue(out ArrayOf<ExtensionObject> extensionObjects))
            {
                var members = new List<OpcUaEnumMember>();
                foreach (var extensionObject in extensionObjects)
                {
                    if (extensionObject.TryGetValue<EnumValueType>(out var enumValue))
                    {
                        members.Add(new OpcUaEnumMember
                        {
                            Value = enumValue.Value,
                            Name = enumValue.DisplayName.Text ?? string.Empty,
                            DisplayName = enumValue.DisplayName.Text ?? string.Empty,
                            Description = enumValue.Description.Text ?? string.Empty,
                        });
                    }
                }

                return ToEnumMembers(members, hasEnumValues: true);
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && !ex.IsConnectionFailure())
        {
            LogReadEnumValuesFailed(ex, dataTypeNodeId.ToString());
        }

        return null;
    }

    /// <summary>
    /// Tries to read the EnumStrings property (LocalizedText[]), e.g. on the standard ServerState. A member's value is
    /// its position.
    /// </summary>
    private async Task<EnumMembers?> TryReadEnumStringsPropertyAsync(
        ISession session,
        NodeId dataTypeNodeId,
        CancellationToken cancellationToken)
    {
        try
        {
            var enumStringsNodeId = await FindPropertyNodeIdAsync(session, dataTypeNodeId, "EnumStrings", cancellationToken);
            if (enumStringsNodeId is null)
            {
                return null;
            }

            var value = await ReadValueAsync(session, enumStringsNodeId.Value, Attributes.Value, cancellationToken);
            if (value is { } enumStrings &&
                enumStrings.TryGetValue(out ArrayOf<LocalizedText> localizedTexts))
            {
                var members = new List<OpcUaEnumMember>(localizedTexts.Count);
                for (var i = 0; i < localizedTexts.Count; i++)
                {
                    var text = localizedTexts[i].Text ?? string.Empty;
                    members.Add(new OpcUaEnumMember
                    {
                        Value = i,
                        Name = text,
                        DisplayName = text,
                        Description = string.Empty,
                    });
                }

                return ToEnumMembers(members, hasEnumValues: false);
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && !ex.IsConnectionFailure())
        {
            LogReadEnumStringsFailed(ex, dataTypeNodeId.ToString());
        }

        return null;
    }

    /// <summary>
    /// Finds a property node by browsing for a HasProperty reference with the given name.
    /// </summary>
    private async Task<NodeId?> FindPropertyNodeIdAsync(
        ISession session,
        NodeId parentNodeId,
        string propertyName,
        CancellationToken cancellationToken)
    {
        try
        {
            var browser = new Browser(session)
            {
                BrowseDirection = BrowseDirection.Forward,
                ReferenceTypeId = ReferenceTypeIds.HasProperty,
                IncludeSubtypes = true,
                NodeClassMask = (int)NodeClass.Variable,
            };

            var references = await browser.BrowseAsync(parentNodeId, cancellationToken);
            foreach (var reference in references)
            {
                if (string.Equals(reference.BrowseName.Name, propertyName, StringComparison.Ordinal))
                {
                    return ExpandedNodeId.ToNodeId(reference.NodeId, session.NamespaceUris);
                }
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && !ex.IsConnectionFailure())
        {
            LogBrowsePropertyFailed(ex, parentNodeId.ToString(), propertyName);
        }

        return null;
    }

    /// <summary>
    /// Reads one attribute of one node.
    /// </summary>
    /// <returns>The value, or <see langword="null"/> when the server gives none or a bad status.</returns>
    private static async Task<Variant?> ReadValueAsync(
        ISession session,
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
            return null;
        }

        return readResponse.Results[0].WrappedValue;
    }

    /// <summary>
    /// The members, or <see langword="null"/> when there are none, so the next way is tried.
    /// </summary>
    private static EnumMembers? ToEnumMembers(
        List<OpcUaEnumMember> members,
        bool hasEnumValues)
        => members.Count > 0
            ? new EnumMembers(members, hasEnumValues)
            : null;
}