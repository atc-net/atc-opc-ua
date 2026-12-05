namespace Atc.Opc.Ua.Simulation.Tests.Scanner;

/// <summary>
/// The sample values a scan of <see cref="PlcSimulator"/> gives: each variable's value at start, as text.
/// </summary>
public sealed class OpcUaScannerSampleValuesTests(PlcSimulator simulator) : IClassFixture<PlcSimulator>
{
    [Fact]
    public async Task ScanAsync_VariableWithALayoutValue_ShouldGiveThatValueAsText()
    {
        // Act
        var sampleValues = await ScanSampleValuesAsync();

        // Assert: text as it is, a number with a decimal point, a Boolean, an enum as its number, a DTL's field
        sampleValues.Should().Contain(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ns=2;i=6001"] = "Atc",
            ["ns=3;s=\"Root.Objects.Plant.Header.name\""] = "Line 1",
            ["ns=3;s=\"Root.Objects.Plant.Header.mode\""] = "2",
            ["ns=3;s=\"Root.Objects.Plant.Header.clock.YEAR\""] = "2026",
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[0].deviceId\""] = "pump-1",
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[0].deviceValue\""] = "21.5",
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[0].online\""] = "True",
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[1].mode\""] = "1",
        });
    }

    [Fact]
    public async Task ScanAsync_VariableWithoutALayoutValue_ShouldGiveItsTypesZeroAsText()
    {
        // Act
        var sampleValues = await ScanSampleValuesAsync();

        // Assert: the heartbeat, and the empty third slot
        sampleValues.Should().Contain(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ns=3;s=\"Root.Objects.Plant.Header.heartbeat\""] = "0",
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[2].deviceId\""] = string.Empty,
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[2].deviceValue\""] = "0",
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[2].online\""] = "False",
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[2].mode\""] = "0",
        });
    }

    [Fact]
    public async Task ScanAsync_Structure_ShouldGiveNoSampleValue()
    {
        // Act
        var sampleValues = await ScanSampleValuesAsync();

        // Assert: a structure's value isn't kept as a sample, only its fields' values, as variables of their own
        sampleValues.Should().Contain(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ns=3;s=\"Root.Objects.Plant.Header.clock\""] = string.Empty,
            ["ns=3;s=\"Root.Objects.Plant.slots\""] = string.Empty,
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[0]\""] = string.Empty,
            ["ns=3;s=\"Root.Objects.Plant.slots.slots[0].lastSeen\""] = string.Empty,
        });
    }

    /// <summary>
    /// Scans the Objects folder with sample values, without what every server has there: Server, Aliases and
    /// Locations.
    /// </summary>
    /// <returns>Each variable's sample value, by its NodeId.</returns>
    private async Task<Dictionary<string, string>> ScanSampleValuesAsync()
    {
        var result = await new OpcUaScanner(NullLogger<OpcUaScanner>.Instance).ScanAsync(
            simulator.Client,
            new OpcUaScannerOptions
            {
                StartingNodeId = "i=85",
                IncludeSampleValues = true,
                ExcludeObjectNodeIds = { "i=2253", "i=23470", "i=31915" },
            },
            TestContext.Current.CancellationToken);

        return result.Root.SelfAndDescendants()
            .OfType<NodeVariable>()
            .ToDictionary(
                variable => variable.NodeId,
                variable => variable.SampleValue,
                StringComparer.Ordinal);
    }
}