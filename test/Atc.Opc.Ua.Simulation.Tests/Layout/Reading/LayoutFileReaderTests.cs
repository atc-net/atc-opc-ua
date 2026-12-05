namespace Atc.Opc.Ua.Simulation.Tests.Layout.Reading;

public sealed class LayoutFileReaderTests
{
    private const string ValidLayout = """
        {
          // Comments and trailing commas are allowed: layouts are written by hand.
          "namespaces": [ "urn:atc:sim:di", "urn:atc:sim:simatic", "urn:atc:sim:plc" ],
          "dataTypes": [
            { "name": "DTL", "kind": "Structure", "nodeId": "ns=4;s=\"Root.Types.DTL\"",
              "fields": [ { "name": "YEAR", "type": "UInt16" }, { "name": "MONTH", "type": "Byte" }, { "name": "DAY", "type": "Byte" } ] },
            { "name": "Clock", "kind": "Structure", "nodeId": "ns=4;s=\"Root.Types.Clock\"",
              "fields": [ { "name": "sunrise", "type": "DTL" }, { "name": "isDaytime", "type": "Boolean" } ] },
            { "name": "Slot", "kind": "Structure", "nodeId": "ns=4;s=\"Root.Types.Slot\"",
              "fields": [ { "name": "deviceId", "type": "String" }, { "name": "deviceValue", "type": "Float" } ] },
            { "name": "OperatingState", "kind": "Enum", "nodeId": "ns=3;s=OperatingState",
              "values": { "Stop": 4, "Run": 8 } },
          ],
          "nodes": [
            { "object": "Plant", "nodeId": "ns=4;s=\"Root.Objects.Plant\"", "children": [
              { "variable": "state", "nodeId": "ns=4;s=\"Root.Objects.Plant.state\"", "dataType": "OperatingState", "initialValue": "Run" },
              { "variable": "slot", "nodeId": "ns=4;s=\"Root.Objects.Plant.slot\"", "dataType": "Slot",
                "arrayOf": { "count": 3, "name": "slot[{i}]" }, "initialValue": { "deviceId": "", "deviceValue": -999.9 } },
              { "variable": "clock", "nodeId": "nsu=urn:atc:sim:plc;s=\"Root.Objects.Plant.clock\"", "dataType": "Clock",
                "initialValue": { "sunrise": { "YEAR": 2026, "MONTH": 11 }, "isDaytime": true } },
              { "variable": "speed", "nodeId": "ns=4;s=\"Root.Objects.Plant.speed\"", "dataType": "Double", "initialValue": 1.5, "children": [
                { "variable": "unit", "nodeId": "ns=4;s=\"Root.Objects.Plant.speed.unit\"", "dataType": "String", "initialValue": "m/s" },
              ] },
              { "object": "Line", "nodeId": "ns=4;s=\"Root.Objects.Plant.Line\"" },
            ] },
          ],
        }
        """;

