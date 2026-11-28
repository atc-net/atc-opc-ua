namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// The client's variable depth, read from <see cref="VariableDepthSimulator"/>: how many levels of child variables are
/// read below an object's own variables, or below the variable a read starts at.
/// </summary>
public sealed class OpcUaClientVariableDepthTests(VariableDepthSimulator simulator) : IClassFixture<VariableDepthSimulator>
{
    [Theory]
    [InlineData(0, "count, pump")]
    [InlineData(1, "count, pump [lastStart]")]
    [InlineData(2, "count, pump [lastStart [inner]]")]
    [InlineData(3, "count, pump [lastStart [inner [deep]]]")]
    [InlineData(4, "count, pump [lastStart [inner [deep [Z]]]]")]
    [InlineData(5, "count, pump [lastStart [inner [deep [Z]]]]")]
    public async Task ReadNodeObjectAsync_VariableDepth_ShouldReadThatManyLevelsBelowTheObjectsVariables(
        int depth,
        string expected)
    {
        // Act
        var line = await simulator.Client.ReadNodeObjectAsync(
            VariableDepthSimulator.LineNodeId,
            includeObjects: true,
            includeVariables: true,
            includeSampleValues: false,
            nodeVariableReadDepth: depth,
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Describe(line.NodeVariables).Should().Be(expected);
    }

    [Theory]
    [InlineData(0, "")]
    [InlineData(1, "lastStart")]
    [InlineData(2, "lastStart [inner]")]
    [InlineData(3, "lastStart [inner [deep]]")]
    [InlineData(4, "lastStart [inner [deep [Z]]]")]
    public async Task ReadNodeVariableAsync_VariableDepth_ShouldReadThatManyLevelsBelowTheVariable(
        int depth,
        string expected)
    {
        // Act
        var pump = await simulator.Client.ReadNodeVariableAsync(
            VariableDepthSimulator.PumpNodeId,
            includeSampleValue: false,
            nodeVariableReadDepth: depth,
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Describe(pump.NodeVariables).Should().Be(expected);
    }

    /// <summary>
    /// Describes variables and their children by name, e.g. <c>count, pump [lastStart]</c>, sorted, as the server may
    /// browse them in any order.
    /// </summary>
    private static string Describe(
        IEnumerable<Atc.Opc.Ua.Contracts.NodeVariable> variables)
        => string.Join(
            ", ",
            variables
                .OrderBy(variable => variable.DisplayName, StringComparer.Ordinal)
                .Select(variable => variable.NodeVariables.Count == 0
                    ? variable.DisplayName
                    : $"{variable.DisplayName} [{Describe(variable.NodeVariables)}]"));
}