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
}