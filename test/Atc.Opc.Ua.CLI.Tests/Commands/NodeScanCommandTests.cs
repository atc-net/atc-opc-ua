namespace Atc.Opc.Ua.CLI.Tests.Commands;

public sealed class NodeScanCommandTests
{
    [Fact]
    public void CountNodes_ObjectWithChildObjectAndNestedVariables_ShouldCountEveryObjectAndVariable()
    {
        // Arrange
        var variable = new NodeVariable { NodeId = "ns=2;s=Pump.Speed" };
        variable.NodeVariables.Add(new NodeVariable { NodeId = "ns=2;s=Pump.Speed.Unit" });

        var root = new NodeObject { NodeId = "ns=2;s=Line" };
        root.NodeObjects.Add(new NodeObject { NodeId = "ns=2;s=Line.Motor" });
        root.NodeVariables.Add(variable);

        // Act
        var result = NodeScanCommand.CountNodes(root);

        // Assert
        result.Should().Be((2, 2));
    }
}