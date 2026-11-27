namespace Atc.Opc.Ua.Simulation;

/// <summary>
/// A simulator file, e.g. a layout, that isn't valid. <see cref="Errors"/> lists every problem, so a host can show each
/// one, e.g. as a line in a notification. The message lists them too:
/// <code>
/// plant.layout.json isn't a valid layout:
///   $.nodes[0].nodeId: 'ns=9;s=Plant' is in ns=9, but the layout's namespaces are ns=2 to ns=2.
///   $.nodes[0].dataType: object 'Plant' can't have a dataType; only a variable has one.
/// </code>
/// </summary>
public sealed class SimulationFileException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SimulationFileException"/> class.
    /// </summary>
    public SimulationFileException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SimulationFileException"/> class.
    /// </summary>
    /// <param name="message">The message.</param>
    public SimulationFileException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SimulationFileException"/> class.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The exception that caused it.</param>
    public SimulationFileException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SimulationFileException"/> class, for a file with problems.
    /// </summary>
    /// <param name="fileName">The file's name, e.g. <c>plant.layout.json</c>.</param>
    /// <param name="fileKind">What the file is, e.g. a layout.</param>
    /// <param name="errors">Every problem in the file.</param>
    /// <param name="innerException">The exception that caused it, if any.</param>
    public SimulationFileException(
        string fileName,
        SimulationFileKind fileKind,
        IReadOnlyList<SimulationFileError> errors,
        Exception? innerException = null)
        : base(BuildMessage(fileName, fileKind, errors), innerException)
    {
        FileName = fileName;
        FileKind = fileKind;
        Errors = errors;
    }

    /// <summary>
    /// The file's name, e.g. <c>plant.layout.json</c>.
    /// </summary>
    public string FileName { get; } = string.Empty;

    /// <summary>
    /// What the file is, e.g. a layout.
    /// </summary>
    public SimulationFileKind FileKind { get; }

    /// <summary>
    /// Every problem in the file.
    /// </summary>
    public IReadOnlyList<SimulationFileError> Errors { get; } = [];

    private static string BuildMessage(
        string fileName,
        SimulationFileKind fileKind,
        IReadOnlyList<SimulationFileError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        var kind = fileKind switch
        {
            SimulationFileKind.Layout => "layout",
            SimulationFileKind.Rules => "rules file",
            _ => "simulator file",
        };

        var lines = errors.Select(e => $"{Environment.NewLine}  {e}");
        return $"{fileName} isn't a valid {kind}:{string.Concat(lines)}";
    }
}