namespace Atc.Opc.Ua.Simulation.Tests.Layout.Resolving;

public sealed class LayoutFileResolverTests
{
    private const string PlantLayout = """
        {
          "namespaces": [ "urn:atc:sim:plant" ],
          "dataTypes": [
            { "name": "DTL", "kind": "Structure", "nodeId": "ns=2;s=DtlType",
              "fields": [ { "name": "YEAR", "type": "UInt16" }, { "name": "MONTH", "type": "Byte" } ] },
            { "name": "Motor", "kind": "Structure", "nodeId": "ns=2;s=MotorType",
              "fields": [ { "name": "Speed", "type": "Float" }, { "name": "lastStart", "type": "DTL" } ] },
            { "name": "OperatingState", "kind": "Enum", "nodeId": "ns=2;s=OperatingState", "values": { "Stop": 4, "Run": 8 } }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "state", "nodeId": "ns=2;s=Line.state", "dataType": "OperatingState", "initialValue": "Run" },
              { "variable": "pump", "nodeId": "nsu=urn:atc:sim:plant;s=Line.pump", "dataType": "Motor",
                "arrayOf": { "count": 2, "name": "pump[{i}]" },
                "initialValue": [ { "Speed": 1.5, "lastStart": { "YEAR": 2026 } }, { "Speed": 2.5 } ] }
            ] }
          ]
        }
        """;

    [Fact]
    public void Resolve_ArrayOfStructures_ShouldContainEveryElementAndMember()
    {
        // Act
        var addressSpace = Resolve(PlantLayout);

        // Assert
        addressSpace.AllNodes().Select(n => $"{n.Name} {n.NodeId}").Should().Equal(
            "Line ns=2;s=Line",
            "state ns=2;s=Line.state",
            "pump ns=2;s=Line.pump",
            "pump[0] ns=2;s=Line.pump.pump[0]",
            "Speed ns=2;s=Line.pump.pump[0].Speed",
            "lastStart ns=2;s=Line.pump.pump[0].lastStart",
            "YEAR ns=2;s=Line.pump.pump[0].lastStart.YEAR",
            "MONTH ns=2;s=Line.pump.pump[0].lastStart.MONTH",
            "pump[1] ns=2;s=Line.pump.pump[1]",
            "Speed ns=2;s=Line.pump.pump[1].Speed",
            "lastStart ns=2;s=Line.pump.pump[1].lastStart",
            "YEAR ns=2;s=Line.pump.pump[1].lastStart.YEAR",
            "MONTH ns=2;s=Line.pump.pump[1].lastStart.MONTH");
    }

    [Fact]
    public void Resolve_Nodes_ShouldKnowWhereTheyComeFrom()
    {
        // Act
        var addressSpace = Resolve(PlantLayout);

        // Assert
        var pump = Find(addressSpace, "ns=2;s=Line.pump");
        pump.Source.Should().Be(AddressSpaceNodeSource.Layout);
        pump.ArrayLength.Should().Be(2);
        pump.Children[0].Source.Should().Be(AddressSpaceNodeSource.ArrayElement);
        pump.Children[0].Parent.Should().BeSameAs(pump);
        pump.Children[0].Children[0].Source.Should().Be(AddressSpaceNodeSource.StructureMember);
        Find(addressSpace, "ns=2;s=Line").Kind.Should().Be(AddressSpaceNodeKind.Object);
    }

    [Fact]
    public void Resolve_Types_ShouldBeLookedUp()
    {
        // Act
        var addressSpace = Resolve(PlantLayout);

        // Assert
        Find(addressSpace, "ns=2;s=Line.pump").DataType.DataType.Name.Should().Be("Motor");
        Find(addressSpace, "ns=2;s=Line.pump.pump[0].Speed").DataType.BuiltInType.Should().Be(BuiltInType.Float);
        Find(addressSpace, "ns=2;s=Line.pump.pump[0].lastStart").DataType.IsStructure.Should().BeTrue();
        Find(addressSpace, "ns=2;s=Line.state").DataType.DataType.Kind.Should().Be(LayoutDataTypeKind.Enum);
    }

