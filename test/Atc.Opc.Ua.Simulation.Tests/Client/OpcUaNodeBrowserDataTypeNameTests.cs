namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// The data type names <see cref="OpcUaNodeBrowser"/> gives for <see cref="PlcSimulator"/>'s variables.
/// </summary>
public sealed class OpcUaNodeBrowserDataTypeNameTests(PlcSimulator simulator) : IClassFixture<PlcSimulator>
{
    private readonly OpcUaNodeBrowser browser = new();

    [Fact]
    public async Task BrowseChildrenAsync_ObjectWithVariables_ShouldNameEachVariablesDataType()
    {
        // Act
        var children = await browser.BrowseChildrenAsync(
            simulator.Client,
            "ns=3;s=\"Root.Objects.Plant.Header\"",
            TestContext.Current.CancellationToken);

        // Assert
        children.Should().BeEquivalentTo(
            [
                new { DisplayName = "name", DataTypeName = "String" },
                new { DisplayName = "heartbeat", DataTypeName = "UInt32" },
                new { DisplayName = "mode", DataTypeName = "OperatingMode" },
                new { DisplayName = "clock", DataTypeName = "DTL" },
            ]);
    }

    [Fact]
    public async Task BrowseChildrenAsync_ObjectWithObjectAndVariable_ShouldNameOnlyTheVariablesDataType()
    {
        // Act
        var children = await browser.BrowseChildrenAsync(
            simulator.Client,
            "ns=3;s=\"Root.Objects.Plant\"",
            TestContext.Current.CancellationToken);

        // Assert
        children.Should().BeEquivalentTo(
            [
                new { DisplayName = "Header", DataTypeName = (string?)null },
                new { DisplayName = "slots", DataTypeName = "Slot" },
            ]);
    }

    [Fact]
    public async Task ReadNodeAttributesAsync_EnumVariable_ShouldNameItsDataType()
    {
        // Act
        var attributes = await browser.ReadNodeAttributesAsync(
            simulator.Client,
            "ns=3;s=\"Root.Objects.Plant.Header.mode\"",
            TestContext.Current.CancellationToken);

        // Assert
        attributes.Should().BeEquivalentTo(new { DataTypeName = "OperatingMode" });
    }
}