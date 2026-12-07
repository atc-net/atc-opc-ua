namespace Atc.Opc.Ua.Contracts;

/// <summary>
/// Concrete node that represents an OPC UA <c>Object</c> in the address space.
/// </summary>
/// <remarks>
/// <para>
/// A <see cref="NodeObject"/> can itself contain child <see cref="NodeObject"/> instances
/// (reflecting a hierarchical composition) and <see cref="NodeVariable"/> instances
/// (data variables exposed by the object).
/// </para>
/// <para>
/// The constructor sets <see cref="NodeBase.NodeClass"/> to <see cref="NodeClassType.Object"/>; the
/// value is therefore fixed for the lifetime of the instance.
/// </para>
/// <para>
/// Its JSON starts with <c>"$type": "object"</c>, also in a list of child objects.
/// </para>
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(NodeObject), "object")]
public class NodeObject : NodeBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NodeObject" /> class and sets its
    /// <see cref="NodeBase.NodeClass"/> to <see cref="NodeClassType.Object"/>.
    /// </summary>
    public NodeObject()
    {
        NodeClass = NodeClassType.Object;
    }

    /// <summary>
    /// Gets the collection of child <see cref="NodeObject"/> instances that are
    /// compositionally contained within this object.
    /// The list is never <see langword="null"/>; add or remove items directly
    /// through it.
    /// </summary>
    [JsonPropertyOrder(2)]
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public IList<NodeObject> NodeObjects { get; } = new List<NodeObject>();

    /// <summary>
    /// Gets the nodes directly under this object: its child objects, then its child variables.
    /// </summary>
    /// <returns>The child nodes.</returns>
    public override IEnumerable<NodeBase> GetChildren()
        => [.. NodeObjects, .. NodeVariables];

    /// <summary>
    /// Returns a short, single‑line diagnostic string that omits the
    /// identifying information already available in <see cref="NodeBase"/>.
    /// </summary>
    /// <returns>A string of a simple version of the <see langword="ToString()" /></returns>
    public string ToStringSimple() =>
        $"{nameof(DisplayName)}: {DisplayName}, " +
        $"{nameof(NodeObjects)}.Count: {NodeObjects.Count}, " +
        $"{nameof(NodeVariables)}.Count: {NodeVariables.Count}";

    /// <inheritdoc/>
    public override string ToString() =>
        $"{base.ToString()}, " +
        $"{nameof(NodeObjects)}.Count: {NodeObjects.Count}, " +
        $"{nameof(NodeVariables)}.Count: {NodeVariables.Count}";
}