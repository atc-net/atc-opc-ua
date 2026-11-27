namespace Atc.Opc.Ua.Simulation.Layout.Models;

/// <summary>
/// Makes a variable an array of its type, with one child variable per element.
/// </summary>
/// <example>
/// <c>"arrayOf": { "count": 2, "name": "pump[{i}]" }</c> on variable <c>pump</c> gives the elements <c>pump[0]</c>
/// and <c>pump[1]</c>.
/// </example>
internal sealed record LayoutArray
{
    /// <summary>
    /// The number of elements, e.g. <c>2</c>.
    /// </summary>
    public int Count { get; init; }

    /// <summary>
    /// The elements' names, with <c>{i}</c> for the index from 0, e.g. <c>pump[{i}]</c>.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The name of the element at an index, e.g. <c>pump[1]</c> for index 1.
    /// </summary>
    /// <param name="index">The index, from 0.</param>
    /// <returns>The element's name.</returns>
    public string ElementName(int index)
        => Name.Replace("{i}", index.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
}