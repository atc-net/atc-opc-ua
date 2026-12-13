using UANodeSet = Opc.Ua.Export.UANodeSet;

namespace Atc.Opc.Ua.Simulation;

/// <summary>
/// An OPC UA server that looks like a PLC, with the address space of a layout file. It runs in the caller's process,
/// with one endpoint without security, for anonymous clients.
/// </summary>
/// <example>
/// <code>
/// await using var simulator = new OpcUaSimulator(
///     new OpcUaSimulatorOptions { LayoutPath = "plant.layout.json" },
///     loggerFactory);
///
/// await simulator.StartAsync(cancellationToken);
/// // clients connect to opc.tcp://&lt;machine name&gt;:4840
/// await simulator.StopAsync(cancellationToken);
/// </code>
/// </example>
public sealed partial class OpcUaSimulator : IAsyncDisposable
{
    private readonly OpcUaSimulatorOptions options;

    private readonly SimulatorTelemetryContext telemetry;

    private readonly ILogger<OpcUaSimulator> logger;

    private readonly TimeProvider timeProvider;

    /// <summary>
    /// The running server's application, which disposing stops; <see langword="null"/> while the simulator isn't
    /// running.
    /// </summary>
    private ApplicationInstance? application;

    private bool disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="OpcUaSimulator"/> class.
    /// </summary>
    /// <param name="options">The simulator's options: its layout file, port, host names and certificate folder.</param>
    /// <param name="loggerFactory">
    /// The loggers for the simulator and the OPC UA stack, or <see langword="null"/> for no logging.
    /// </param>
    /// <param name="timeProvider">
    /// The clock for the values' SourceTimestamps; <see langword="null"/> for the system's clock.
    /// </param>
    public OpcUaSimulator(
        OpcUaSimulatorOptions options,
        ILoggerFactory? loggerFactory = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.LayoutPath))
        {
            throw new ArgumentException("The options have no layout file; set LayoutPath.", nameof(options));
        }

        if (options.Port is < 1 or > IPEndPoint.MaxPort)
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.Port, "The port must be from 1 to 65535.");
        }

        this.options = options;
        loggerFactory ??= NullLoggerFactory.Instance;
        telemetry = new SimulatorTelemetryContext(loggerFactory);
        logger = loggerFactory.CreateLogger<OpcUaSimulator>();
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Gets a value indicating whether the server is running.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> from <see cref="StartAsync"/> until <see cref="StopAsync"/>.
    /// </returns>
    public bool IsRunning => application is not null;

    /// <summary>
    /// Starts the server: reads the layout, then starts the server with the layout's address space and its values.
    /// </summary>
    /// <remarks>
    /// The layout is read first, so a layout with mistakes throws before the server touches its certificate folder or
    /// opens its port. Every variable starts with the layout's value, or its type's default, with the start time as
    /// its SourceTimestamp.
    /// </remarks>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes once clients can connect.</returns>
    /// <exception cref="SimulationFileException">The layout file has mistakes.</exception>
    /// <exception cref="InvalidOperationException">
    /// The simulator is already running, or the server numbers the layout's namespaces differently than the layout.
    /// </exception>
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (application is not null)
        {
            throw new InvalidOperationException("The simulator is already running.");
        }

        // The layout's address space and its NodeSet, before anything touches the certificates or the port
        var addressSpace = LayoutFileResolver.Resolve(LayoutFileReader.Read(options.LayoutPath));
        var nodeSet = WriteNodeSet(NodeSetBuilder.Build(addressSpace, telemetry));

        // The server's configuration and certificate
        var newApplication = await SimulatorApplicationFactory.CreateAsync(options, telemetry, logger, cancellationToken);

        try
        {
            // The server, which loads the NodeSet as it starts
            var server = new StandardServer(telemetry);
            server.AddNodeManager(CreateNodeManagerFactory(addressSpace, nodeSet));

            await newApplication.StartAsync(server, cancellationToken);

            // The server numbers the layout's namespaces as the layout does, or it stops again
            var misnumbered = ServerNamespaceCheck.GetMisnumbered(
                addressSpace.Namespaces,
                server.CurrentInstance.NamespaceUris.ToArray());

            if (misnumbered.Count > 0)
            {
                throw new InvalidOperationException(
                    "The server numbers the layout's namespaces differently, so the layout's NodeIds would name " +
                    $"other nodes: {string.Join("; ", misnumbered)}.");
            }
        }
        catch
        {
            await newApplication.DisposeAsync();
            throw;
        }

        application = newApplication;
        LogStarted(options.LayoutPath, GetEndpointUrls(newApplication));
    }

    /// <summary>
    /// Stops the server, so clients are disconnected and the port is free again. Does nothing when the server isn't
    /// running.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes once the server has stopped.</returns>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (application is not { } running)
        {
            return;
        }

        application = null;
        await running.DisposeAsync();
        LogStopped(GetEndpointUrls(running));
    }

    /// <summary>
    /// Stops the server if it's running.
    /// </summary>
    /// <returns>A task that completes once the server has stopped.</returns>
    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        await StopAsync();
    }

    /// <summary>
    /// Gets the server's endpoint URLs, for the log, e.g. <c>opc.tcp://PC-1:4840, opc.tcp://localhost:4840</c>.
    /// </summary>
    /// <param name="application">The server's application.</param>
    /// <returns>The URLs, separated by commas.</returns>
    private static string GetEndpointUrls(ApplicationInstance application)
    {
        if (application.ApplicationConfiguration?.ServerConfiguration is not { } server)
        {
            return string.Empty;
        }

        string[] urls = [.. server.BaseAddresses, .. server.AlternateBaseAddresses];

        return string.Join(", ", urls);
    }

    /// <summary>
    /// Writes a NodeSet as XML, for the server to load as it starts.
    /// </summary>
    /// <param name="nodeSet">The layout's NodeSet.</param>
    /// <returns>The XML.</returns>
    private static byte[] WriteNodeSet(UANodeSet nodeSet)
    {
        using var xml = new MemoryStream();
        nodeSet.Write(xml);

        return xml.ToArray();
    }

    /// <summary>
    /// Creates the node manager that loads the layout's NodeSet into the server, with the layout's namespaces in the
    /// layout's order, so the server numbers them as the layout does, from <c>ns=2</c>. Once the nodes are loaded, it
    /// writes their values at start.
    /// </summary>
    /// <param name="addressSpace">The layout's address space, for its namespaces and its values.</param>
    /// <param name="nodeSet">The layout's NodeSet, as XML.</param>
    /// <returns>The node manager's factory.</returns>
    private RuntimeNodeSetNodeManagerFactory CreateNodeManagerFactory(
        AddressSpace addressSpace,
        byte[] nodeSet)
    {
        var source = RuntimeNodeSetSource.FromStream(
            Path.GetFileName(options.LayoutPath),
            _ => ValueTask.FromResult<Stream>(new MemoryStream(nodeSet, writable: false)),
            [.. addressSpace.Namespaces]);

        return new RuntimeNodeSetNodeManagerFactory(new RuntimeNodeSetOptions
        {
            Sources = [source],
            DefaultNamespaceUri = addressSpace.Namespaces[0],
            Configure = builder => InitialValueWriter.Write(
                addressSpace,
                nodeId => builder.Node<BaseVariableState>(nodeId).Node,
                builder.Context,
                new DateTimeUtc(timeProvider.GetUtcNow())),
        });
    }
}