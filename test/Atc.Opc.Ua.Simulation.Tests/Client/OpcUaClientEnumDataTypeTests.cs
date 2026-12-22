namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// Enum DataTypes of <see cref="PlcSimulator"/>, read by themselves, as the CLI's enum commands read them.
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

    [Fact]
    public Task ReadEnumDataTypeAsync_InvalidNodeId_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => simulator.Client.ReadEnumDataTypeAsync("ns=3;i=abc", TestContext.Current.CancellationToken))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("'ns=3;i=abc' isn't a valid node id.*")
            .WithParameterName("dataTypeNodeId");

    [Fact]
    public async Task ReadEnumDataTypesAsync_LayoutsEnumAndStandardEnum_ShouldReturnBothInOrder()
    {
        // Act
        var enumDataTypes = await simulator.Client.ReadEnumDataTypesAsync(
            ["ns=3;s=\"Root.Types.OperatingMode\"", "i=852"],
            TestContext.Current.CancellationToken);

        // Assert
        enumDataTypes.Should().BeEquivalentTo(
            [
                new
                {
                    NodeId = "ns=3;s=\"Root.Types.OperatingMode\"",
                    Name = "OperatingMode",
                    Members = new[]
                    {
                        new { Name = "Off", Value = 0L },
                        new { Name = "Manual", Value = 1L },
                        new { Name = "Auto", Value = 2L },
                    },
                },
                new
                {
                    NodeId = "i=852",
                    Name = "ServerState",
                    Members = new[]
                    {
                        new { Name = "Running", Value = 0L },
                        new { Name = "Failed", Value = 1L },
                        new { Name = "NoConfiguration", Value = 2L },
                        new { Name = "Suspended", Value = 3L },
                        new { Name = "Shutdown", Value = 4L },
                        new { Name = "Test", Value = 5L },
                        new { Name = "CommunicationFault", Value = 6L },
                        new { Name = "Unknown", Value = 7L },
                    },
                },
            ],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task ReadEnumDataTypesAsync_NodeThatDoesNotExist_ShouldLeaveItOut()
    {
        // Act
        var enumDataTypes = await simulator.Client.ReadEnumDataTypesAsync(
            ["ns=3;s=\"Root.Types.OperatingMode\"", "ns=3;s=\"Root.Types.Missing\""],
            TestContext.Current.CancellationToken);

        // Assert
        enumDataTypes.Should().BeEquivalentTo([new { Name = "OperatingMode" }]);
    }

    [Fact]
    public Task ReadEnumDataTypesAsync_NotADataType_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => simulator.Client.ReadEnumDataTypesAsync(
                ["ns=3;s=\"Root.Objects.Plant.Header.mode\""],
                TestContext.Current.CancellationToken))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("Node 'ns=3;s=\"Root.Objects.Plant.Header.mode\"' has the NodeClass Variable, not DataType.*")
            .WithParameterName("dataTypeNodeIds");

    [Fact]
    public Task ReadEnumDataTypesAsync_InvalidNodeId_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => simulator.Client.ReadEnumDataTypesAsync(["ns=3;i=abc"], TestContext.Current.CancellationToken))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("'ns=3;i=abc' isn't a valid node id.*")
            .WithParameterName("dataTypeNodeIds");

    [Fact]
    public Task ReadEnumDataTypesAsync_NoNodes_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => simulator.Client.ReadEnumDataTypesAsync([], TestContext.Current.CancellationToken))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("At least one DataType node id is needed.*")
            .WithParameterName("dataTypeNodeIds");

    [Fact]
    public Task ReadEnumDataTypesAsync_BlankNodeId_ShouldThrowArgumentExceptionNamingTheParameter()
        => FluentActions
            .Awaiting(() => simulator.Client.ReadEnumDataTypesAsync([" "], TestContext.Current.CancellationToken))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("A DataType node id is missing or blank.*")
            .WithParameterName("dataTypeNodeIds");
}