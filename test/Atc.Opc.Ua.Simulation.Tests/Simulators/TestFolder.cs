namespace Atc.Opc.Ua.Simulation.Tests.Simulators;

/// <summary>
/// A folder of a test's own in the temp folder, e.g. for a layout file and the server's certificates. It's created
/// right away, and deleted when disposed.
/// </summary>
internal sealed class TestFolder : IDisposable
{
    private readonly string fullPath = Path.Combine(
        Path.GetTempPath(),
        "Atc.Opc.Ua.Simulation.Tests",
        Guid.NewGuid().ToString("N"));

    public TestFolder()
        => Directory.CreateDirectory(fullPath);

    /// <summary>
    /// Gets the path of a file or folder in it.
    /// </summary>
    /// <param name="name">The name, e.g. <c>pki</c>.</param>
    /// <returns>The path.</returns>
    public string GetPath(string name)
        => Path.Combine(fullPath, name);

    public void Dispose()
    {
        try
        {
            Directory.Delete(fullPath, recursive: true);
        }
        catch (IOException)
        {
            // A file still in use stays behind in the temp folder
        }
    }
}