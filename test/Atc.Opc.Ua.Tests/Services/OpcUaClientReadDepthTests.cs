namespace Atc.Opc.Ua.Tests.Services;

/// <summary>
/// A negative depth in the client's read methods, checked before anything is read: the client never connects.
/// </summary>
public sealed class OpcUaClientReadDepthTests
{
    private const string NodeId = "ns=2;s=Line.count";

    [Fact]
    public async Task ReadNodeVariableAsync_NegativeVariableDepth_ShouldThrowNamingTheDepth()
    {
        // Arrange
        using var client = new OpcUaClient(NullLogger<OpcUaClient>.Instance);

        // Act
        var act = () => client.ReadNodeVariableAsync(NodeId, includeSampleValue: false, nodeVariableReadDepth: -1, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithParameterName("nodeVariableReadDepth");
    }

    [Fact]
    public async Task ReadNodeVariablesAsync_NegativeVariableDepth_ShouldThrowNamingTheDepth()
    {
        // Arrange
        using var client = new OpcUaClient(NullLogger<OpcUaClient>.Instance);

        // Act
        var act = () => client.ReadNodeVariablesAsync([NodeId], includeSampleValues: false, nodeVariableReadDepth: -1, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithParameterName("nodeVariableReadDepth");
    }

    [Theory]
    [InlineData(-1, 0, "nodeObjectReadDepth")]
    [InlineData(1, -1, "nodeVariableReadDepth")]
    public async Task ReadNodeObjectAsync_NegativeDepth_ShouldThrowNamingThatDepth(
        int nodeObjectReadDepth,
        int nodeVariableReadDepth,
        string expectedParameterName)
    {
        // Arrange
        using var client = new OpcUaClient(NullLogger<OpcUaClient>.Instance);

        // Act
        var act = () => client.ReadNodeObjectAsync(
            NodeId,
            includeObjects: true,
            includeVariables: true,
            includeSampleValues: false,
            nodeObjectReadDepth,
            nodeVariableReadDepth,
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithParameterName(expectedParameterName);
    }
}