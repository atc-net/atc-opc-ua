namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// What <see cref="OpcUaClient.ReadNodeVariablesAsync"/> does with a node it can't read as a variable, in
/// <see cref="PlcSimulator"/>: it throws, naming its own parameter.
/// </summary>
public sealed class OpcUaClientReadVariablesTests(PlcSimulator simulator) : IClassFixture<PlcSimulator>
{
    [Fact]
    public Task ReadNodeVariablesAsync_InvalidNodeId_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => ReadVariablesAsync("ns=3;i=abc"))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("'ns=3;i=abc' isn't a valid node id.*")
            .WithParameterName("nodeIds");

    [Fact]
    public Task ReadNodeVariablesAsync_NotAVariable_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => ReadVariablesAsync("ns=3;s=\"Root.Objects.Plant.Header\""))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("Node 'ns=3;s=\"Root.Objects.Plant.Header\"' has the NodeClass Object, not Variable.*")
            .WithParameterName("nodeIds");

    private Task<IList<NodeVariable>> ReadVariablesAsync(string nodeId)
        => simulator.Client.ReadNodeVariablesAsync(
            [nodeId],
            includeSampleValues: false,
            cancellationToken: TestContext.Current.CancellationToken);
}