    public static TheoryData<string, string> InvalidLayouts => new()
    {
        // The namespaces
        { Layout(namespaces: "[]"), "$.namespaces: at least one namespace is needed" },
        { Layout(namespaces: """[ "urn:a", "urn:a" ]"""), "$.namespaces[1]: 'urn:a' is already at $.namespaces[0]." },
        { Layout(namespaces: """[ "http://opcfoundation.org/UA/", "urn:a" ]"""), "$.namespaces[0]: 'http://opcfoundation.org/UA/' is OPC UA's own namespace (ns=0); list only the layout's own." },

        // The JSON itself
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=Plant", "datatype": "Float" } ]"""), "'datatype' could not be mapped" },
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=Plant", "nodeId": "ns=2;s=Other" } ]"""), "Duplicate" },
        { "{ \"namespaces\": [ \"urn:a\" ", "(line 1)" },

        // The kind of node, and the tree
        { Layout("""[ { "object": "Plant", "variable": "Plant", "nodeId": "ns=2;s=Plant", "dataType": "Float" } ]"""), "$.nodes[0]: has both 'object' and 'variable'" },
        { Layout("""[ { "nodeId": "ns=2;s=Plant" } ]"""), "$.nodes[0]: needs 'object' or 'variable', with the node's name." },
        { Layout("""[ { "object": " ", "nodeId": "ns=2;s=Plant" } ]"""), "$.nodes[0]: the name is empty." },
        { Layout("""[ { "variable": "speed", "nodeId": "ns=2;s=Speed", "dataType": "Float", "children": [ { "object": "Motor", "nodeId": "ns=2;s=Motor" } ] } ]"""), "$.nodes[0].children[0]: object 'Motor' can't be a child of variable 'speed'; only variables can." },
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=A" }, { "object": "Plant", "nodeId": "ns=2;s=B" } ]"""), "$.nodes[1]: 'Plant' is already the name of $.nodes[0]; siblings need different names." },

        // Objects and variables
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=Plant", "dataType": "Float" } ]"""), "$.nodes[0].dataType: object 'Plant' can't have a dataType" },
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=Plant", "initialValue": 1 } ]"""), "$.nodes[0].initialValue: object 'Plant' can't have a value" },
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=Plant", "arrayOf": { "count": 2, "name": "p[{i}]" } } ]"""), "$.nodes[0].arrayOf: object 'Plant' can't be an array" },
        { Layout("""[ { "variable": "speed", "nodeId": "ns=2;s=Speed" } ]"""), "$.nodes[0].dataType: variable 'speed' needs a dataType" },
        { Layout("""[ { "variable": "speed", "nodeId": "ns=2;s=Speed", "dataType": "Floatt" } ]"""), "$.nodes[0].dataType: 'Floatt' is neither a built-in type" },
        { Layout("""[ { "variable": "time", "nodeId": "ns=2;s=Time", "dataType": "Pair", "children": [ { "variable": "extra", "nodeId": "ns=2;s=Extra", "dataType": "Float" } ] } ]""", PairType), "$.nodes[0].children: 'time' is a Pair; its members come from the type's fields." },

        // Writable
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=Plant", "writable": true } ]"""), "$.nodes[0].writable: object 'Plant' can't be writable; only a variable can." },
        { Layout("""[ { "variable": "time", "nodeId": "ns=2;s=Time", "dataType": "Pair", "writable": true } ]""", PairType), "$.nodes[0].writable: variable 'time' can't be writable yet; only a single value of a built-in type or an enum can." },
        { Layout("""[ { "variable": "slot", "nodeId": "ns=2;s=Slot", "dataType": "Float", "arrayOf": { "count": 2, "name": "slot[{i}]" }, "writable": true } ]"""), "$.nodes[0].writable: variable 'slot' can't be writable yet; only a single value of a built-in type or an enum can." },

        // Arrays
        { Layout("""[ { "variable": "slot", "nodeId": "ns=2;s=Slot", "dataType": "Float", "arrayOf": { "count": 2, "name": "slot" } } ]"""), "$.nodes[0].arrayOf.name: 'slot' needs {i} for the index, e.g. \"slot[{i}]\"." },
        { Layout("""[ { "variable": "slot", "nodeId": "ns=2;s=Slot", "dataType": "Float", "arrayOf": { "count": 0, "name": "slot[{i}]" } } ]"""), "$.nodes[0].arrayOf.count: must be 1 or more, not 0." },
        { Layout("""[ { "variable": "slot", "nodeId": "ns=2;i=1001", "dataType": "Float", "arrayOf": { "count": 2, "name": "slot[{i}]" } }, { "variable": "other", "nodeId": "ns=2;s=1001.slot[1]", "dataType": "Float" } ]"""), "$.nodes[1].nodeId: 'ns=2;s=1001.slot[1]' is already used by $.nodes[0] (element slot[1])." },
        { Layout("""[ { "variable": "slot", "nodeId": "ns=2;s=Slot", "dataType": "Float", "arrayOf": { "count": 2, "name": "slot[{i}]" }, "children": [ { "variable": "x", "nodeId": "ns=2;s=X", "dataType": "Float" } ] } ]"""), "$.nodes[0].children: 'slot' is an array; its elements come from arrayOf." },

        // Values at start
        { Layout("""[ { "variable": "speed", "nodeId": "ns=2;s=Speed", "dataType": "Float", "initialValue": "fast" } ]"""), "$.nodes[0].initialValue: \"fast\" isn't a valid Float" },
        { Layout("""[ { "variable": "level", "nodeId": "ns=2;s=Level", "dataType": "Byte", "initialValue": 300 } ]"""), "$.nodes[0].initialValue: 300 isn't a valid Byte" },
        { Layout("""[ { "variable": "slot", "nodeId": "ns=2;s=Slot", "dataType": "Float", "arrayOf": { "count": 3, "name": "slot[{i}]" }, "initialValue": [ 1, 2 ] } ]"""), "$.nodes[0].initialValue: has 2 values, but 'slot' has 3 elements" },
        { Layout("""[ { "variable": "slot", "nodeId": "ns=2;s=Slot", "dataType": "Float", "arrayOf": { "count": 2, "name": "slot[{i}]" }, "initialValue": [ 1, "x" ] } ]"""), "$.nodes[0].initialValue[1]: \"x\" isn't a valid Float" },
        { Layout("""[ { "variable": "state", "nodeId": "ns=2;s=State", "dataType": "State", "initialValue": "Running" } ]""", StateType), "$.nodes[0].initialValue: \"Running\" isn't a value of 'State'; use one of \"Stop\" (4), \"Run\" (8)." },
        { Layout("""[ { "variable": "time", "nodeId": "ns=2;s=Time", "dataType": "Pair", "initialValue": { "C": 1 } } ]""", PairType), "$.nodes[0].initialValue.C: isn't a field of 'Pair'; its fields are A, B." },
        { Layout("""[ { "variable": "time", "nodeId": "ns=2;s=Time", "dataType": "Pair", "initialValue": { "A": "x" } } ]""", PairType), "$.nodes[0].initialValue.A: \"x\" isn't a valid Int32" },

        // NodeIds
        { Layout("""[ { "object": "Plant" } ]"""), "$.nodes[0].nodeId: is missing." },
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;x=Plant" } ]"""), "$.nodes[0].nodeId: 'ns=2;x=Plant' isn't a valid NodeId" },
        { Layout("""[ { "object": "Plant", "nodeId": "ns=3;s=Plant" } ]"""), "$.nodes[0].nodeId: 'ns=3;s=Plant' is in ns=3, but the layout's namespaces are ns=2 to ns=2." },
        { Layout("""[ { "object": "Plant", "nodeId": "nsu=urn:atc:sim:other;s=Plant" } ]"""), "$.nodes[0].nodeId: 'nsu=urn:atc:sim:other;s=Plant' names namespace 'urn:atc:sim:other', which isn't in namespaces." },
        { Layout("""[ { "object": "A", "nodeId": "ns=2;s=Plant" }, { "object": "B", "nodeId": "nsu=urn:atc:sim:test;s=Plant" } ]"""), "$.nodes[1].nodeId: 'nsu=urn:atc:sim:test;s=Plant' is already used by $.nodes[0]." },
        { Layout("""[ { "variable": "slot", "nodeId": "ns=2;s=Slot", "dataType": "Float", "arrayOf": { "count": 2, "name": "slot[{i}]" } }, { "variable": "other", "nodeId": "ns=2;s=Slot.slot[1]", "dataType": "Float" } ]"""), "$.nodes[1].nodeId: 'ns=2;s=Slot.slot[1]' is already used by $.nodes[0] (element slot[1])." },

        // Data types
        { Layout(dataTypes: """[ { "name": "Float", "kind": "Enum", "nodeId": "ns=2;s=Float", "values": { "A": 1 } } ]"""), "$.dataTypes[0].name: 'Float' is a built-in type" },
        { Layout(dataTypes: """[ { "name": "A", "kind": "Enum", "nodeId": "ns=2;s=A", "values": { "X": 1 } }, { "name": "A", "kind": "Enum", "nodeId": "ns=2;s=B", "values": { "X": 1 } } ]"""), "$.dataTypes[1].name: 'A' is already declared at $.dataTypes[0]." },
        { Layout(dataTypes: """[ { "name": "A", "nodeId": "ns=2;s=A" } ]"""), "$.dataTypes[0].kind: is missing; use \"Structure\" or \"Enum\"." },
        { Layout(dataTypes: """[ { "name": "A", "kind": "Union", "nodeId": "ns=2;s=A" } ]"""), "$.dataTypes[0].kind" },
        { Layout(dataTypes: """[ { "name": "A", "kind": "Structure", "nodeId": "ns=2;s=A" } ]"""), "$.dataTypes[0].fields: a structure needs at least one field." },
        { Layout(dataTypes: """[ { "name": "A", "kind": "Enum", "nodeId": "ns=2;s=A" } ]"""), "$.dataTypes[0].values: an enum needs at least one value" },
        { Layout(dataTypes: """[ { "name": "A", "kind": "Enum", "nodeId": "ns=2;s=A", "values": { "Stop": 4, "Halt": 4 } } ]"""), "$.dataTypes[0].values: 'Stop' and 'Halt' have the same value 4." },
        { Layout(dataTypes: """[ { "name": "A", "kind": "Structure", "nodeId": "ns=2;s=A", "fields": [ { "name": "x", "type": "Real" } ] } ]"""), "$.dataTypes[0].fields[0].type: 'Real' is neither a built-in type" },
        { Layout(dataTypes: """[ { "name": "A", "kind": "Structure", "nodeId": "ns=2;s=A", "fields": [ { "name": "x", "type": "Float" }, { "name": "x", "type": "Float" } ] } ]"""), "$.dataTypes[0].fields[1].name: 'x' is already the name of $.dataTypes[0].fields[0]." },
        { Layout(dataTypes: """[ { "name": "A", "kind": "Structure", "nodeId": "ns=2;s=A", "fields": [ { "name": "b", "type": "B" } ] }, { "name": "B", "kind": "Structure", "nodeId": "ns=2;s=B", "fields": [ { "name": "a", "type": "A" } ] } ]"""), "$.dataTypes[0]: structure 'A' contains itself: A → B → A." },
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=A" } ]""", """[ { "name": "A", "kind": "Enum", "nodeId": "ns=2;s=A", "values": { "X": 1 } } ]"""), "$.nodes[0].nodeId: 'ns=2;s=A' is already used by $.dataTypes[0]." },
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=Pair.DefaultBinary" } ]""", """[ { "name": "Pair", "kind": "Structure", "nodeId": "ns=2;s=Pair", "fields": [ { "name": "A", "type": "Int32" } ] } ]"""), "$.nodes[0].nodeId: 'ns=2;s=Pair.DefaultBinary' is already used by $.dataTypes[0] (its encoding)." },
        { Layout("""[ { "object": "Plant", "nodeId": "ns=2;s=State.EnumValues" } ]""", """[ { "name": "State", "kind": "Enum", "nodeId": "ns=2;s=State", "values": { "Run": 8 } } ]"""), "$.nodes[0].nodeId: 'ns=2;s=State.EnumValues' is already used by $.dataTypes[0] (its EnumValues)." },
    };

    private const string PairType = """[ { "name": "Pair", "kind": "Structure", "nodeId": "ns=2;s=Pair", "fields": [ { "name": "A", "type": "Int32" }, { "name": "B", "type": "Int32" } ] } ]""";

    private const string StateType = """[ { "name": "State", "kind": "Enum", "nodeId": "ns=2;s=StateType", "values": { "Stop": 4, "Run": 8 } } ]""";

    [Fact]
    public void Parse_ValidLayout_ShouldReadItsNamespacesDataTypesAndNodes()
    {
        // Act
        var layout = LayoutFileReader.Parse(ValidLayout, "plant.layout.json");

        // Assert
        layout.Namespaces.Should().Equal("urn:atc:sim:di", "urn:atc:sim:simatic", "urn:atc:sim:plc");
        layout.DataTypes.Select(t => (t.Name, t.Kind)).Should().Equal(
            ("DTL", LayoutDataTypeKind.Structure),
            ("Clock", LayoutDataTypeKind.Structure),
            ("Slot", LayoutDataTypeKind.Structure),
            ("OperatingState", LayoutDataTypeKind.Enum));
        layout.DataTypes[3].Values.Should().Equal(new Dictionary<string, int>(StringComparer.Ordinal) { ["Stop"] = 4, ["Run"] = 8 });

        var plant = layout.Nodes.Should().ContainSingle().Subject;
        plant.Object.Should().Be("Plant");
        plant.Children.Select(c => c.Name).Should().Equal("state", "slot", "clock", "speed", "Line");
        plant.Children[1].ArrayOf.Should().Be(new LayoutArray { Count = 3, Name = "slot[{i}]" });
        plant.Children[3].Children.Should().ContainSingle().Which.Variable.Should().Be("unit");
        plant.Children[4].IsVariable.Should().BeFalse();
    }

    [Fact]
    public void Parse_ReadmeLayoutExample_ShouldBeValid()
    {
        // Arrange
        var json = ReadReadmeLayoutExample();

        // Act
        var layout = LayoutFileReader.Parse(json, "README.md");

        // Assert
        layout.Nodes.Should().ContainSingle().Which.Children.Select(c => c.Name).Should().Equal("state", "temperature", "pump");
    }

    [Theory]
    [MemberData(nameof(InvalidLayouts))]
    public void Parse_InvalidLayout_ShouldNameThePlaceAndTheProblem(
        string json,
        string expected)
        => FluentActions
            .Invoking(() => LayoutFileReader.Parse(json, "plant.layout.json"))
            .Should().Throw<SimulationFileException>()
            .Which.Message.Should().StartWith("plant.layout.json isn't a valid layout:").And.Contain(expected);

    [Fact]
    public void Parse_SeveralProblems_ShouldListEveryOne()
    {
        // Arrange
        var json = Layout("""[ { "object": "Plant", "nodeId": "ns=9;s=Plant", "dataType": "Float" } ]""");

        // Act
        var act = () => LayoutFileReader.Parse(json, "plant.layout.json");

        // Assert
        var exception = act.Should().Throw<SimulationFileException>().Which;
        exception.FileName.Should().Be("plant.layout.json");
        exception.Errors.Select(e => e.JsonPath).Should().Equal("$.nodes[0].nodeId", "$.nodes[0].dataType");
        exception.Errors[0].Message.Should().Be("'ns=9;s=Plant' is in ns=9, but the layout's namespaces are ns=2 to ns=2");
        exception.Message.Should().Contain("$.nodes[0].dataType: object 'Plant' can't have a dataType");
    }

    [Fact]
    public void Parse_NotValidJson_ShouldGiveTheLine()
    {
        // Arrange
        const string json = "{\n  \"namespaces\": [ \"urn:atc:sim:test\" ],\n  \"nodes\": [ { \"object\": } ]\n}";

        // Act
        var act = () => LayoutFileReader.Parse(json, "plant.layout.json");

        // Assert
        act.Should().Throw<SimulationFileException>().Which.Errors.Should().ContainSingle().Which.Line.Should().Be(3);
    }

    [Fact]
    public void Parse_ArrayOfStructuresWithANumericNodeId_ShouldBeValid()
    {
        // Arrange
        var json = Layout(
            """[ { "variable": "pump", "nodeId": "ns=2;i=1001", "dataType": "Pair", "arrayOf": { "count": 2, "name": "pump[{i}]" } } ]""",
            PairType);

        // Act
        var layout = LayoutFileReader.Parse(json, "plant.layout.json");

        // Assert
        layout.Nodes.Should().ContainSingle().Which.ArrayOf.Should().Be(new LayoutArray { Count = 2, Name = "pump[{i}]" });
    }

    [Fact]
    public void Read_InvalidFile_ShouldNameTheFile()
    {
        // Arrange
        var path = Path.Combine(Path.GetTempPath(), $"atc-sim-{Guid.NewGuid():N}.layout.json");
        File.WriteAllText(path, Layout(namespaces: "[]"));

        try
        {
            // Act
            var act = () => LayoutFileReader.Read(path);

            // Assert
            act.Should().Throw<SimulationFileException>().WithMessage($"{Path.GetFileName(path)} isn't a valid layout:*");
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// The README's layout example, the first JSON block under "The layout file", so it stays valid.
    /// </summary>
    private static string ReadReadmeLayoutExample()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "README.md")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException("The README wasn't found above the test's folder.");
        }

        var readme = File.ReadAllText(Path.Combine(directory.FullName, "README.md"));
        var section = readme.IndexOf("## The layout file", StringComparison.Ordinal);
        var start = readme.IndexOf("```jsonc", section, StringComparison.Ordinal) + "```jsonc".Length;
        var end = readme.IndexOf("```", start, StringComparison.Ordinal);
        return readme[start..end];
    }

    private static string Layout(
        string nodes = "[]",
        string dataTypes = "[]",
        string namespaces = """[ "urn:atc:sim:test" ]""")
        => $$"""{ "namespaces": {{namespaces}}, "dataTypes": {{dataTypes}}, "nodes": {{nodes}} }""";
}