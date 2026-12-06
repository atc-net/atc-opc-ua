namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// The data types the client reads for <see cref="PlcSimulator"/>'s variables: the layout's own types by their
/// S7-style NodeIds, and the built-in types.
/// </summary>
public sealed class OpcUaClientDataTypeTests(PlcSimulator simulator) : IClassFixture<PlcSimulator>
{
    [Fact]
    public async Task ReadNodeVariableAsync_ArrayOfStructures_ShouldBeAnArrayOfTheStructure()
    {
        // Act
        var slots = await ReadAsync("ns=3;s=\"Root.Objects.Plant.slots\"");

        // Assert
        slots.Should().BeEquivalentTo(new
        {
            DataTypeOpcUa = new OpcUaDataType
            {
                NodeId = "ns=3;s=\"Root.Types.Slot\"",
                Name = "Slot",
                DisplayName = "Slot",
                IdentifierType = "String",
                Identifier = "Root.Types.Slot",
                Kind = OpcUaTypeKind.Structure,
                IsArray = true,
            },
            DataTypeDotnet = new { Kind = DotNetTypeKind.Array, Name = "Slot[]" },
        });
    }

    [Fact]
    public async Task ReadNodeVariableAsync_ArrayElement_ShouldBeTheStructure()
    {
        // Act
        var slot = await ReadAsync("ns=3;s=\"Root.Objects.Plant.slots.slots[0]\"");

        // Assert
        slot.Should().BeEquivalentTo(new
        {
            DataTypeOpcUa = new { NodeId = "ns=3;s=\"Root.Types.Slot\"", IsArray = false },
            DataTypeDotnet = new { Kind = DotNetTypeKind.Complex, Name = "Slot" },
        });
    }

    [Fact]
    public async Task ReadNodeVariableAsync_Structure_ShouldBeTheStructure()
    {
        // Act
        var clock = await ReadAsync("ns=3;s=\"Root.Objects.Plant.Header.clock\"");

        // Assert
        clock.Should().BeEquivalentTo(new
        {
            DataTypeOpcUa = new OpcUaDataType
            {
                NodeId = "ns=3;s=\"Root.Types.DTL\"",
                Name = "DTL",
                DisplayName = "DTL",
                IdentifierType = "String",
                Identifier = "Root.Types.DTL",
                Kind = OpcUaTypeKind.Structure,
                IsArray = false,
            },
        });
    }

    [Fact]
    public async Task ReadNodeVariableAsync_Enumeration_ShouldBeTheEnumWithItsMembers()
    {
        // Act
        var mode = await ReadAsync("ns=3;s=\"Root.Objects.Plant.Header.mode\"");

        // Assert
        mode.Should().BeEquivalentTo(
            new
            {
                DataTypeOpcUa = new { NodeId = "ns=3;s=\"Root.Types.OperatingMode\"", Kind = OpcUaTypeKind.Enum },
                DataTypeDotnet = new
                {
                    Kind = DotNetTypeKind.Enum,
                    EnumMembers = new[]
                    {
                        new { Name = "Off", Value = 0 },
                        new { Name = "Manual", Value = 1 },
                        new { Name = "Auto", Value = 2 },
                    },
                },
            },
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task ReadNodeVariableAsync_BuiltInType_ShouldBeThatPrimitive()
    {
        // Act
        var heartbeat = await ReadAsync("ns=3;s=\"Root.Objects.Plant.Header.heartbeat\"");

        // Assert
        heartbeat.Should().BeEquivalentTo(new
        {
            DataTypeOpcUa = new OpcUaDataType
            {
                NodeId = "i=7",
                Name = "UInt32",
                DisplayName = "UInt32",
                IdentifierType = "Numeric",
                Identifier = "7",
                Kind = OpcUaTypeKind.Primitive,
                IsArray = false,
            },
        });
    }

    private Task<NodeVariable?> ReadAsync(string nodeId)
        => simulator.Client.ReadNodeVariableAsync(
            nodeId,
            includeSampleValue: false,
            cancellationToken: TestContext.Current.CancellationToken);
}