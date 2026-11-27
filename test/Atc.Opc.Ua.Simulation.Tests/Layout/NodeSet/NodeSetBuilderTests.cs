using UADataType = Opc.Ua.Export.UADataType;
using UANode = Opc.Ua.Export.UANode;
using UANodeSet = Opc.Ua.Export.UANodeSet;
using UAObject = Opc.Ua.Export.UAObject;
using UAVariable = Opc.Ua.Export.UAVariable;

namespace Atc.Opc.Ua.Simulation.Tests.Layout.NodeSet;

public sealed class NodeSetBuilderTests
{
    private const string PlantLayout = """
        {
          "namespaces": [ "urn:atc:sim:plant" ],
          "dataTypes": [
            { "name": "DTL", "kind": "Structure", "nodeId": "ns=2;s=DtlType",
              "fields": [ { "name": "YEAR", "type": "UInt16" }, { "name": "MONTH", "type": "Byte" } ] },
            { "name": "Motor", "kind": "Structure", "nodeId": "ns=2;s=MotorType",
              "fields": [ { "name": "Speed", "type": "Float" }, { "name": "Name", "type": "String" },
                          { "name": "lastStart", "type": "DTL" }, { "name": "state", "type": "OperatingState" } ] },
            { "name": "OperatingState", "kind": "Enum", "nodeId": "ns=2;s=OperatingState", "values": { "Stop": 4, "Run": 8 } }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "state", "nodeId": "ns=2;s=Line.state", "dataType": "OperatingState", "initialValue": "Run" },
              { "variable": "pump", "nodeId": "ns=2;s=Line.pump", "dataType": "Motor",
                "arrayOf": { "count": 2, "name": "pump[{i}]" }, "initialValue": { "Speed": 1.5 } }
            ] }
          ]
        }
        """;

    private static readonly ITelemetryContext Telemetry = DefaultTelemetry.Create(_ => { });

    [Fact]
    public void Build_Structure_ShouldHaveItsFieldsAndEncoding()
    {
        // Act
        var nodeSet = BuildAndRead(PlantLayout);

        // Assert
        var motor = Find<UADataType>(nodeSet, "ns=1;s=MotorType");
        motor.BrowseName.Should().Be("1:Motor");
        ReferencesOf(motor).Should().BeEquivalentTo(
            $"{ReferenceTypeIds.HasEncoding} ns=1;s=MotorType.DefaultBinary",
            $"inverse {ReferenceTypeIds.HasSubtype} {DataTypeIds.Structure}");

        motor.Definition.Field.Select(f => $"{f.Name} {f.DataType}").Should().Equal(
            $"Speed {DataTypeIds.Float}",
            $"Name {DataTypeIds.String}",
            "lastStart ns=1;s=DtlType",
            "state ns=1;s=OperatingState");

        var encoding = Find<UAObject>(nodeSet, "ns=1;s=MotorType.DefaultBinary");
        encoding.BrowseName.Should().Be(BrowseNames.DefaultBinary);
        ReferencesOf(encoding).Should().Equal($"{ReferenceTypeIds.HasTypeDefinition} {ObjectTypeIds.DataTypeEncodingType}");
    }

    [Fact]
    public void Build_Enumeration_ShouldHaveItsValuesAndEnumValuesProperty()
    {
        // Act
        var nodeSet = BuildAndRead(PlantLayout);

        // Assert
        var state = Find<UADataType>(nodeSet, "ns=1;s=OperatingState");
        ReferencesOf(state).Should().BeEquivalentTo(
            $"{ReferenceTypeIds.HasProperty} ns=1;s=OperatingState.EnumValues",
            $"inverse {ReferenceTypeIds.HasSubtype} {DataTypeIds.Enumeration}");

        state.Definition.Field.Select(f => $"{f.Name} {f.Value}").Should().Equal("Stop 4", "Run 8");

        var enumValues = Find<UAVariable>(nodeSet, "ns=1;s=OperatingState.EnumValues");
        enumValues.BrowseName.Should().Be(BrowseNames.EnumValues);
        enumValues.DataType.Should().Be(DataTypeIds.EnumValueType.ToString());
        enumValues.ValueRank.Should().Be(ValueRanks.OneDimension);
        ReferencesOf(enumValues).Should().BeEquivalentTo(
            $"inverse {ReferenceTypeIds.HasProperty} ns=1;s=OperatingState",
            $"{ReferenceTypeIds.HasTypeDefinition} {VariableTypeIds.PropertyType}");

        enumValues.Value.InnerText.Should().Contain("Stop").And.Contain("Run");
    }

