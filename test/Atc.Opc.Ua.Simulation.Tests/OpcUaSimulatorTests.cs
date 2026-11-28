namespace Atc.Opc.Ua.Simulation.Tests;

/// <summary>
/// Starts the simulator in the test's process, on a free port on <c>localhost</c>, and reads it with the library's
/// client. Each test has its own folder, for its layout file and the server's certificates, deleted afterwards.
/// </summary>
public sealed class OpcUaSimulatorTests : IDisposable
{
    /// <summary>
    /// Two namespaces, so the server numbers a second one too: <c>urn:atc:sim:plant</c> is <c>ns=2</c>, and
    /// <c>urn:atc:sim:line</c> <c>ns=3</c>.
    /// </summary>
    private const string Layout = """
        {
          "namespaces": [ "urn:atc:sim:plant", "urn:atc:sim:line" ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=3;s=Line", "children": [
              { "object": "Pump", "nodeId": "ns=3;s=Line.Pump", "children": [
                { "variable": "speed", "nodeId": "ns=3;s=Line.Pump.speed", "dataType": "Float" }
              ] },
              { "variable": "count", "nodeId": "ns=2;i=1001", "dataType": "Int32" }
            ] }
          ]
        }
        """;

    private const string ObjectsFolderNodeId = "i=85";

    /// <summary>
    /// The server's own object under the Objects folder, with its diagnostics; the browse leaves it out.
    /// </summary>
    private const string ServerObjectNodeId = "i=2253";

    private readonly string folder = Path.Combine(
        Path.GetTempPath(),
        "Atc.Opc.Ua.Simulation.Tests",
        Guid.NewGuid().ToString("N"));

