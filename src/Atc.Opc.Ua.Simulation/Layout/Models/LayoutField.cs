namespace Atc.Opc.Ua.Simulation.Layout.Models;

/// <summary>
/// A field of a structure data type.
/// </summary>
/// <example>
/// <code>
/// { "name": "Speed", "type": "Float" }
/// { "name": "lastStart", "type": "DTL" }
/// </code>
/// </example>
internal sealed record LayoutField
{
    /// <summary>
    /// The field's name, which is also the name of the member variable it becomes, e.g. <c>Speed</c>.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The field's type: a built-in type, e.g. <c>Float</c>, or the name of a data type of the layout, e.g.
    /// <c>DTL</c>.
    /// </summary>
    /// <remarks>
    /// Text, not an enum: a type can also be a name the layout itself declares, which no enum knows. The validator
    /// resolves it.
    /// </remarks>
    public string Type { get; init; } = string.Empty;
}