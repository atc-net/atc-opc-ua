namespace Atc.Opc.Ua.Contracts.Tests;

public sealed class NodeBaseTests
{
    [Fact]
    public void GetChildren_Object_ShouldBeItsObjectsThenItsVariables()
        => CreateLine().GetChildren().Select(node => node.NodeId)
            .Should().Equal("ns=2;s=Line.Pump", "ns=2;s=Line.count");

    [Fact]
    public void GetChildren_Variable_ShouldBeItsVariables()
        => CreateLine().NodeVariables[0].GetChildren().Select(node => node.NodeId)
            .Should().Equal("ns=2;s=Line.count.raw");

    [Fact]
    public void SelfAndDescendants_Object_ShouldBeItThenEachChildBeforeItsChildren()
        => CreateLine().SelfAndDescendants().Select(node => node.NodeId).Should().Equal(
            "ns=2;s=Line",
            "ns=2;s=Line.Pump",
            "ns=2;s=Line.Pump.speed",
            "ns=2;s=Line.count",
            "ns=2;s=Line.count.raw");

    [Fact]
    public void SelfAndDescendants_NodeWithoutChildren_ShouldBeOnlyIt()
        => new NodeVariable { NodeId = "ns=2;s=Line.count" }.SelfAndDescendants().Select(node => node.NodeId)
            .Should().Equal("ns=2;s=Line.count");

    [Fact]
    public void ToString_Object_ShouldGiveItsNodeAndItsChildCounts()
        => CreateLineWithSetpoint().ToString().Should().Be(
            "ParentNodeId: ns=2;s=Plant, NodeId: ns=2;s=Line, NodeIdentifier: Line, NodeClass: Object, DisplayName: Line, " +
            "NodeObjects.Count: 0, NodeVariables.Count: 1");

    [Fact]
    public void ToStringSimple_Object_ShouldGiveItsDisplayNameAndItsChildCounts()
        => CreateLineWithSetpoint().ToStringSimple().Should().Be("DisplayName: Line, NodeObjects.Count: 0, NodeVariables.Count: 1");

    [Fact]
    public void ToString_Variable_ShouldGiveItsNodeItsDataTypesAndItsSampleValue()
        => CreateSetpoint().ToString().Should().Be(
            "ParentNodeId: ns=2;s=Line, NodeId: ns=2;s=Line.setpoint, NodeIdentifier: Line.setpoint, NodeClass: Variable, " +
            "DisplayName: setpoint, " +
            "DataTypeOpcUa: NodeId: i=10, Name: Float, IdentifierType: Numeric, Identifier: 10, Kind: Primitive, IsArray: False, " +
            "DataTypeDotnet: Kind: Primitive, Name: Float, ClrTypeName: float, " +
            "SampleValue: 21.5");

    [Fact]
    public void ToStringSimple_Variable_ShouldGiveItsDisplayNameItsDotNetTypeNameAndItsSampleValue()
        => CreateSetpoint().ToStringSimple().Should().Be("DisplayName: setpoint, DataTypeDotnet: Float, SampleValue: 21.5");

    [Fact]
    public void ToStringSimple_VariableWithoutDotNetType_ShouldSayNotAvailable()
    {
        // Arrange
        var setpoint = CreateSetpoint();
        setpoint.DataTypeDotnet = null;

        // Act
        var text = setpoint.ToStringSimple();

        // Assert
        text.Should().Be("DisplayName: setpoint, DataTypeDotnet: N/A, SampleValue: 21.5");
    }

    /// <summary>
    /// <c>Line</c>, with an object <c>Pump</c> holding a variable <c>speed</c>, and a variable <c>count</c> holding a
    /// variable <c>raw</c>.
    /// </summary>
    private static NodeObject CreateLine()
        => new()
        {
            NodeId = "ns=2;s=Line",
            NodeObjects =
            {
                new NodeObject
                {
                    NodeId = "ns=2;s=Line.Pump",
                    NodeVariables = { new NodeVariable { NodeId = "ns=2;s=Line.Pump.speed" } },
                },
            },
            NodeVariables =
            {
                new NodeVariable
                {
                    NodeId = "ns=2;s=Line.count",
                    NodeVariables = { new NodeVariable { NodeId = "ns=2;s=Line.count.raw" } },
                },
            },
        };

    /// <summary>
    /// <c>Line</c> in <c>Plant</c>, holding the variable from <see cref="CreateSetpoint"/>.
    /// </summary>
    private static NodeObject CreateLineWithSetpoint()
        => new()
        {
            ParentNodeId = "ns=2;s=Plant",
            NodeId = "ns=2;s=Line",
            NodeIdentifier = "Line",
            DisplayName = "Line",
            NodeVariables = { CreateSetpoint() },
        };

    /// <summary>
    /// The Float variable <c>setpoint</c> in <c>Line</c>, with its data types as the library describes a Float.
    /// </summary>
    private static NodeVariable CreateSetpoint()
        => new()
        {
            ParentNodeId = "ns=2;s=Line",
            NodeId = "ns=2;s=Line.setpoint",
            NodeIdentifier = "Line.setpoint",
            DisplayName = "setpoint",
            DataTypeOpcUa = new OpcUaDataType
            {
                NodeId = "i=10",
                Name = "Float",
                DisplayName = "Float",
                IdentifierType = "Numeric",
                Identifier = "10",
                Kind = OpcUaTypeKind.Primitive,
            },
            DataTypeDotnet = new DotNetTypeDescriptor
            {
                Kind = DotNetTypeKind.Primitive,
                Name = "Float",
                ClrTypeName = "float",
            },
            SampleValue = "21.5",
        };
}