namespace Atc.Opc.Ua.Simulation.Layout.Models;

/// <summary>
/// A structure or enumeration data type of a layout.
/// </summary>
/// <example>
/// A structure, and an enumeration:
/// <code>
/// { "name": "Motor", "kind": "Structure", "nodeId": "ns=2;s=MotorType",
///   "fields": [ { "name": "Speed", "type": "Float" }, { "name": "Running", "type": "Boolean" } ] }
///
/// { "name": "OperatingState", "kind": "Enum", "nodeId": "ns=2;s=OperatingState",
///   "values": { "Stop": 4, "Run": 8 } }
/// </code>
/// </example>
internal sealed record LayoutDataType
{
    /// <summary>
    /// The name, which variables and fields use as their type, e.g. <c>Motor</c>.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Whether it's a structure or an enumeration.
    /// </summary>
    public LayoutDataTypeKind? Kind { get; init; }

    /// <summary>
    /// The data type's NodeId, e.g. <c>ns=2;s=MotorType</c>.
    /// </summary>
    public string NodeId { get; init; } = string.Empty;

    /// <summary>
    /// A structure's fields, in order, e.g. <c>Speed</c> and <c>Running</c>.
    /// </summary>
    public IReadOnlyList<LayoutField> Fields { get; init; } = [];

    /// <summary>
    /// An enumeration's values, by name, e.g. <c>{ "Stop": 4, "Run": 8 }</c>.
    /// </summary>
    public IReadOnlyDictionary<string, int> Values { get; init; } = new Dictionary<string, int>(StringComparer.Ordinal);
}