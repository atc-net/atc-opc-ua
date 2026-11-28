namespace Atc.Opc.Ua.Simulation;

/// <summary>
/// Options for an <see cref="OpcUaSimulator"/>: which layout it serves, and where clients reach it.
/// </summary>
/// <example>
/// A simulator of <c>plant.layout.json</c> on OPC UA's standard port, which a client reaches at
/// <c>opc.tcp://&lt;machine name&gt;:4840</c> or <c>opc.tcp://localhost:4840</c>:
/// <code>
/// var options = new OpcUaSimulatorOptions { LayoutPath = "plant.layout.json" };
/// </code>
/// </example>
public sealed class OpcUaSimulatorOptions
{
    /// <summary>
    /// The port when none is given: OPC UA's standard port.
    /// </summary>
    public const int DefaultPort = 4840;

    /// <summary>
    /// Gets or sets the path of the layout file, e.g. <c>plant.layout.json</c>.
    /// </summary>
    /// <returns>
    /// The path of the layout file.
    /// </returns>
    public string LayoutPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the port the server listens on.
    /// </summary>
    /// <returns>
    /// The port, by default <see cref="DefaultPort"/>.
    /// </returns>
    public int Port { get; set; } = DefaultPort;

    /// <summary>
    /// Gets the host names clients reach the server by, e.g. <c>host.docker.internal</c> for a client in a container on
    /// the same machine. Each one is in the server's endpoint URLs and on its certificate. When the list is empty, they
    /// are the machine's name and <c>localhost</c>.
    /// </summary>
    /// <remarks>
    /// The server listens on every network interface, whichever names are given; the names only decide what the server
    /// tells clients about itself. In its endpoint URLs, the OPC UA stack puts the machine's name in place of
    /// <c>localhost</c>; a client on the same machine still connects by <c>localhost</c>.
    /// </remarks>
    /// <returns>
    /// The host names, or empty for the machine's name and <c>localhost</c>.
    /// </returns>
    public IList<string> HostNames { get; } = [];

    /// <summary>
    /// Gets or sets the folder of the server's certificates: its own, in <c>own</c>, and the ones it trusts.
    /// </summary>
    /// <remarks>
    /// The server creates its certificate there on its first start, for its host names. A later start with a host name
    /// that isn't on the certificate, e.g. after <c>host.docker.internal</c> is added, makes a new certificate with
    /// every host name, and logs a warning.
    /// </remarks>
    /// <returns>
    /// The folder, by default <c>Atc.Opc.Ua.Simulation/pki</c> in the user's local application data, e.g.
    /// <c>%LOCALAPPDATA%\Atc.Opc.Ua.Simulation\pki</c> on Windows.
    /// </returns>
    public string PkiPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Atc.Opc.Ua.Simulation",
        "pki");
}