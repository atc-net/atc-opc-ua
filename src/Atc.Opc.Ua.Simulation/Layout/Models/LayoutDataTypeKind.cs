namespace Atc.Opc.Ua.Simulation.Layout.Models;

/// <summary>
/// The kinds of data type a layout can declare, written as <c>"kind": "Structure"</c> or <c>"kind": "Enum"</c>.
/// </summary>
internal enum LayoutDataTypeKind
{
    /// <summary>
    /// A structure: named fields, each of a built-in type or another data type of the layout, e.g. a <c>Motor</c> with
    /// <c>Speed</c> (Float) and <c>Running</c> (Boolean).
    /// </summary>
    Structure,

    /// <summary>
    /// An enumeration: named integer values, e.g. an <c>OperatingState</c> with <c>Stop</c> = 4 and <c>Run</c> = 8.
    /// </summary>
    Enum,
}