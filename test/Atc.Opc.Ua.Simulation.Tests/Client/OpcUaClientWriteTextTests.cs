namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// What <see cref="OpcUaClient.WriteNodeTextAsync"/> does with text, in <see cref="WritableSimulator"/>: it converts it
/// by the variable's own data type.
/// </summary>
public sealed class OpcUaClientWriteTextTests(WritableSimulator simulator) : IClassFixture<WritableSimulator>
{
    [Fact]
    public async Task WriteNodeTextAsync_Number_ShouldWriteItAsTheVariablesDataType()
    {
        // Act
        await WriteTextAsync("ns=2;s=Line.setpoint", "42.5");

        // Assert
        (await simulator.ReadAsync("ns=2;s=Line.setpoint")).WrappedValue.Should().Be(new Variant(42.5f));
    }

    [Fact]
    public async Task WriteNodeTextAsync_EnumValuesNumber_ShouldWriteItAsAnInt32()
    {
        // Act
        await WriteTextAsync("ns=2;s=Line.mode", "4");

        // Assert
        (await simulator.ReadAsync("ns=2;s=Line.mode")).WrappedValue.Should().Be(new Variant(4));
    }

    [Fact]
    public Task WriteNodeTextAsync_DecimalComma_ShouldThrowNamingTheTextAndTheDataType()
        => FluentActions
            .Awaiting(() => WriteTextAsync("ns=2;s=Line.setpoint", "21,5"))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("'21,5' isn't a valid Float for node 'ns=2;s=Line.setpoint'.*");

    [Fact]
    public Task WriteNodeTextAsync_EnumValuesName_ShouldThrowSayingItsWrittenAsItsNumber()
        => FluentActions
            .Awaiting(() => WriteTextAsync("ns=2;s=Line.mode", "Run"))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("'Run' isn't a valid value for node 'ns=2;s=Line.mode'; an enum value is written as its number.*");

    [Fact]
    public Task WriteNodeTextAsync_Structure_ShouldThrowSayingItCantBeWrittenAsText()
        => FluentActions
            .Awaiting(() => WriteTextAsync("ns=2;s=Line.pair", "1"))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("Node 'ns=2;s=Line.pair' has the data type ExtensionObject, which can't be written as text.*");

    [Fact]
    public Task WriteNodeTextAsync_Array_ShouldThrowSayingItCantBeWrittenAsText()
        => FluentActions
            .Awaiting(() => WriteTextAsync("ns=2;s=Line.levels", "[1,2]"))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("Node 'ns=2;s=Line.levels' is an array, which can't be written as text.*");

    [Fact]
    public async Task WriteNodeTextAsync_NodeThatDoesNotExist_ShouldThrowBadNodeIdUnknown()
        => (await FluentActions
                .Awaiting(() => WriteTextAsync("ns=2;s=Line.missing", "1"))
                .Should().ThrowAsync<ServiceResultException>())
            .Which.StatusCode.Should().Be(StatusCodes.BadNodeIdUnknown);

    [Fact]
    public async Task WriteNodeTextAsync_ReadOnlyVariable_ShouldBeRefusedByTheServer()
        => (await FluentActions
                .Awaiting(() => WriteTextAsync("ns=2;s=Line.temperature", "30"))
                .Should().ThrowAsync<ServiceResultException>())
            .Which.StatusCode.Should().Be(StatusCodes.BadNotWritable);

    private Task WriteTextAsync(
        string nodeId,
        string text)
        => simulator.Client.WriteNodeTextAsync(
            nodeId,
            text,
            TestContext.Current.CancellationToken);
}