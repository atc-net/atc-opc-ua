namespace Atc.Opc.Ua.Simulation.Tests.Values;

/// <summary>
/// A simulator with values of every kind, started once for the value tests on a fake clock, with a connected client.
/// The server listens on a free port on <c>localhost</c>; its folder is deleted afterwards.
/// </summary>
public sealed class ValuesSimulator : IAsyncLifetime
{
    private const string Layout = """
        {
          "namespaces": [ "urn:atc:sim:plant" ],
          "dataTypes": [
            { "name": "DTL", "kind": "Structure", "nodeId": "ns=2;s=DtlType",
              "fields": [ { "name": "YEAR", "type": "UInt16" }, { "name": "MONTH", "type": "Byte" }, { "name": "DAY", "type": "Byte" },
                          { "name": "WEEKDAY", "type": "Byte" }, { "name": "HOUR", "type": "Byte" }, { "name": "MINUTE", "type": "Byte" },
                          { "name": "SECOND", "type": "Byte" }, { "name": "NANOSECOND", "type": "UInt32" } ] },
            { "name": "Mode", "kind": "Enum", "nodeId": "ns=2;s=ModeType", "values": { "Stop": 4, "Run": 8 } },
            { "name": "Slot", "kind": "Structure", "nodeId": "ns=2;s=SlotType",
              "fields": [ { "name": "deviceId", "type": "String" }, { "name": "deviceValue", "type": "Float" },
                          { "name": "mode", "type": "Mode" }, { "name": "lastSeen", "type": "DTL" } ] }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "count", "nodeId": "ns=2;s=Line.count", "dataType": "Int32", "initialValue": 7 },
              { "variable": "level", "nodeId": "ns=2;s=Line.level", "dataType": "Float" },
              { "variable": "mode", "nodeId": "ns=2;s=Line.mode", "dataType": "Mode", "initialValue": "Run" },
              { "variable": "modes", "nodeId": "ns=2;s=Line.modes", "dataType": "Mode",
                "arrayOf": { "count": 2, "name": "modes[{i}]" }, "initialValue": [ "Stop", "Run" ] },
              { "variable": "slot", "nodeId": "ns=2;s=Line.slot", "dataType": "Slot",
                "initialValue": { "deviceId": "pump-1", "deviceValue": 21.5, "mode": "Run",
                                  "lastSeen": { "YEAR": 2026, "MONTH": 11, "DAY": 30 } } },
              { "variable": "slots", "nodeId": "ns=2;s=Line.slots", "dataType": "Slot",
                "arrayOf": { "count": 2, "name": "slots[{i}]" },
                "initialValue": [ { "deviceId": "pump-1" }, { "deviceId": "pump-2" } ] }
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
    /// Gets the time on the simulator's clock while it starts.
    /// </summary>
    public static DateTimeOffset StartTime { get; } = new(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Gets the client, connected to the simulator.
    /// </summary>
    public OpcUaClient Client { get; } = new(NullLogger<OpcUaClient>.Instance);

    /// <summary>
    /// Gets the client's session, for reading values as the server sends them.
    /// </summary>
    public ISession Session
        => Client.Session ?? throw new InvalidOperationException("The client isn't connected.");

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        Directory.CreateDirectory(folder);

        var layoutPath = Path.Combine(folder, "values.layout.json");
        await File.WriteAllTextAsync(layoutPath, Layout, cancellationToken);

        var options = new OpcUaSimulatorOptions
        {
            LayoutPath = layoutPath,
            Port = GetFreePort(),
            PkiPath = Path.Combine(folder, "pki"),
        };

        options.HostNames.Add("localhost");

        simulator = new OpcUaSimulator(options, NullLoggerFactory.Instance, new FakeTimeProvider(StartTime));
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

    /// <summary>
    /// Reads a variable's value, as the server sends it.
    /// </summary>
    /// <param name="nodeId">The variable's NodeId, e.g. <c>ns=2;s=Line.count</c>.</param>
    /// <returns>The value, with its timestamps and status.</returns>
    public Task<DataValue> ReadAsync(string nodeId)
        => Session.ReadValueAsync(NodeId.Parse(nodeId), TestContext.Current.CancellationToken);

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return port;
    }
}