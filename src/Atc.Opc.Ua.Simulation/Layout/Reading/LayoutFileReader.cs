namespace Atc.Opc.Ua.Simulation.Layout.Reading;

/// <summary>
/// Reads a layout file and checks it.
/// </summary>
internal static class LayoutFileReader
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
    };

    /// <summary>
    /// Reads and checks a layout file.
    /// </summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The layout.</returns>
    /// <exception cref="SimulationFileException">The file isn't a valid layout; it lists every problem.</exception>
    public static LayoutFile Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return Parse(File.ReadAllText(path), Path.GetFileName(path));
    }

    /// <summary>
    /// Reads and checks a layout from its JSON.
    /// </summary>
    /// <param name="json">The JSON.</param>
    /// <param name="sourceName">The name to show in errors, e.g. the file's name.</param>
    /// <returns>The layout.</returns>
    /// <exception cref="SimulationFileException">The JSON isn't a valid layout; it lists every problem.</exception>
    public static LayoutFile Parse(
        string json,
        string sourceName)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);

        LayoutFile? layout;

        try
        {
            layout = JsonSerializer.Deserialize<LayoutFile>(json, SerializerOptions);
        }
        catch (JsonException ex)
        {
            throw new SimulationFileException(sourceName, SimulationFileKind.Layout, [ToError(ex)], ex);
        }

        if (layout is null)
        {
            throw new SimulationFileException(sourceName, SimulationFileKind.Layout, [new SimulationFileError("$", "the file is null")]);
        }

        var errors = LayoutFileValidator.Validate(layout);
        return errors.Count > 0
            ? throw new SimulationFileException(sourceName, SimulationFileKind.Layout, errors)
            : layout;
    }

    /// <summary>
    /// The JSON reader's error, with its place in the file, without the reader's own details.
    /// </summary>
    private static SimulationFileError ToError(JsonException exception)
    {
        var message = exception.Message;
        var detailsStart = message.IndexOf(" Path: ", StringComparison.Ordinal);
        if (detailsStart >= 0)
        {
            message = message[..detailsStart];
        }

        var line = exception.LineNumber is { } lineNumber
            ? (int)lineNumber + 1
            : (int?)null;

        return new SimulationFileError(exception.Path ?? "$", message.TrimEnd('.'), line);
    }
}