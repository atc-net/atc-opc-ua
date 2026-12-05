namespace Atc.Opc.Ua.Simulation.Tests.Scanner;

/// <summary>
/// The tree a scan of <see cref="PlcSimulator"/> gives: its objects and variables, by the layout's NodeIds.
/// </summary>
public sealed class OpcUaScannerTreeTests(PlcSimulator simulator) : IClassFixture<PlcSimulator>
{
    [Fact]
    public async Task ScanAsync_FromThePlant_ShouldGiveItsObjectsAndVariablesByTheLayoutsNodeIds()
    {
        // Act
        var result = await ScanAsync(new OpcUaScannerOptions
        {
            StartingNodeId = "ns=3;s=\"Root.Objects.Plant\"",
            VariableDepth = 0,
        });

        // Assert
        Describe(result.Root).Should().Be(
            """
            ns=3;s="Root.Objects.Plant"
              ns=3;s="Root.Objects.Plant.Header"
                ns=3;s="Root.Objects.Plant.Header.clock"
                ns=3;s="Root.Objects.Plant.Header.heartbeat"
                ns=3;s="Root.Objects.Plant.Header.mode"
                ns=3;s="Root.Objects.Plant.Header.name"
              ns=3;s="Root.Objects.Plant.slots"
            """.ReplaceLineEndings());
    }

    [Fact]
    public async Task ScanAsync_FromAnArrayElement_ShouldNameEachMemberAfterItsParent()
    {
        // Act
        var result = await ScanAsync(new OpcUaScannerOptions
        {
            StartingNodeId = "ns=3;s=\"Root.Objects.Plant.slots.slots[1]\"",
            VariableDepth = 2,
        });

        // Assert
        Describe(result.Root).Should().Be(
            """
            ns=3;s="Root.Objects.Plant.slots.slots[1]"
              ns=3;s="Root.Objects.Plant.slots.slots[1].deviceId"
              ns=3;s="Root.Objects.Plant.slots.slots[1].deviceValue"
              ns=3;s="Root.Objects.Plant.slots.slots[1].lastSeen"
                ns=3;s="Root.Objects.Plant.slots.slots[1].lastSeen.DAY"
                ns=3;s="Root.Objects.Plant.slots.slots[1].lastSeen.HOUR"
                ns=3;s="Root.Objects.Plant.slots.slots[1].lastSeen.MINUTE"
                ns=3;s="Root.Objects.Plant.slots.slots[1].lastSeen.MONTH"
                ns=3;s="Root.Objects.Plant.slots.slots[1].lastSeen.NANOSECOND"
                ns=3;s="Root.Objects.Plant.slots.slots[1].lastSeen.SECOND"
                ns=3;s="Root.Objects.Plant.slots.slots[1].lastSeen.WEEKDAY"
                ns=3;s="Root.Objects.Plant.slots.slots[1].lastSeen.YEAR"
              ns=3;s="Root.Objects.Plant.slots.slots[1].mode"
              ns=3;s="Root.Objects.Plant.slots.slots[1].online"
            """.ReplaceLineEndings());
    }

    [Fact]
    public async Task ScanAsync_WholePlant_ShouldHaveEveryNodeOnce()
    {
        // Act
        var result = await ScanAsync(new OpcUaScannerOptions
        {
            StartingNodeId = "ns=3;s=\"Root.Objects.Plant\"",
        });

        // Assert: Plant and Header, Header's 4 variables and clock's 8 members, slots, its 3 elements, and each
        // element's 5 members and lastSeen's 8 members
        result.SkippedNodeIds.Should().BeEmpty();
        result.Root.SelfAndDescendants().Select(node => node.NodeId).Should().OnlyHaveUniqueItems().And.HaveCount(57);
    }

    [Fact]
    public async Task ScanAsync_FromTheObjectsFolder_ShouldHaveEachNamespacesNodesAtItsIndex()
    {
        // Act
        var result = await ScanAsync(new OpcUaScannerOptions
        {
            StartingNodeId = "i=85",
            ObjectDepth = 2,
            VariableDepth = 0,
            ExcludeObjectNodeIds = { "i=2253", "i=23470", "i=31915" },
        });

        // Assert: the Objects folder, without what every server has there: Server, Aliases and Locations
        Describe(result.Root).Should().Be(
            """
            i=85
              ns=2;i=5001
                ns=2;i=6001
              ns=3;s="Root.Objects.Plant"
                ns=3;s="Root.Objects.Plant.Header"
                ns=3;s="Root.Objects.Plant.slots"
            """.ReplaceLineEndings());
    }

    /// <summary>
    /// The tree as text: a node's NodeId on each line, with its children indented under it, sorted, as the server
    /// may browse them in any order.
    /// </summary>
    private static string Describe(NodeBase root)
    {
        var lines = new List<string>();
        AddLines(root, indent: string.Empty, lines);

        return string.Join(Environment.NewLine, lines);
    }

    private static void AddLines(
        NodeBase node,
        string indent,
        List<string> lines)
    {
        lines.Add(indent + node.NodeId);

        foreach (var child in node.GetChildren().OrderBy(child => child.NodeId, StringComparer.Ordinal))
        {
            AddLines(child, indent + "  ", lines);
        }
    }

    private Task<NodeScanResult> ScanAsync(OpcUaScannerOptions options)
        => new OpcUaScanner(NullLogger<OpcUaScanner>.Instance).ScanAsync(
            simulator.Client,
            options,
            TestContext.Current.CancellationToken);
}