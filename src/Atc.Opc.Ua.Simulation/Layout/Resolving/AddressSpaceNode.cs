namespace Atc.Opc.Ua.Simulation.Layout.Resolving;

/// <summary>
/// An object or a variable of the address space, with its final NodeId and, for a variable, its type.
/// </summary>
/// <example>
/// The member <c>Speed</c> of the first element of an array <c>pump</c>: a variable of the built-in type Float, with
/// the NodeId <c>ns=2;s=Line.pump.pump[0].Speed</c>, its parent <c>pump[0]</c>, and the source
/// <see cref="AddressSpaceNodeSource.StructureMember"/>.
/// </example>
internal sealed class AddressSpaceNode
{
    private readonly List<AddressSpaceNode> children = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="AddressSpaceNode"/> class.
    /// </summary>
    /// <param name="kind">Whether it's an object or a variable.</param>
    /// <param name="name">The node's name, e.g. <c>pump[0]</c>.</param>
    /// <param name="nodeId">The node's NodeId, e.g. <c>ns=2;s=Line.pump.pump[0]</c>.</param>
    /// <param name="parent">The node it's under, or <see langword="null"/> under the server's Objects folder.</param>
    /// <param name="dataType">A variable's type.</param>
    /// <param name="arrayLength">An array variable's number of elements.</param>
    /// <param name="initialValue">A variable's value at start, as written in the layout file.</param>
    /// <param name="source">Where the node comes from: the layout file, or the simulator.</param>
    public AddressSpaceNode(
        AddressSpaceNodeKind kind,
        string name,
        NodeId nodeId,
        AddressSpaceNode? parent,
        AddressSpaceType? dataType,
        int? arrayLength,
        JsonElement? initialValue,
        AddressSpaceNodeSource source)
    {
        Kind = kind;
        Name = name;
        NodeId = nodeId;
        Parent = parent;
        DataType = dataType;
        ArrayLength = arrayLength;
        InitialValue = initialValue;
        Source = source;
    }

    /// <summary>
    /// Whether it's an object or a variable.
    /// </summary>
    public AddressSpaceNodeKind Kind { get; }

    /// <summary>
    /// The node's name, e.g. <c>Line</c>, <c>pump[0]</c> or <c>Speed</c>.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The node's NodeId, with its namespace numbered as the server numbers it, e.g. <c>ns=2;s=Line.pump.pump[0]</c>.
    /// </summary>
    public NodeId NodeId { get; }

    /// <summary>
    /// The node it's under, e.g. <c>pump</c> for <c>pump[0]</c>, or <see langword="null"/> for a node under the
    /// server's Objects folder.
    /// </summary>
    public AddressSpaceNode? Parent { get; }

    /// <summary>
    /// A variable's type, e.g. the built-in type Float, or the layout's <c>Motor</c> structure; <see langword="null"/>
    /// for an object.
    /// </summary>
    public AddressSpaceType? DataType { get; }

    /// <summary>
    /// An array variable's number of elements, e.g. <c>2</c>; <see langword="null"/> for any other node.
    /// </summary>
    public int? ArrayLength { get; }

    /// <summary>
    /// A variable's value at start, as written in the layout file, e.g. <c>21.5</c>: for an array element its own
    /// value, and for a structure member its field's value. <see langword="null"/> when the layout gives none.
    /// </summary>
    public JsonElement? InitialValue { get; }

    /// <summary>
    /// Where the node comes from: written in the layout file, or created by the simulator as an array element or a
    /// structure member.
    /// </summary>
    public AddressSpaceNodeSource Source { get; }

    /// <summary>
    /// Whether a client may write the variable; only a variable the layout marks writable is.
    /// </summary>
    public bool IsWritable { get; init; }

    /// <summary>
    /// The nodes under it, e.g. <c>pump[0]</c> and <c>pump[1]</c> under <c>pump</c>.
    /// </summary>
    public IReadOnlyList<AddressSpaceNode> Children => children;

    /// <summary>
    /// This node, then every node under it, each one before its children.
    /// </summary>
    /// <returns>The nodes.</returns>
    public IEnumerable<AddressSpaceNode> SelfAndDescendants()
    {
        yield return this;

        foreach (var node in children.SelectMany(child => child.SelfAndDescendants()))
        {
            yield return node;
        }
    }

    /// <summary>
    /// Adds a node under this one.
    /// </summary>
    /// <param name="child">The child.</param>
    internal void AddChild(AddressSpaceNode child)
        => children.Add(child);
}