    [Fact]
    public void Build_ObjectsAndVariables_ShouldEachHangUnderTheirParent()
    {
        // Act
        var nodeSet = BuildAndRead(PlantLayout);

        // Assert
        ReferencesOf(Find<UAObject>(nodeSet, "ns=1;s=Line")).Should().BeEquivalentTo(
            $"inverse {ReferenceTypeIds.Organizes} {ObjectIds.ObjectsFolder}",
            $"{ReferenceTypeIds.HasTypeDefinition} {ObjectTypeIds.BaseObjectType}");

        ReferencesOf(Find<UAVariable>(nodeSet, "ns=1;s=Line.pump.pump[1].lastStart.YEAR")).Should().BeEquivalentTo(
            $"inverse {ReferenceTypeIds.HasComponent} ns=1;s=Line.pump.pump[1].lastStart",
            $"{ReferenceTypeIds.HasTypeDefinition} {VariableTypeIds.BaseDataVariableType}");
    }

    [Fact]
    public void Build_Variables_ShouldHaveTheirTypesAndArrayLengths()
    {
        // Act
        var nodeSet = BuildAndRead(PlantLayout);

        // Assert
        nodeSet.Items.OfType<UAVariable>()
            .Where(v => v.NodeId.StartsWith("ns=1;s=Line", StringComparison.Ordinal))
            .Select(v => $"{v.NodeId} {v.DataType} {v.ValueRank} {v.ArrayDimensions}".TrimEnd())
            .Should().Equal(
                "ns=1;s=Line.state ns=1;s=OperatingState -1",
                "ns=1;s=Line.pump ns=1;s=MotorType 1 2",
                "ns=1;s=Line.pump.pump[0] ns=1;s=MotorType -1",
                $"ns=1;s=Line.pump.pump[0].Speed {DataTypeIds.Float} -1",
                $"ns=1;s=Line.pump.pump[0].Name {DataTypeIds.String} -1",
                "ns=1;s=Line.pump.pump[0].lastStart ns=1;s=DtlType -1",
                $"ns=1;s=Line.pump.pump[0].lastStart.YEAR {DataTypeIds.UInt16} -1",
                $"ns=1;s=Line.pump.pump[0].lastStart.MONTH {DataTypeIds.Byte} -1",
                "ns=1;s=Line.pump.pump[0].state ns=1;s=OperatingState -1",
                "ns=1;s=Line.pump.pump[1] ns=1;s=MotorType -1",
                $"ns=1;s=Line.pump.pump[1].Speed {DataTypeIds.Float} -1",
                $"ns=1;s=Line.pump.pump[1].Name {DataTypeIds.String} -1",
                "ns=1;s=Line.pump.pump[1].lastStart ns=1;s=DtlType -1",
                $"ns=1;s=Line.pump.pump[1].lastStart.YEAR {DataTypeIds.UInt16} -1",
                $"ns=1;s=Line.pump.pump[1].lastStart.MONTH {DataTypeIds.Byte} -1",
                "ns=1;s=Line.pump.pump[1].state ns=1;s=OperatingState -1");
    }

    [Fact]
    public void Build_Variables_ShouldBeReadOnlyAndWithoutValues()
    {
        // Act
        var nodeSet = BuildAndRead(PlantLayout);

        // Assert
        var variables = nodeSet.Items.OfType<UAVariable>().Where(v => v.BrowseName != BrowseNames.EnumValues).ToList();
        variables.Should().NotBeEmpty();
        variables.Should().AllSatisfy(v =>
        {
            v.Value.Should().BeNull();
            v.AccessLevel.Should().Be(AccessLevels.CurrentRead);
        });
    }

