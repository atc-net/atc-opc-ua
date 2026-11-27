namespace Atc.Opc.Ua.Simulation.Layout.Resolving;

/// <summary>
/// What the server contains: every node a layout file describes, also the array elements and structure members the
/// simulator creates, with their final NodeIds and their types looked up.
/// </summary>
/// <example>
/// A layout file with an object <c>Line</c> and a variable <c>pump</c>, an array of two <c>Motor</c> structures with a
/// field <c>Speed</c>, gives six nodes; the last four aren't in the file:
/// <code>
/// Line                 Object                               ns=2;s=Line
/// └ pump               Variable  Motor, array of 2          ns=2;s=Line.pump
///   ├ pump[0]          Variable  Motor                      ns=2;s=Line.pump.pump[0]
///   │ └ Speed          Variable  Float                      ns=2;s=Line.pump.pump[0].Speed
///   └ pump[1]          Variable  Motor                      ns=2;s=Line.pump.pump[1]
///     └ Speed          Variable  Float                      ns=2;s=Line.pump.pump[1].Speed
/// </code>
/// </example>
internal sealed class AddressSpace
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddressSpace"/> class.
    /// </summary>
    /// <param name="namespaces">The namespace URIs, the first being <c>ns=2</c>.</param>
    /// <param name="dataTypes">The structure and enumeration data types.</param>
    /// <param name="nodes">The nodes under the server's Objects folder.</param>
    public AddressSpace(
        IReadOnlyList<string> namespaces,
        IReadOnlyList<AddressSpaceDataType> dataTypes,
        IReadOnlyList<AddressSpaceNode> nodes)
    {
        Namespaces = namespaces;
        DataTypes = dataTypes;
        Nodes = nodes;
    }

    /// <summary>
    /// The namespace URIs, in order, e.g. <c>[ "urn:atc:sim:plant" ]</c>. The first is <c>ns=2</c>.
    /// </summary>
    public IReadOnlyList<string> Namespaces { get; }

    /// <summary>
    /// The structure and enumeration data types, e.g. a <c>Motor</c> structure.
    /// </summary>
    public IReadOnlyList<AddressSpaceDataType> DataTypes { get; }

    /// <summary>
    /// The nodes under the server's Objects folder, e.g. a <c>Line</c> object, each with its children.
    /// </summary>
    public IReadOnlyList<AddressSpaceNode> Nodes { get; }

    /// <summary>
    /// Every node, each one before its children, e.g. <c>Line</c>, <c>pump</c>, <c>pump[0]</c>, <c>Speed</c>,
    /// <c>pump[1]</c>, <c>Speed</c>.
    /// </summary>
    /// <returns>The nodes.</returns>
    public IEnumerable<AddressSpaceNode> AllNodes()
        => Nodes.SelectMany(node => node.SelfAndDescendants());
}