namespace Atc.Opc.Ua.Simulation.Layout;

/// <summary>
/// The NodeIds of a layout. Two jobs: naming the children the simulator creates (array elements and structure members)
/// after their parent, and checking that a NodeId is in one of the layout's namespaces.
/// </summary>
/// <remarks>
/// A NodeId as text has two parts: the namespace, by index (<c>ns=2;</c>) or by URI (<c>nsu=urn:atc:sim:plant;</c>),
/// and the identifier, which is text (<c>s=Line.pump</c>), a number (<c>i=1001</c>), a GUID (<c>g=…</c>) or bytes
/// (<c>b=…</c>).
/// </remarks>
internal static class LayoutNodeIds
{
    /// <summary>
    /// The namespace index of a layout's first namespace: <c>ns=0</c> is OPC UA's own, and <c>ns=1</c> the server's.
    /// </summary>
    public const int FirstNamespaceIndex = 2;

    /// <summary>
    /// The name of a structure's encoding node, added to the structure type's NodeId, e.g. <c>ns=2;s=MotorType</c> gives
    /// <c>ns=2;s=MotorType.DefaultBinary</c>. The encoding node tells clients how a value of the structure is packed
    /// into bytes; the layout never writes it. The name comes from <c>Default Binary</c>, OPC UA's standard name for
    /// the encoding that packs values as bytes (OPC UA also has <c>Default XML</c> and <c>Default JSON</c>, which the
    /// simulator doesn't create).
    /// </summary>
    public const string EncodingName = "DefaultBinary";

    /// <summary>
    /// The name of an enum's <c>EnumValues</c> property, added to the enum type's NodeId, e.g.
    /// <c>ns=2;s=OperatingState</c> gives <c>ns=2;s=OperatingState.EnumValues</c>. The property lists the enum's values
    /// for clients, e.g. <c>Stop</c> = 4 and <c>Run</c> = 8; the layout never writes it.
    /// </summary>
    public const string EnumValuesName = "EnumValues";

    /// <summary>
    /// Gets the NodeId of a child the simulator creates: an array element or a structure member. It's the parent's
    /// NodeId with <c>.</c> and the child's name added.
    /// </summary>
    /// <example>
    /// <list type="table">
    ///   <listheader><term>Parent</term><description>Child <c>pump[0]</c></description></listheader>
    ///   <item><term><c>ns=2;s=Line.pump</c></term><description><c>ns=2;s=Line.pump.pump[0]</c></description></item>
    ///   <item><term><c>ns=4;s="Root.Line.pump"</c></term><description><c>ns=4;s="Root.Line.pump.pump[0]"</c>: inside the quotes, as an S7 PLC names its children</description></item>
    ///   <item><term><c>ns=2;i=1001</c></term><description><c>ns=2;s=1001.pump[0]</c>: a number becomes the start of a text identifier</description></item>
    /// </list>
    /// </example>
    /// <param name="parentNodeId">The parent's NodeId.</param>
    /// <param name="childName">The child's name, e.g. <c>pump[0]</c> or <c>Speed</c>.</param>
    /// <returns>The child's NodeId.</returns>
    public static string GetChild(
        string parentNodeId,
        string childName)
    {
        ArgumentNullException.ThrowIfNull(parentNodeId);
        ArgumentNullException.ThrowIfNull(childName);

        // Split "ns=2;s=Line.pump" into "ns=2;" and "s=Line.pump"
        var identifier = GetIdentifier(parentNodeId);
        var namespacePart = parentNodeId[..^identifier.Length];

        // A text identifier keeps its form, with the name inside its quotes when it has them
        if (identifier.StartsWith("s=", StringComparison.Ordinal))
        {
            var text = identifier[2..];
            var quoted = text.Length >= 2 && text[0] == '"' && text[^1] == '"';

            return quoted
                ? $"{namespacePart}s={text[..^1]}.{childName}\""
                : $"{namespacePart}s={text}.{childName}";
        }

        // "i=1001", "g=…" or "b=…": the value becomes the start of a text identifier
        var value = identifier.Length > 2 && identifier[1] == '='
            ? identifier[2..]
            : identifier;

        return $"{namespacePart}s={value}.{childName}";
    }

    /// <summary>
    /// Gets the NodeId of a structure type's encoding node, e.g. <c>ns=2;s=MotorType</c> gives
    /// <c>ns=2;s=MotorType.DefaultBinary</c>.
    /// </summary>
    /// <param name="dataTypeNodeId">The structure type's NodeId.</param>
    /// <returns>The encoding node's NodeId.</returns>
    public static string GetEncoding(string dataTypeNodeId)
        => GetChild(dataTypeNodeId, EncodingName);

    /// <summary>
    /// Gets the NodeId of an enum type's <c>EnumValues</c> property, e.g. <c>ns=2;s=OperatingState</c> gives
    /// <c>ns=2;s=OperatingState.EnumValues</c>.
    /// </summary>
    /// <param name="dataTypeNodeId">The enum type's NodeId.</param>
    /// <returns>The property's NodeId.</returns>
    public static string GetEnumValues(string dataTypeNodeId)
        => GetChild(dataTypeNodeId, EnumValuesName);

