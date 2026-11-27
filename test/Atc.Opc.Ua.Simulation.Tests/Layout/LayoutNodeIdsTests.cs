namespace Atc.Opc.Ua.Simulation.Tests.Layout;

public sealed class LayoutNodeIdsTests
{
    private static readonly string[] Namespaces = ["urn:atc:sim:di", "urn:atc:sim:plc"];

    [Theory]
    [InlineData("ns=4;s=\"Root.Objects.Plant.pump\"", "pump[0]", "ns=4;s=\"Root.Objects.Plant.pump.pump[0]\"")]
    [InlineData("ns=4;s=\"Root.Objects.Plant.pump.pump[0]\"", "Speed", "ns=4;s=\"Root.Objects.Plant.pump.pump[0].Speed\"")]
    [InlineData("ns=2;s=Line.pump", "pump[0]", "ns=2;s=Line.pump.pump[0]")]
    [InlineData("nsu=urn:atc:sim:plc;s=\"Root.Line\"", "Motor", "nsu=urn:atc:sim:plc;s=\"Root.Line.Motor\"")]
    [InlineData("s=Line", "Motor", "s=Line.Motor")]
    public void GetChild_StringNodeId_ShouldAddTheChildsNameInsideTheQuotes(
        string parentNodeId,
        string childName,
        string expected)
        => LayoutNodeIds.GetChild(parentNodeId, childName).Should().Be(expected);

    [Theory]
    [InlineData("ns=2;i=1001", "pump[0]", "ns=2;s=1001.pump[0]")]
    [InlineData("ns=2;s=1001.pump[0]", "Speed", "ns=2;s=1001.pump[0].Speed")]
    [InlineData("nsu=urn:atc:sim:plc;i=7", "Speed", "nsu=urn:atc:sim:plc;s=7.Speed")]
    [InlineData("ns=2;g=5b9e0c0e-0000-4000-8000-000000000001", "pump[1]", "ns=2;s=5b9e0c0e-0000-4000-8000-000000000001.pump[1]")]
    public void GetChild_NumericOrGuidNodeId_ShouldGiveAStringNodeIdFromTheIdentifier(
        string parentNodeId,
        string childName,
        string expected)
        => LayoutNodeIds.GetChild(parentNodeId, childName).Should().Be(expected);

    [Theory]
    [InlineData("ns=2;s=MotorType", "ns=2;s=MotorType.DefaultBinary")]
    [InlineData("ns=4;s=\"Root.Types.DTL\"", "ns=4;s=\"Root.Types.DTL.DefaultBinary\"")]
    [InlineData("ns=2;i=3001", "ns=2;s=3001.DefaultBinary")]
    public void GetEncoding_StructureTypeNodeId_ShouldAddDefaultBinary(
        string dataTypeNodeId,
        string expected)
        => LayoutNodeIds.GetEncoding(dataTypeNodeId).Should().Be(expected);

    [Theory]
    [InlineData("ns=2;s=OperatingState", "ns=2;s=OperatingState.EnumValues")]
    [InlineData("ns=4;s=\"Root.Types.OperatingState\"", "ns=4;s=\"Root.Types.OperatingState.EnumValues\"")]
    public void GetEnumValues_EnumTypeNodeId_ShouldAddEnumValues(
        string dataTypeNodeId,
        string expected)
        => LayoutNodeIds.GetEnumValues(dataTypeNodeId).Should().Be(expected);

    [Theory]
    [InlineData("ns=3;s=Line", "ns=3;s=Line")]
    [InlineData("nsu=urn:atc:sim:plc;s=Line", "ns=3;s=Line")]
    [InlineData("nsu=urn:atc:sim:di;i=1001", "ns=2;i=1001")]
    [InlineData("ns=3;s=\"Root.Objects.IoT data\"", "ns=3;s=\"Root.Objects.IoT data\"")]
    public void ToNodeId_LayoutNodeId_ShouldNumberTheNamespaceAsTheServerDoes(
        string nodeId,
        string expected)
        => LayoutNodeIds.ToNodeId(nodeId, Namespaces).ToString().Should().Be(expected);

    [Fact]
    public void ToNodeId_NodeIdOutsideTheLayoutsNamespaces_ShouldThrow()
        => FluentActions
            .Invoking(() => LayoutNodeIds.ToNodeId("ns=9;s=Line", Namespaces))
            .Should().Throw<ArgumentException>()
            .WithMessage("'ns=9;s=Line' is in ns=9*");

    [Theory]
    [InlineData("ns=2;s=Line")]
    [InlineData("ns=3;i=1001")]
    [InlineData("nsu=urn:atc:sim:plc;s=Line")]
    public void Check_NodeIdInALayoutNamespace_ShouldFindNoProblem(
        string nodeId)
        => LayoutNodeIds.Check(nodeId, Namespaces, out _).Should().BeNull();

    [Theory]
    [InlineData("ns=4;s=Line", "is in ns=4, but the layout's namespaces are ns=2 to ns=3")]
    [InlineData("ns=1;s=Line", "is in ns=1, but the layout's namespaces are ns=2 to ns=3")]
    [InlineData("i=85", "is in ns=0, but the layout's namespaces are ns=2 to ns=3")]
    [InlineData("nsu=urn:atc:sim:other;s=Line", "names namespace 'urn:atc:sim:other', which isn't in namespaces")]
    [InlineData("ns=2;x=Line", "isn't a valid NodeId")]
    public void Check_NodeIdOutsideTheLayoutsNamespaces_ShouldNameTheProblem(
        string nodeId,
        string expected)
        => LayoutNodeIds.Check(nodeId, Namespaces, out _).Should().Contain(expected);

    [Fact]
    public void Check_SameNodeIdByIndexAndByUri_ShouldGiveTheSameKey()
    {
        // Act
        LayoutNodeIds.Check("ns=3;s=\"Root.Line\"", Namespaces, out var byIndex);
        LayoutNodeIds.Check("nsu=urn:atc:sim:plc;s=\"Root.Line\"", Namespaces, out var byUri);

        // Assert
        byUri.Should().Be(byIndex);
    }
}