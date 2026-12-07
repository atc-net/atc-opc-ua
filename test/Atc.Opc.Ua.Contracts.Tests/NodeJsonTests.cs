namespace Atc.Opc.Ua.Contracts.Tests;

public sealed class NodeJsonTests
{
    [Fact]
    public void Serialize_ObjectWithAVariable_ShouldMarkEachNodesKindAndWriteChildrenLast()
    {
        // Arrange
        var line = new NodeObject
        {
            ParentNodeId = "i=85",
            NodeId = "ns=2;s=Line",
            NodeIdentifier = "Line",
            DisplayName = "Line",
            NodeVariables =
            {
                new NodeVariable
                {
                    ParentNodeId = "ns=2;s=Line",
                    NodeId = "ns=2;s=Line.count",
                    NodeIdentifier = "Line.count",
                    DisplayName = "count",
                    SampleValue = "42",
                },
            },
        };

        // Act
        var json = JsonSerializer.Serialize<NodeBase>(line);

        // Assert
        json.Should().Be(
            """{"$type":"object","ParentNodeId":"i=85","NodeId":"ns=2;s=Line","NodeIdentifier":"Line","NodeClass":"Object","DisplayName":"Line","NodeObjects":[],"NodeVariables":[{"$type":"variable","ParentNodeId":"ns=2;s=Line","NodeId":"ns=2;s=Line.count","NodeIdentifier":"Line.count","NodeClass":"Variable","DisplayName":"count","DataTypeOpcUa":null,"DataTypeDotnet":null,"SampleValue":"42","NodeVariables":[]}]}""");
    }

    [Fact]
    public void Deserialize_SerializedScan_ShouldGiveTheSameTree()
    {
        // Arrange
        var scan = new NodeScanResult(CreateLine(), SkippedNodeIds: ["ns=2;s=Line.secret"]);

        // Act
        var result = JsonSerializer.Deserialize<NodeScanResult>(JsonSerializer.Serialize(scan));

        // Assert
        result.Should().BeEquivalentTo(scan, options => options.PreferringRuntimeMemberTypes());
    }

    [Fact]
    public void Deserialize_SerializedScan_ShouldGiveEachNodeItsKind()
        => JsonSerializer.Deserialize<NodeBase>(JsonSerializer.Serialize<NodeBase>(CreateLine()))?.SelfAndDescendants()
            .Select(node => $"{node.GetType().Name} {node.NodeClass}")
            .Should().Equal(
                "NodeObject Object",
                "NodeObject Object",
                "NodeVariable Variable",
                "NodeVariable Variable",
                "NodeVariable Variable");

    [Fact]
    public void Deserialize_TreeSavedWithCamelCaseNames_ShouldGiveTheSameTree()
    {
        // Arrange
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var line = CreateLine();

        // Act
        var result = JsonSerializer.Deserialize<NodeBase>(JsonSerializer.Serialize<NodeBase>(line, options), options);

        // Assert
        result.Should().BeEquivalentTo(line, equivalencyOptions => equivalencyOptions.PreferringRuntimeMemberTypes());
    }

    [Fact]
    public void Deserialize_ObjectWithoutChildLists_ShouldHaveEmptyLists()
        => JsonSerializer.Deserialize<NodeBase>("""{"$type":"object","NodeId":"ns=2;s=Line"}""")
            .Should().BeEquivalentTo(new NodeObject { NodeId = "ns=2;s=Line" }, options => options.PreferringRuntimeMemberTypes());

    [Fact]
    public void Deserialize_VariableWithoutDataTypes_ShouldLeaveThemNull()
        => JsonSerializer.Deserialize<NodeBase>("""{"$type":"variable","NodeId":"ns=2;s=Line.count"}""")
            .Should().BeEquivalentTo(new NodeVariable { NodeId = "ns=2;s=Line.count" }, options => options.PreferringRuntimeMemberTypes());

    [Fact]
    public void Deserialize_UnknownKind_ShouldThrow()
    {
        // Arrange
        const string json = """{"$type":"method","NodeId":"ns=2;s=Line.start"}""";

        // Act
        var act = () => JsonSerializer.Deserialize<NodeBase>(json);

        // Assert
        act.Should().Throw<JsonException>();
    }

    /// <summary>
    /// <c>Line</c>, with an object <c>Pump</c> holding an enum variable <c>mode</c>, and an array variable <c>levels</c>
    /// holding a variable <c>raw</c>.
    /// </summary>
    private static NodeObject CreateLine()
        => new()
        {
            ParentNodeId = "i=85",
            NodeId = "ns=2;s=Line",
            NodeIdentifier = "Line",
            DisplayName = "Line",
            NodeObjects =
            {
                new NodeObject
                {
                    ParentNodeId = "ns=2;s=Line",
                    NodeId = "ns=2;s=Line.Pump",
                    NodeIdentifier = "Line.Pump",
                    DisplayName = "Pump",
                    NodeVariables =
                    {
                        new NodeVariable
                        {
                            ParentNodeId = "ns=2;s=Line.Pump",
                            NodeId = "ns=2;s=Line.Pump.mode",
                            NodeIdentifier = "Line.Pump.mode",
                            DisplayName = "mode",
                            SampleValue = "1",
                            DataTypeOpcUa = new OpcUaDataType
                            {
                                NodeId = "ns=2;i=3001",
                                Name = "PumpMode",
                                DisplayName = "PumpMode",
                                IdentifierType = "Numeric",
                                Identifier = "3001",
                                Kind = OpcUaTypeKind.Enum,
                            },
                            DataTypeDotnet = new DotNetTypeDescriptor
                            {
                                Kind = DotNetTypeKind.Enum,
                                Name = "PumpMode",
                                ClrTypeName = "int",
                                EnumMembers =
                                [
                                    new DotNetEnumMember { Value = 0, Name = "Off" },
                                    new DotNetEnumMember { Value = 1, Name = "Running", DisplayName = "Running" },
                                ],
                            },
                        },
                    },
                },
            },
            NodeVariables =
            {
                new NodeVariable
                {
                    ParentNodeId = "ns=2;s=Line",
                    NodeId = "ns=2;s=Line.levels",
                    NodeIdentifier = "Line.levels",
                    DisplayName = "levels",
                    SampleValue = "[1,2]",
                    DataTypeOpcUa = new OpcUaDataType
                    {
                        NodeId = "i=6",
                        Name = "Int32",
                        DisplayName = "Int32",
                        IdentifierType = "Numeric",
                        Identifier = "6",
                        Kind = OpcUaTypeKind.Primitive,
                        IsArray = true,
                    },
                    DataTypeDotnet = new DotNetTypeDescriptor
                    {
                        Kind = DotNetTypeKind.Array,
                        Name = "Int32[]",
                        ClrTypeName = "int[]",
                        ArrayElementType = new DotNetTypeDescriptor { Kind = DotNetTypeKind.Primitive, Name = "Int32", ClrTypeName = "int" },
                    },
                    NodeVariables =
                    {
                        new NodeVariable { ParentNodeId = "ns=2;s=Line.levels", NodeId = "ns=2;s=Line.levels.raw", NodeIdentifier = "Line.levels.raw", DisplayName = "raw" },
                    },
                },
            },
        };
}