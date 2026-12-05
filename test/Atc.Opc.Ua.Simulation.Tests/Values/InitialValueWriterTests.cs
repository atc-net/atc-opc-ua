namespace Atc.Opc.Ua.Simulation.Tests.Values;

public sealed class InitialValueWriterTests
{
    /// <summary>
    /// A number, an enumeration, a structure with a nested DTL, and arrays of structures, Floats and the enumeration.
    /// </summary>
    private const string PlantLayout = """
        {
          "namespaces": [ "urn:atc:sim:plant" ],
          "dataTypes": [
            { "name": "DTL", "kind": "Structure", "nodeId": "ns=2;s=DtlType",
              "fields": [ { "name": "YEAR", "type": "UInt16" }, { "name": "MONTH", "type": "Byte" }, { "name": "DAY", "type": "Byte" },
                          { "name": "WEEKDAY", "type": "Byte" }, { "name": "HOUR", "type": "Byte" }, { "name": "MINUTE", "type": "Byte" },
                          { "name": "SECOND", "type": "Byte" }, { "name": "NANOSECOND", "type": "UInt32" } ] },
            { "name": "Mode", "kind": "Enum", "nodeId": "ns=2;s=ModeType", "values": { "Stop": 4, "Run": 8 } },
            { "name": "Slot", "kind": "Structure", "nodeId": "ns=2;s=SlotType",
              "fields": [ { "name": "deviceId", "type": "String" }, { "name": "deviceValue", "type": "Float" },
                          { "name": "mode", "type": "Mode" }, { "name": "lastSeen", "type": "DTL" } ] }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "count", "nodeId": "ns=2;s=Line.count", "dataType": "Int32", "initialValue": 7 },
              { "variable": "mode", "nodeId": "ns=2;s=Line.mode", "dataType": "Mode", "initialValue": "Run" },
              { "variable": "slot", "nodeId": "ns=2;s=Line.slot", "dataType": "Slot",
                "initialValue": { "deviceId": "pump-1", "deviceValue": 21.5, "mode": "Run",
                                  "lastSeen": { "YEAR": 2026, "MONTH": 11, "DAY": 30 } } },
              { "variable": "slots", "nodeId": "ns=2;s=Line.slots", "dataType": "Slot",
                "arrayOf": { "count": 2, "name": "slots[{i}]" },
                "initialValue": [ { "deviceId": "pump-1" }, { "deviceId": "pump-2" } ] },
              { "variable": "levels", "nodeId": "ns=2;s=Line.levels", "dataType": "Float",
                "arrayOf": { "count": 2, "name": "levels[{i}]" }, "initialValue": [ 1.5, 2.5 ] },
              { "variable": "modes", "nodeId": "ns=2;s=Line.modes", "dataType": "Mode",
                "arrayOf": { "count": 2, "name": "modes[{i}]" }, "initialValue": [ "Stop", "Run" ] }
            ] }
          ]
        }
        """;

    private static readonly DateTimeUtc StartTime = new(2026, 11, 30, 8, 0, 0);

    private static readonly ITelemetryContext Telemetry = DefaultTelemetry.Create(_ => { });

    [Fact]
    public void Write_NumberAndEnumeration_ShouldBeTheirLayoutValues()
    {
        // Act
        var variables = WriteInitialValues(Resolve());

        // Assert
        variables["ns=2;s=Line.count"].Value.Should().Be(new Variant(7));
        variables["ns=2;s=Line.mode"].Value.Should().Be(new Variant(8));
    }

    [Fact]
    public void Write_EveryVariable_ShouldHaveTheStartTimeAsSourceTimestampAndBeGood()
    {
        // Act
        var variables = WriteInitialValues(Resolve());

        // Assert
        variables.Values.Should().AllSatisfy(variable =>
        {
            variable.Timestamp.Should().Be(StartTime);
            variable.StatusCode.Should().Be(StatusCodes.Good);
        });
    }

    [Fact]
    public void Write_Structure_ShouldBePackedFromItsMembersLayoutValues()
    {
        // Arrange
        var addressSpace = Resolve();
        var slot = FindNode(addressSpace, "ns=2;s=Line.slot");
        var expected = StructureEncoder.Encode(slot, LayoutValue, ServiceMessageContext.CreateEmpty(Telemetry));

        // Act
        var variables = WriteInitialValues(addressSpace);

        // Assert
        variables["ns=2;s=Line.slot"].Value.Should().Be(new Variant(expected));
        variables["ns=2;s=Line.slot.deviceId"].Value.Should().Be(new Variant("pump-1"));
    }

    [Fact]
    public void Write_NestedStructureMember_ShouldBePackedAsItsOwnStructure()
    {
        // Act
        var variables = WriteInitialValues(Resolve());

        // Assert
        var lastSeen = variables["ns=2;s=Line.slot.lastSeen"].Value.GetExtensionObject();
        lastSeen.TypeId.Should().Be(new ExpandedNodeId(new NodeId("DtlType.DefaultBinary", 2)));
    }

    [Fact]
    public void Write_ArrayOfStructures_ShouldBeItsElementsPackedValues()
    {
        // Act
        var variables = WriteInitialValues(Resolve());

        // Assert
        var first = variables["ns=2;s=Line.slots.slots[0]"].Value.GetExtensionObject();
        var second = variables["ns=2;s=Line.slots.slots[1]"].Value.GetExtensionObject();
        first.Should().NotBe(second);
        variables["ns=2;s=Line.slots"].Value.Should().Be(new Variant(new[] { first, second }.ToArrayOf()));
    }

    [Fact]
    public void Write_ArrayOfFloats_ShouldBeAFloatArray()
    {
        // Act
        var variables = WriteInitialValues(Resolve());

        // Assert
        variables["ns=2;s=Line.levels.levels[1]"].Value.Should().Be(new Variant(2.5f));
        variables["ns=2;s=Line.levels"].Value.Should().Be(new Variant(new[] { 1.5f, 2.5f }.ToArrayOf()));
    }

    [Fact]
    public void Write_ArrayOfAnEnumeration_ShouldBeAnInt32ArrayOfTheirNumbers()
        => WriteInitialValues(Resolve())["ns=2;s=Line.modes"].Value
            .Should().Be(new Variant(new[] { 4, 8 }.ToArrayOf()));

    private static Variant LayoutValue(AddressSpaceNode member)
        => LayoutValueConverter.Convert(member.DataType, member.InitialValue);

    private static AddressSpace Resolve()
        => LayoutFileResolver.Resolve(LayoutFileReader.Parse(PlantLayout, "plant.layout.json"));

    private static AddressSpaceNode FindNode(
        AddressSpace addressSpace,
        string nodeId)
        => addressSpace.AllNodes().Single(node => node.NodeId.ToString() == nodeId);

    /// <summary>
    /// Writes the initial values into a node for each variable, as the server's nodes, by NodeId, e.g.
    /// <c>ns=2;s=Line.count</c>.
    /// </summary>
    private static Dictionary<string, BaseVariableState> WriteInitialValues(
        AddressSpace addressSpace)
    {
        var variables = addressSpace.AllNodes()
            .Where(node => node.Kind == AddressSpaceNodeKind.Variable)
            .ToDictionary(
                node => node.NodeId.ToString(),
                BaseVariableState (node) => new BaseDataVariableState(parent: null) { NodeId = node.NodeId },
                StringComparer.Ordinal);

        InitialValueWriter.Write(addressSpace, nodeId => variables[nodeId.ToString()], new SystemContext(Telemetry), StartTime);

        return variables;
    }
}