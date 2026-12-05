namespace Atc.Opc.Ua.Simulation.Tests.Simulators;

/// <summary>
/// A simulator started once for a test class, with a connected client. The server listens on a free port on
/// <c>localhost</c>; its folder, with its layout file and certificates, is deleted afterwards. Each simulator gives
/// its layout, and may give a clock.
/// </summary>
public abstract class SimulatorFixture : IAsyncLifetime
{
    private readonly TestFolder folder = new();

    private OpcUaSimulator? simulator;

    /// <summary>
    /// Gets the client, connected to the simulator.
    /// </summary>
    public OpcUaClient Client { get; } = new(NullLogger<OpcUaClient>.Instance);

    /// <summary>
    /// Gets the client's session, for reading values as the server sends them.
    /// </summary>
    public ISession Session
        => Client.Session ?? throw new InvalidOperationException("The client isn't connected.");

    /// <summary>
    /// Gets the simulator's layout, as JSON.
    /// </summary>
    protected abstract string Layout { get; }

    /// <summary>
    /// Gets the simulator's clock, for its values' SourceTimestamps; <see langword="null"/> for the system's clock.
    /// </summary>
    protected virtual TimeProvider? Clock => null;

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var layoutPath = folder.GetPath($"{GetType().Name}.layout.json");
        await File.WriteAllTextAsync(layoutPath, Layout, cancellationToken);

        var options = new OpcUaSimulatorOptions
        {
            LayoutPath = layoutPath,
            Port = FreePort.Get(),
            PkiPath = folder.GetPath("pki"),
        };

        options.HostNames.Add("localhost");

        simulator = new OpcUaSimulator(options, NullLoggerFactory.Instance, Clock);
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

        folder.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Reads a variable's value, as the server sends it.
    /// </summary>
    /// <param name="nodeId">The variable's NodeId, e.g. <c>ns=2;s=Line.count</c>.</param>
    /// <returns>The value, with its timestamps and status.</returns>
    public Task<DataValue> ReadAsync(string nodeId)
        => Session.ReadValueAsync(
            NodeId.Parse(nodeId),
            TestContext.Current.CancellationToken);
}