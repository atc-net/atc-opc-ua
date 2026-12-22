namespace Atc.Opc.Ua.Simulation.Tests.Values;

/// <summary>
/// What a client may write in <see cref="WritableSimulator"/>: only the variables the layout makes writable.
/// </summary>
public sealed class OpcUaSimulatorWriteTests(WritableSimulator simulator) : IClassFixture<WritableSimulator>
{
    [Fact]
    public async Task WriteNodeAsync_WritableVariable_ShouldHaveTheNewValue()
    {
        // Act
        await simulator.Client.WriteNodeAsync("ns=2;s=Line.setpoint", 42.5f, TestContext.Current.CancellationToken);

        // Assert
        (await simulator.ReadAsync("ns=2;s=Line.setpoint")).WrappedValue.Should().Be(new Variant(42.5f));
    }

    [Fact]
    public async Task WriteNodeAsync_WritableEnum_ShouldHaveTheNewValue()
    {
        // Act
        await simulator.Client.WriteNodeAsync("ns=2;s=Line.mode", 4, TestContext.Current.CancellationToken);

        // Assert
        (await simulator.ReadAsync("ns=2;s=Line.mode")).WrappedValue.Should().Be(new Variant(4));
    }

    [Fact]
    public async Task WriteNodeAsync_ReadOnlyVariable_ShouldBeRefusedByTheServer()
    {
        // Act
        var act = () => simulator.Client.WriteNodeAsync("ns=2;s=Line.temperature", 30f, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<ServiceResultException>()).Which.StatusCode.Should().Be(StatusCodes.BadNotWritable);
        (await simulator.ReadAsync("ns=2;s=Line.temperature")).WrappedValue.Should().Be(new Variant(19.5f));
    }

    [Fact]
    public async Task WriteNodesAsync_TwoWritableVariables_ShouldHaveTheNewValues()
    {
        // Arrange
        var nodesToWrite = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["ns=2;s=Line.setpoint"] = 12.5f,
            ["ns=2;s=Line.mode"] = 8,
        };

        // Act
        await simulator.Client.WriteNodesAsync(nodesToWrite, TestContext.Current.CancellationToken);

        // Assert
        var setpoint = await simulator.ReadAsync("ns=2;s=Line.setpoint");
        var mode = await simulator.ReadAsync("ns=2;s=Line.mode");
        new[] { setpoint.WrappedValue, mode.WrappedValue }.Should().Equal(new Variant(12.5f), new Variant(8));
    }

    [Fact]
    public async Task WriteNodesAsync_WritableAndReadOnlyVariable_ShouldWriteTheWritableOneAndThrowNamingTheRefusedOne()
    {
        // Arrange
        var nodesToWrite = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["ns=2;s=Line.setpoint"] = 30.5f,
            ["ns=2;s=Line.temperature"] = 30.5f,
        };

        // Act
        var act = () => simulator.Client.WriteNodesAsync(nodesToWrite, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<ServiceResultException>()
                .WithMessage("Writing failed for 'ns=2;s=Line.temperature': BadNotWritable."))
            .Which.StatusCode.Should().Be(StatusCodes.BadNotWritable);
        var setpoint = await simulator.ReadAsync("ns=2;s=Line.setpoint");
        var temperature = await simulator.ReadAsync("ns=2;s=Line.temperature");
        new[] { setpoint.WrappedValue, temperature.WrappedValue }.Should().Equal(new Variant(30.5f), new Variant(19.5f));
    }

    [Fact]
    public Task WriteNodesAsync_NoNodes_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => simulator.Client.WriteNodesAsync(new Dictionary<string, object>(StringComparer.Ordinal), TestContext.Current.CancellationToken))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("At least one node to write is needed.*")
            .WithParameterName("nodesToWrite");

    [Fact]
    public Task WriteNodesAsync_InvalidNodeId_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => simulator.Client.WriteNodesAsync(
                new Dictionary<string, object>(StringComparer.Ordinal) { ["ns=2;i=abc"] = 1.5f },
                TestContext.Current.CancellationToken))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("'ns=2;i=abc' isn't a valid node id.*")
            .WithParameterName("nodesToWrite");

    [Fact]
    public Task WriteNodesAsync_DecimalValue_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => simulator.Client.WriteNodesAsync(
                new Dictionary<string, object>(StringComparer.Ordinal) { ["ns=2;s=Line.setpoint"] = 1.5m },
                TestContext.Current.CancellationToken))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("A value of type Decimal can't be written to an OPC UA node.*")
            .WithParameterName("nodesToWrite");
}