namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// A simulator with a structure five levels deep, started once for the variable depth tests, with a connected
/// client. The server listens on a free port on <c>localhost</c>; its folder is deleted afterwards.
/// </summary>
/// <remarks>
/// <code>
/// Line                  object
/// ├─ count              its own variable, level 0
/// └─ pump               its own variable, level 0
///    └─ lastStart       level 1
///       └─ inner        level 2
///          └─ deep      level 3
///             └─ Z      level 4
/// </code>
/// </remarks>
public sealed class VariableDepthSimulator : IAsyncLifetime
{
    /// <summary>
    /// The object at the top.
    /// </summary>
    public const string LineNodeId = "ns=2;s=Line";

    /// <summary>
    /// The structure variable under it.
    /// </summary>
    public const string PumpNodeId = "ns=2;s=Line.pump";

    private const string Layout = """
        {
          "namespaces": [ "urn:atc:sim:plant" ],
          "dataTypes": [
            { "name": "Deep", "kind": "Structure", "nodeId": "ns=2;s=DeepType", "fields": [ { "name": "Z", "type": "Byte" } ] },
            { "name": "Inner", "kind": "Structure", "nodeId": "ns=2;s=InnerType", "fields": [ { "name": "deep", "type": "Deep" } ] },
            { "name": "Start", "kind": "Structure", "nodeId": "ns=2;s=StartType", "fields": [ { "name": "inner", "type": "Inner" } ] },
            { "name": "Motor", "kind": "Structure", "nodeId": "ns=2;s=MotorType", "fields": [ { "name": "lastStart", "type": "Start" } ] }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "count", "nodeId": "ns=2;s=Line.count", "dataType": "Int32" },
              { "variable": "pump", "nodeId": "ns=2;s=Line.pump", "dataType": "Motor" }
            ] }
          ]
        }
        """;

    private readonly string folder = Path.Combine(
        Path.GetTempPath(),
        "Atc.Opc.Ua.Simulation.Tests",
        Guid.NewGuid().ToString("N"));

    private OpcUaSimulator? simulator;

    /// <summary>
    /// Gets the client, connected to the simulator.
    /// </summary>
    public OpcUaClient Client { get; } = new(NullLogger<OpcUaClient>.Instance);

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        Directory.CreateDirectory(folder);

        var layoutPath = Path.Combine(folder, "depth.layout.json");
        await File.WriteAllTextAsync(layoutPath, Layout, cancellationToken);

        var options = new OpcUaSimulatorOptions
        {
            LayoutPath = layoutPath,
            Port = GetFreePort(),
            PkiPath = Path.Combine(folder, "pki"),
        };

        options.HostNames.Add("localhost");

        simulator = new OpcUaSimulator(options, NullLoggerFactory.Instance);
        await simulator.StartAsync(cancellationToken);
        await Client.ConnectAsync(new Uri($"opc.tcp://localhost:{options.Port}"), cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await Client.DisconnectAsync();
        Client.Dispose();

        if (simulator is not null)
        {
            await simulator.DisposeAsync();
        }

        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (IOException)
        {
            // A file still in use stays behind in the temp folder
        }
    }

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return port;
    }
}