    [Fact]
    public void Build_SeveralNamespaces_ShouldNumberThemFromOneInTheNodeSet()
    {
        // Arrange
        const string json = """
            { "namespaces": [ "urn:atc:sim:di", "urn:atc:sim:simatic", "urn:atc:sim:plc" ],
              "dataTypes": [ { "name": "Slot", "kind": "Structure", "nodeId": "ns=4;s=\"Root.Types.Slot\"",
                               "fields": [ { "name": "value", "type": "Float" } ] } ],
              "nodes": [ { "variable": "slot", "nodeId": "ns=4;s=\"Root.Objects.Plant.slot\"", "dataType": "Slot" } ] }
            """;

        // Act
        var nodeSet = BuildAndRead(json);

        // Assert
        nodeSet.NamespaceUris.Should().Equal("urn:atc:sim:di", "urn:atc:sim:simatic", "urn:atc:sim:plc");
        nodeSet.Models.Select(m => m.ModelUri).Should().Equal(nodeSet.NamespaceUris);
        var slot = Find<UAVariable>(nodeSet, "ns=3;s=\"Root.Objects.Plant.slot\"");
        slot.BrowseName.Should().Be("3:slot");
        slot.DataType.Should().Be("ns=3;s=\"Root.Types.Slot\"");
        Find<UAVariable>(nodeSet, "ns=3;s=\"Root.Objects.Plant.slot.value\"").Should().NotBeNull();
    }

    [Fact]
    public void Build_NodeSet_ShouldLoadBackWithTheLayoutsNodeIds()
    {
        // Arrange
        const string json = """
            { "namespaces": [ "urn:atc:sim:di", "urn:atc:sim:simatic", "urn:atc:sim:plc" ],
              "nodes": [ { "object": "Plant", "nodeId": "nsu=urn:atc:sim:plc;s=\"Root.Objects.Plant\"", "children": [
                { "variable": "level", "nodeId": "ns=4;s=\"Root.Objects.Plant.level\"", "dataType": "Float",
                  "arrayOf": { "count": 2, "name": "level[{i}]" } } ] } ] }
            """;

        var nodeSet = BuildAndRead(json);
        var namespaceUris = new NamespaceTable();
        namespaceUris.Append("urn:atc:sim:server");
        namespaceUris.Append("urn:atc:sim:di");
        namespaceUris.Append("urn:atc:sim:simatic");
        namespaceUris.Append("urn:atc:sim:plc");

        var context = new SystemContext(Telemetry) { NamespaceUris = namespaceUris };
        var nodes = new NodeStateCollection();

        // Act
        nodeSet.Import(context, nodes);

        // Assert
        nodes.Select(n => n.NodeId.ToString()).Should().Equal(
            "ns=4;s=\"Root.Objects.Plant\"",
            "ns=4;s=\"Root.Objects.Plant.level\"",
            "ns=4;s=\"Root.Objects.Plant.level.level[0]\"",
            "ns=4;s=\"Root.Objects.Plant.level.level[1]\"");
    }

    private static UANodeSet BuildAndRead(string json)
    {
        var addressSpace = LayoutFileResolver.Resolve(LayoutFileReader.Parse(json, "plant.layout.json"));
        var nodeSet = NodeSetBuilder.Build(addressSpace, Telemetry);

        using var xml = new MemoryStream();
        nodeSet.Write(xml);

        using var written = new MemoryStream(xml.ToArray());
        return UANodeSet.Read(written);
    }

    private static T Find<T>(
        UANodeSet nodeSet,
        string nodeId)
        where T : UANode
        => nodeSet.Items.OfType<T>().Single(n => n.NodeId == nodeId);

    private static IEnumerable<string> ReferencesOf(UANode node)
        => node.References.Select(r => r.IsForward
            ? $"{r.ReferenceType} {r.Value}"
            : $"inverse {r.ReferenceType} {r.Value}");
}