    public OpcUaSimulatorTests()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(LayoutPath, Layout);
    }

    private string LayoutPath => Path.Combine(folder, "plant.layout.json");

    private string PkiPath => Path.Combine(folder, "pki");

    [Fact]
    public async Task StartAsync_Layout_ClientShouldReadAVariableByTheLayoutsNodeId()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = CreateOptions();
        await using var simulator = new OpcUaSimulator(options, NullLoggerFactory.Instance);

        // Act
        await simulator.StartAsync(cancellationToken);
        using var client = await ConnectAsync(options.Port, cancellationToken);
        var speed = await client.ReadNodeVariableAsync(
            "ns=3;s=Line.Pump.speed",
            includeSampleValue: false,
            cancellationToken: cancellationToken);

        // Assert
        simulator.IsRunning.Should().BeTrue();
        speed.Should().NotBeNull();
        speed.DisplayName.Should().Be("speed");
        speed.DataTypeOpcUa.Name.Should().Be("Float");
    }

    [Fact]
    public async Task StartAsync_Layout_ClientShouldBrowseFromTheObjectsFolderDown()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = CreateOptions();
        await using var simulator = new OpcUaSimulator(options, NullLoggerFactory.Instance);

        // Act
        await simulator.StartAsync(cancellationToken);
        using var client = await ConnectAsync(options.Port, cancellationToken);
        var objects = await client.ReadNodeObjectAsync(
            ObjectsFolderNodeId,
            includeObjects: true,
            includeVariables: true,
            includeSampleValues: false,
            nodeObjectReadDepth: 3,
            nodeVariableReadDepth: 1,
            excludeObjectNodeIds: [ServerObjectNodeId],
            cancellationToken: cancellationToken);

        // Assert
        objects.Should().NotBeNull();
        var line = objects.NodeObjects.Should().ContainSingle(node => node.NodeId == "ns=3;s=Line").Subject;
        line.NodeVariables.Select(node => node.NodeId).Should().Equal("ns=2;i=1001");
        var pump = line.NodeObjects.Should().ContainSingle().Subject;
        pump.NodeId.Should().Be("ns=3;s=Line.Pump");
        pump.NodeVariables.Select(node => node.NodeId).Should().Equal("ns=3;s=Line.Pump.speed");
    }

    [Fact]
    public async Task StartAsync_AlreadyRunning_ShouldThrow()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var simulator = new OpcUaSimulator(CreateOptions(), NullLoggerFactory.Instance);
        await simulator.StartAsync(cancellationToken);

        // Act
        var act = () => simulator.StartAsync(cancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("The simulator is already running.");
    }

    [Fact]
    public async Task StopAsync_Running_ShouldFreeThePort()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = CreateOptions();
        await using var simulator = new OpcUaSimulator(options, NullLoggerFactory.Instance);
        await simulator.StartAsync(cancellationToken);

        // Act
        await simulator.StopAsync(cancellationToken);

        // Assert
        simulator.IsRunning.Should().BeFalse();
        using var listener = new TcpListener(IPAddress.Any, options.Port);
        listener.Start();
        listener.Stop();
    }

    [Fact]
    public async Task StartAsyncAndStopAsync_Running_ShouldLogTheEndpointUrls()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = CreateOptions();
        var logs = new FakeLogCollector();
        using var loggerFactory = CreateLoggerFactory(logs);
        await using var simulator = new OpcUaSimulator(options, loggerFactory);

        // Act
        await simulator.StartAsync(cancellationToken);
        await simulator.StopAsync(cancellationToken);

        // Assert: the OPC UA stack puts the machine's name in place of localhost in the server's addresses
        var endpointUrl = $"opc.tcp://{Utils.GetHostName()}:{options.Port}";
        logs.GetSnapshot().Select(log => (log.Level, log.Id.Id, log.Message)).Should().Equal(
            (LogLevel.Information, 20000, $"The simulator serves '{LayoutPath}' at {endpointUrl}."),
            (LogLevel.Information, 20001, $"The simulator at {endpointUrl} has stopped."));
    }

    [Fact]
    public async Task StartAsync_LayoutWithMistakes_ShouldThrowBeforeMakingACertificate()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(LayoutPath, """{ "namespaces": [ "urn:atc:sim:plant" ], "nodes": [ { "object": "Line" } ] }""", cancellationToken);
        await using var simulator = new OpcUaSimulator(CreateOptions(), NullLoggerFactory.Instance);

        // Act
        var act = () => simulator.StartAsync(cancellationToken);

        // Assert
        await act.Should().ThrowAsync<SimulationFileException>();
        Directory.Exists(PkiPath).Should().BeFalse();
    }

    [Fact]
    public async Task StartAsync_HostNameNotOnTheCertificate_ShouldMakeANewCertificate()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var first = CreateOptions();
        await using (var simulator = new OpcUaSimulator(first, NullLoggerFactory.Instance))
        {
            await simulator.StartAsync(cancellationToken);
        }

        var certificatesBefore = GetCertificateFiles();
        var second = CreateOptions();
        second.HostNames.Add("simulator.test");
        var logs = new FakeLogCollector();
        using var loggerFactory = CreateLoggerFactory(logs);

        // Act
        await using var restarted = new OpcUaSimulator(second, loggerFactory);
        await restarted.StartAsync(cancellationToken);
        using var client = await ConnectAsync(second.Port, cancellationToken);

        // Assert
        certificatesBefore.Should().ContainSingle();
        GetCertificateFiles().Should().ContainSingle().Which.Should().NotBe(certificatesBefore[0]);
        client.IsConnected().Should().BeTrue();
        var warning = logs.GetSnapshot()[0];
        (warning.Level, warning.Id.Id, warning.Message).Should().Be((
            LogLevel.Warning,
            20010,
            $"The simulator's certificate in '{Path.Combine(PkiPath, "own")}' doesn't have the host names simulator.test; making a new one."));
    }

    public void Dispose()
    {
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
    /// A logger factory that collects the simulator's own logs, at Information and above; the OPC UA stack's loggers,
    /// which the simulator makes from the same factory, log nothing.
    /// </summary>
    private static ILoggerFactory CreateLoggerFactory(FakeLogCollector logs)
        => LoggerFactory.Create(builder => builder
            .SetMinimumLevel(LogLevel.None)
            .AddFilter("Atc.Opc.Ua.Simulation", LogLevel.Information)
            .AddProvider(new FakeLoggerProvider(logs)));

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return port;
    }

    private static async Task<OpcUaClient> ConnectAsync(
        int port,
        CancellationToken cancellationToken)
    {
        var client = new OpcUaClient(NullLogger<OpcUaClient>.Instance);

        try
        {
            await client.ConnectAsync(new Uri($"opc.tcp://localhost:{port}"), cancellationToken);
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private OpcUaSimulatorOptions CreateOptions()
    {
        var options = new OpcUaSimulatorOptions
        {
            LayoutPath = LayoutPath,
            Port = GetFreePort(),
            PkiPath = PkiPath,
        };

        options.HostNames.Add("localhost");

        return options;
    }

    private string[] GetCertificateFiles()
        => Directory.GetFiles(Path.Combine(PkiPath, "own", "certs"));
}