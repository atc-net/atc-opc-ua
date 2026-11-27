namespace Atc.Opc.Ua.Simulation.Layout.Resolving;

/// <summary>
/// A structure or enumeration data type of the address space, with its fields' types looked up.
/// </summary>
/// <example>
/// A <c>Motor</c> structure with the NodeId <c>ns=2;s=MotorType</c>, its encoding node <c>ns=2;s=MotorType.DefaultBinary</c>,
/// and the fields <c>Speed</c> (built-in Float) and <c>lastStart</c> (the layout's <c>DTL</c> structure). Or an
/// <c>OperatingState</c> enumeration with the NodeId <c>ns=2;s=OperatingState</c>, its <c>EnumValues</c> property
/// <c>ns=2;s=OperatingState.EnumValues</c>, and the values <c>Stop</c> = 4 and <c>Run</c> = 8.
/// </example>
internal sealed class AddressSpaceDataType
{
    private readonly List<AddressSpaceField> fields = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="AddressSpaceDataType"/> class, without its fields yet: a field may
    /// use a data type that's created after this one.
    /// </summary>
    /// <param name="name">The name, e.g. <c>Motor</c>.</param>
    /// <param name="kind">Whether it's a structure or an enumeration.</param>
    /// <param name="nodeId">The data type's NodeId, e.g. <c>ns=2;s=MotorType</c>.</param>
    /// <param name="encodingNodeId">A structure's encoding node's NodeId, e.g. <c>ns=2;s=MotorType.DefaultBinary</c>.</param>
    /// <param name="enumValuesNodeId">An enumeration's <c>EnumValues</c> property's NodeId, e.g. <c>ns=2;s=OperatingState.EnumValues</c>.</param>
    /// <param name="values">An enumeration's values, by name.</param>
    public AddressSpaceDataType(
        string name,
        LayoutDataTypeKind kind,
        NodeId nodeId,
        NodeId? encodingNodeId,
        NodeId? enumValuesNodeId,
        IReadOnlyDictionary<string, int> values)
    {
        Name = name;
        Kind = kind;
        NodeId = nodeId;
        EncodingNodeId = encodingNodeId;
        EnumValuesNodeId = enumValuesNodeId;
        Values = values;
    }

    /// <summary>
    /// The name, e.g. <c>Motor</c>.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Whether it's a structure or an enumeration.
    /// </summary>
    public LayoutDataTypeKind Kind { get; }

    /// <summary>
    /// The data type's NodeId, e.g. <c>ns=2;s=MotorType</c>.
    /// </summary>
    public NodeId NodeId { get; }

    /// <summary>
    /// A structure's encoding node's NodeId, e.g. <c>ns=2;s=MotorType.DefaultBinary</c>; <see langword="null"/> for an
    /// enumeration. The encoding node tells clients how a value of the structure is packed into bytes.
    /// </summary>
    public NodeId? EncodingNodeId { get; }

    /// <summary>
    /// An enumeration's <c>EnumValues</c> property's NodeId, e.g. <c>ns=2;s=OperatingState.EnumValues</c>;
    /// <see langword="null"/> for a structure. The property lists the enumeration's values for clients.
    /// </summary>
    public NodeId? EnumValuesNodeId { get; }

    /// <summary>
    /// A structure's fields, in order, e.g. <c>Speed</c> and <c>lastStart</c>.
    /// </summary>
    public IReadOnlyList<AddressSpaceField> Fields => fields;

    /// <summary>
    /// An enumeration's values, by name, e.g. <c>{ "Stop": 4, "Run": 8 }</c>.
    /// </summary>
    public IReadOnlyDictionary<string, int> Values { get; }

    /// <summary>
    /// Adds a structure's field.
    /// </summary>
    /// <param name="field">The field.</param>
    internal void AddField(AddressSpaceField field)
        => fields.Add(field);
}