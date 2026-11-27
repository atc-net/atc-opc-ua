namespace Atc.Opc.Ua.Simulation;

/// <summary>
/// A problem in a simulator file, e.g. a layout: where it is in the JSON, and what's wrong.
/// </summary>
/// <param name="JsonPath">The place in the JSON, e.g. <c>$.nodes[0].children[1].dataType</c>.</param>
/// <param name="Message">What's wrong, e.g. <c>'Floatt' is neither a built-in type (e.g. Float, Int32, String) nor a name in dataTypes</c>.</param>
/// <param name="Line">The line in the file, when it's known: for a file that isn't valid JSON.</param>
public sealed record SimulationFileError(
    string JsonPath,
    string Message,
    int? Line = null)
{
    /// <summary>
    /// The problem as one line, e.g. <c>$.nodes[0].dataType: 'Floatt' is neither a built-in type … nor a name in dataTypes.</c>
    /// </summary>
    /// <returns>The line.</returns>
    public override string ToString()
        => Line is { } line
            ? $"{JsonPath} (line {line}): {Message}."
            : $"{JsonPath}: {Message}.";
}