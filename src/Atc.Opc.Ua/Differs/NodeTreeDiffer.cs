namespace Atc.Opc.Ua.Differs;

/// <summary>
/// Generates a difference report between two OPC UA node trees.
/// </summary>
/// <remarks>
/// This type does not implement <see cref="IComparer{T}"/> and does not
/// perform sorting. Instead, it produces a <see cref="NodeTreeComparisonResult"/>
/// that classifies nodes as added, removed, or unchanged by comparing
/// <see cref="NodeBase.NodeId"/> values across two trees.
/// </remarks>
public static class NodeTreeDiffer
{
    /// <summary>
    /// Compare two node trees (current vs. previous) and compute differences by NodeId.
    /// </summary>
    /// <remarks>
    /// A node can appear more than once in a tree, e.g. a variable reachable from two objects. It's one node, so it's
    /// counted once, as its first occurrence.
    /// </remarks>
    /// <param name="currentRoot">Root node of the current scan.</param>
    /// <param name="previousRoot">Root node of the previous scan.</param>
    /// <returns>A <see cref="NodeTreeComparisonResult"/> instance.</returns>
    public static NodeTreeComparisonResult Diff(
        NodeBase? currentRoot,
        NodeBase? previousRoot)
    {
        var currentById = IndexByNodeId(currentRoot?.SelfAndDescendants() ?? []);
        var previousById = IndexByNodeId(previousRoot?.SelfAndDescendants() ?? []);

        var deleted = new List<NodeBase>();
        var added = new List<NodeBase>();
        var unchanged = new List<NodeBase>();

        // Deleted: in previous, not in current
        foreach (var kv in previousById)
        {
            if (!currentById.ContainsKey(kv.Key))
            {
                deleted.Add(kv.Value);
            }
        }

        // Added and Unchanged: in current; if also in previous => unchanged
        foreach (var kv in currentById)
        {
            if (previousById.TryGetValue(kv.Key, out _))
            {
                unchanged.Add(kv.Value);
            }
            else
            {
                added.Add(kv.Value);
            }
        }

        return new NodeTreeComparisonResult(
            deleted,
            added,
            unchanged);
    }

    private static Dictionary<string, NodeBase> IndexByNodeId(
        IEnumerable<NodeBase> nodes)
    {
        var byNodeId = new Dictionary<string, NodeBase>(StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            if (!string.IsNullOrEmpty(node.NodeId))
            {
                byNodeId.TryAdd(node.NodeId, node);
            }
        }

        return byNodeId;
    }
}