    [Fact]
    public void Resolve_DataTypes_ShouldHaveTheirFieldsEncodingAndEnumValues()
    {
        // Act
        var addressSpace = Resolve(PlantLayout);

        // Assert
        var motor = addressSpace.DataTypes.Single(t => t.Name == "Motor");
        motor.NodeId.ToString().Should().Be("ns=2;s=MotorType");
        motor.EncodingNodeId.ToString().Should().Be("ns=2;s=MotorType.DefaultBinary");
        motor.EnumValuesNodeId.Should().BeNull();
        motor.Fields.Select(f => $"{f.Name} {f.Type.Name}").Should().Equal("Speed Float", "lastStart DTL");

        var state = addressSpace.DataTypes.Single(t => t.Name == "OperatingState");
        state.EncodingNodeId.Should().BeNull();
        state.EnumValuesNodeId.ToString().Should().Be("ns=2;s=OperatingState.EnumValues");
        state.Values.Should().Contain("Run", 8);
    }

    [Fact]
    public void Resolve_InitialValues_ShouldReachEachElementAndMember()
    {
        // Act
        var addressSpace = Resolve(PlantLayout);

        // Assert
        Find(addressSpace, "ns=2;s=Line.pump.pump[0].Speed").InitialValue.Value.GetDouble().Should().Be(1.5);
        Find(addressSpace, "ns=2;s=Line.pump.pump[1].Speed").InitialValue.Value.GetDouble().Should().Be(2.5);
        Find(addressSpace, "ns=2;s=Line.pump.pump[0].lastStart.YEAR").InitialValue.Value.GetInt32().Should().Be(2026);
        Find(addressSpace, "ns=2;s=Line.pump.pump[1].lastStart.YEAR").InitialValue.Should().BeNull();
        Find(addressSpace, "ns=2;s=Line.state").InitialValue.Value.GetString().Should().Be("Run");
    }

    [Fact]
    public void Resolve_OneInitialValueForAnArray_ShouldReachEveryElement()
    {
        // Arrange
        const string json = """
            { "namespaces": [ "urn:atc:sim:plant" ],
              "nodes": [ { "variable": "level", "nodeId": "ns=2;i=1001", "dataType": "Float",
                           "arrayOf": { "count": 2, "name": "level[{i}]" }, "initialValue": -999.9 } ] }
            """;

        // Act
        var addressSpace = Resolve(json);

        // Assert
        addressSpace.AllNodes().Skip(1).Select(n => $"{n.NodeId} {n.InitialValue.Value.GetRawText()}").Should().Equal(
            "ns=2;s=1001.level[0] -999.9",
            "ns=2;s=1001.level[1] -999.9");
    }

    [Fact]
    public void Resolve_S7StyleNodeIds_ShouldNameTheChildrenInsideTheQuotes()
    {
        // Arrange
        const string json = """
            { "namespaces": [ "urn:atc:sim:di", "urn:atc:sim:simatic", "urn:atc:sim:plc" ],
              "dataTypes": [ { "name": "Slot", "kind": "Structure", "nodeId": "ns=4;s=\"Root.Types.Slot\"",
                               "fields": [ { "name": "value", "type": "Float" } ] } ],
              "nodes": [ { "variable": "slot", "nodeId": "ns=4;s=\"Root.Objects.Plant.slot\"", "dataType": "Slot",
                           "arrayOf": { "count": 1, "name": "slot[{i}]" } } ] }
            """;

        // Act
        var addressSpace = Resolve(json);

        // Assert
        addressSpace.AllNodes().Select(n => n.NodeId.ToString()).Should().Equal(
            "ns=4;s=\"Root.Objects.Plant.slot\"",
            "ns=4;s=\"Root.Objects.Plant.slot.slot[0]\"",
            "ns=4;s=\"Root.Objects.Plant.slot.slot[0].value\"");
        addressSpace.DataTypes[0].EncodingNodeId.ToString().Should().Be("ns=4;s=\"Root.Types.Slot.DefaultBinary\"");
    }

    private static AddressSpace Resolve(string json)
        => LayoutFileResolver.Resolve(LayoutFileReader.Parse(json, "plant.layout.json"));

    private static AddressSpaceNode Find(
        AddressSpace addressSpace,
        string nodeId)
        => addressSpace.AllNodes().Single(n => n.NodeId.ToString() == nodeId);
}