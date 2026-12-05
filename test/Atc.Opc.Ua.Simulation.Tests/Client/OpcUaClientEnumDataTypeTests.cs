namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// An enum DataType of <see cref="PlcSimulator"/>, read by itself, as the CLI's enum command reads it.
/// </summary>
public sealed class OpcUaClientEnumDataTypeTests(PlcSimulator simulator) : IClassFixture<PlcSimulator>
{
    [Fact]
    public async Task ReadEnumDataTypeAsync_LayoutsEnum_ShouldHaveItsNameAndItsValuesInOrder()
    {
        // Act
        var operatingMode = await simulator.Client.ReadEnumDataTypeAsync(
            "ns=3;s=\"Root.Types.OperatingMode\"",
            TestContext.Current.CancellationToken);

        // Assert
        operatingMode.Should().BeEquivalentTo(
            new
            {
                NodeId = "ns=3;s=\"Root.Types.OperatingMode\"",
                Name = "OperatingMode",
                DisplayName = "OperatingMode",
                HasEnumValues = true,
                Members = new[]
                {
                    new { Name = "Off", Value = 0L },
                    new { Name = "Manual", Value = 1L },
                    new { Name = "Auto", Value = 2L },
                },
            },
            options => options.WithStrictOrdering());
    }
}