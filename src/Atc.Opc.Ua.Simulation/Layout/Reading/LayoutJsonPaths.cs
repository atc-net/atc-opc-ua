namespace Atc.Opc.Ua.Simulation.Layout.Reading;

/// <summary>
/// The JSON paths in a layout's errors, e.g. <c>$.nodes[0].children[1].dataType</c>. The names come from the model's
/// properties, so renaming a property can't leave an error pointing at its old name.
/// </summary>
internal static class LayoutJsonPaths
{
    /// <summary>
    /// <c>$.namespaces</c>.
    /// </summary>
    public static readonly string NamespacesPath = Property("$", nameof(LayoutFile.Namespaces));

    /// <summary>
    /// <c>$.dataTypes</c>.
    /// </summary>
    public static readonly string DataTypesPath = Property("$", nameof(LayoutFile.DataTypes));

    /// <summary>
    /// <c>$.nodes</c>.
    /// </summary>
    public static readonly string NodesPath = Property("$", nameof(LayoutFile.Nodes));

    /// <summary>
    /// The path of an item in a list, e.g. <c>Item("$.nodes", 2)</c> gives <c>$.nodes[2]</c>.
    /// </summary>
    /// <param name="path">The list's path.</param>
    /// <param name="index">The item's index.</param>
    /// <returns>The item's path.</returns>
    public static string Item(
        string path,
        int index)
        => $"{path}[{index}]";

    /// <summary>
    /// The path of a property, by its C# name, e.g. <c>Property("$.nodes[0]", nameof(LayoutNode.DataType))</c> gives
    /// <c>$.nodes[0].dataType</c>.
    /// </summary>
    /// <param name="path">The object's path.</param>
    /// <param name="propertyName">The property's C# name.</param>
    /// <returns>The property's path.</returns>
    public static string Property(
        string path,
        string propertyName)
        => $"{path}.{JsonNamingPolicy.CamelCase.ConvertName(propertyName)}";
}