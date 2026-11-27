namespace Atc.Opc.Ua.Simulation.Layout.Models;

/// <summary>
/// A PLC's address space, as a layout file describes it: its namespaces, its data types, and its tree of objects and
/// variables.
/// </summary>
/// <example>
/// <code>
/// {
///   "namespaces": [ "urn:atc:sim:plant" ],
///   "dataTypes": [
///     { "name": "Motor", "kind": "Structure", "nodeId": "ns=2;s=MotorType",
///       "fields": [ { "name": "Speed", "type": "Float" }, { "name": "Running", "type": "Boolean" } ] }
///   ],
///   "nodes": [
///     { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
///       { "variable": "pump", "nodeId": "ns=2;s=Line.pump", "dataType": "Motor" }
///     ] }
///   ]
/// }
/// </code>
/// </example>
internal sealed record LayoutFile
{
    /// <summary>
    /// The namespace URIs, in order, e.g. <c>[ "urn:atc:sim:plant" ]</c>. The first is <c>ns=2</c>, as <c>ns=0</c> is
    /// OPC UA's own and <c>ns=1</c> the server's.
    /// </summary>
    public IReadOnlyList<string> Namespaces { get; init; } = [];

    /// <summary>
    /// The structure and enumeration data types the variables use, e.g. a <c>Motor</c> structure.
    /// </summary>
    public IReadOnlyList<LayoutDataType> DataTypes { get; init; } = [];

    /// <summary>
    /// The nodes under the server's Objects folder, e.g. a <c>Line</c> object.
    /// </summary>
    public IReadOnlyList<LayoutNode> Nodes { get; init; } = [];
}