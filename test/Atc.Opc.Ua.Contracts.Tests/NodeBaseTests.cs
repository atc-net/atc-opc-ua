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
}