namespace Atc.Opc.Ua.Simulation.Layout.Models;

/// <summary>
/// An object or a variable of a layout, with its children. The key says which it is, and holds its name.
/// </summary>
/// <example>
/// An object with three variables: a Float, a Float with a variable below it, and an array of two Motor structures,
/// whose elements and members the simulator creates:
/// <code>
/// { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
///   { "variable": "temperature", "nodeId": "ns=2;s=Line.temperature", "dataType": "Float", "initialValue": 21.5 },
///   { "variable": "speed", "nodeId": "ns=2;s=Line.speed", "dataType": "Float", "children": [
///     { "variable": "unit", "nodeId": "ns=2;s=Line.speed.unit", "dataType": "String", "initialValue": "m/s" }
///   ] },
///   { "variable": "pump", "nodeId": "ns=2;s=Line.pump", "dataType": "Motor",
///     "arrayOf": { "count": 2, "name": "pump[{i}]" } }
/// ] }
/// </code>
/// </example>
internal sealed record LayoutNode
{
    /// <summary>
    /// The object's name, when the node is an object, e.g. <c>Line</c>.
    /// </summary>
    public string? Object { get; init; }

    /// <summary>
    /// The variable's name, when the node is a variable, e.g. <c>temperature</c>.
    /// </summary>
    public string? Variable { get; init; }

    /// <summary>
    /// The node's NodeId, written out exactly, e.g. <c>ns=2;s=Line.temperature</c>, or by namespace URI,
    /// <c>nsu=urn:atc:sim:plant;s=Line.temperature</c>.
    /// </summary>
    public string NodeId { get; init; } = string.Empty;

    /// <summary>
    /// A variable's type: a built-in type, e.g. <c>Float</c>, or the name of a data type of the layout, e.g.
    /// <c>Motor</c>.
    /// </summary>
    /// <remarks>
    /// Text, not an enum: a type can also be a name the layout itself declares, which no enum knows. The validator
    /// resolves it.
    /// </remarks>
    public string? DataType { get; init; }

    /// <summary>
    /// Makes the variable an array, e.g. <c>{ "count": 2, "name": "pump[{i}]" }</c>, with one child variable per
    /// element.
    /// </summary>
    public LayoutArray? ArrayOf { get; init; }

    /// <summary>
    /// A variable's value at start, e.g. <c>21.5</c>, <c>"m/s"</c>, <c>true</c>, <c>{ "Speed": 0, "Running": false }</c>
    /// for a structure, and for an array also one value per element, e.g. <c>[ 1, 2 ]</c>.
    /// </summary>
    /// <remarks>
    /// Raw JSON: its shape depends on the variable's type, which is only known once the type is resolved. The
    /// validator checks it against the type.
    /// </remarks>
    public JsonElement? InitialValue { get; init; }

    /// <summary>
    /// Whether a client may write the variable, e.g. a set-point; by default a variable is read-only for clients.
    /// </summary>
    /// <remarks>
    /// Only a single value of a built-in type or an enum can be writable, not an array or a structure.
    /// </remarks>
    public bool Writable { get; init; }

    /// <summary>
    /// The node's children: objects and variables under an object, variables only under a variable.
    /// </summary>
    public IReadOnlyList<LayoutNode> Children { get; init; } = [];

    /// <summary>
    /// The node's name, whichever kind it is, e.g. <c>Line</c> or <c>temperature</c>.
    /// </summary>
    [JsonIgnore]
    public string Name => Object ?? Variable ?? string.Empty;

    /// <summary>
    /// Whether the node is a variable.
    /// </summary>
    [JsonIgnore]
    public bool IsVariable => Variable is not null;
}