    /// <summary>
    /// Reads a valid NodeId of the layout, numbering its namespace the way the server does: the layout's first
    /// namespace is <c>ns=2</c>, also when the NodeId names it by URI, e.g. <c>nsu=urn:atc:sim:plant;s=Line</c> gives
    /// <c>ns=2;s=Line</c> when <c>urn:atc:sim:plant</c> is the first.
    /// </summary>
    /// <param name="nodeId">The NodeId, already checked with <see cref="Check"/>.</param>
    /// <param name="namespaces">The layout's namespaces.</param>
    /// <returns>The NodeId.</returns>
    /// <exception cref="ArgumentException">The NodeId isn't valid, or not in one of the layout's namespaces.</exception>
    public static NodeId ToNodeId(
        string nodeId,
        IReadOnlyList<string> namespaces)
    {
        if (Check(nodeId, namespaces, out _) is { } problem)
        {
            throw new ArgumentException(problem, nameof(nodeId));
        }

        var parsed = ExpandedNodeId.Parse(nodeId);
        var namespaceIndex = string.IsNullOrEmpty(parsed.NamespaceUri)
            ? parsed.NamespaceIndex
            : FirstNamespaceIndex + IndexOf(namespaces, parsed.NamespaceUri);

        return NodeId.Parse($"ns={namespaceIndex.ToString(CultureInfo.InvariantCulture)};{GetIdentifier(nodeId)}");
    }

    /// <summary>
    /// Checks that a NodeId is valid and in one of the layout's namespaces, by index or by URI.
    /// </summary>
    /// <example>
    /// With the namespaces <c>[ "urn:atc:sim:di", "urn:atc:sim:plant" ]</c>, i.e. <c>ns=2</c> and <c>ns=3</c>:
    /// <list type="table">
    ///   <listheader><term>NodeId</term><description>Result</description></listheader>
    ///   <item><term><c>ns=3;s=Line</c></term><description>valid, key <c>3|s=Line</c></description></item>
    ///   <item><term><c>nsu=urn:atc:sim:plant;s=Line</c></term><description>valid, the same key <c>3|s=Line</c>: the same node</description></item>
    ///   <item><term><c>ns=4;s=Line</c></term><description>"is in ns=4, but the layout's namespaces are ns=2 to ns=3"</description></item>
    ///   <item><term><c>i=85</c></term><description>"is in ns=0, …": OPC UA's own namespace isn't the layout's</description></item>
    ///   <item><term><c>ns=2;x=Line</c></term><description>"isn't a valid NodeId"</description></item>
    /// </list>
    /// </example>
    /// <param name="nodeId">The NodeId.</param>
    /// <param name="namespaces">The layout's namespaces.</param>
    /// <param name="key">
    /// A key that's the same for every way of writing the same NodeId, e.g. by index and by URI, so the validator can
    /// tell when two nodes have the same NodeId.
    /// </param>
    /// <returns>The problem, or <see langword="null"/> when the NodeId is valid.</returns>
    public static string? Check(
        string nodeId,
        IReadOnlyList<string> namespaces,
        out string key)
    {
        key = string.Empty;
        if (!ExpandedNodeId.TryParse(nodeId, out var parsed, out _))
        {
            return $"'{nodeId}' isn't a valid NodeId, e.g. ns=2;s=\"Root.Objects.Line\" or ns=2;i=1001";
        }

        int namespaceIndex;
        if (!string.IsNullOrEmpty(parsed.NamespaceUri))
        {
            var position = IndexOf(namespaces, parsed.NamespaceUri);
            if (position < 0)
            {
                return $"'{nodeId}' names namespace '{parsed.NamespaceUri}', which isn't in namespaces";
            }

            namespaceIndex = FirstNamespaceIndex + position;
        }
        else
        {
            namespaceIndex = parsed.NamespaceIndex;
            var lastIndex = FirstNamespaceIndex + namespaces.Count - 1;
            if (namespaceIndex < FirstNamespaceIndex || namespaceIndex > lastIndex)
            {
                return namespaces.Count == 0
                    ? $"'{nodeId}' needs a namespace, but namespaces is empty"
                    : $"'{nodeId}' is in ns={namespaceIndex}, but the layout's namespaces are ns={FirstNamespaceIndex} to ns={lastIndex}";
            }
        }

        key = string.Concat(namespaceIndex.ToString(CultureInfo.InvariantCulture), "|", GetIdentifier(nodeId));
        return null;
    }

    /// <summary>
    /// Gets the identifier part of a NodeId: <c>ns=2;s=Line.pump</c> gives <c>s=Line.pump</c>,
    /// <c>nsu=urn:atc:sim:plant;i=1001</c> gives <c>i=1001</c>, and <c>i=85</c>, which has no namespace part, gives
    /// <c>i=85</c>.
    /// </summary>
    private static string GetIdentifier(string nodeId)
    {
        if (!nodeId.StartsWith("ns=", StringComparison.Ordinal) &&
            !nodeId.StartsWith("nsu=", StringComparison.Ordinal))
        {
            return nodeId;
        }

        var separator = nodeId.IndexOf(';', StringComparison.Ordinal);
        return separator < 0
            ? nodeId
            : nodeId[(separator + 1)..];
    }

    /// <summary>
    /// Gets a namespace URI's position in the layout's namespaces, e.g. <c>urn:atc:sim:plant</c> in
    /// <c>[ "urn:atc:sim:di", "urn:atc:sim:plant" ]</c> gives 1, or -1 when it isn't there.
    /// </summary>
    private static int IndexOf(
        IReadOnlyList<string> namespaces,
        string namespaceUri)
    {
        for (var i = 0; i < namespaces.Count; i++)
        {
            if (string.Equals(namespaces[i], namespaceUri, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}