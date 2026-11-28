namespace Atc.Opc.Ua.Simulation.Server;

/// <summary>
/// Checks that the running server numbers the layout's namespaces as the layout does: its first namespace
/// <c>ns=2</c>, its second <c>ns=3</c>, and so on. Only then is a NodeId a layout gives a node, e.g.
/// <c>ns=2;s=Line</c>, the one a client reads it by.
/// </summary>
/// <example>
/// A layout with <c>[ "urn:plant", "urn:line" ]</c>, and the server's namespace table:
/// <code>
/// 0  http://opcfoundation.org/UA/      OPC UA's own
/// 1  urn:PC-1:Atc.Opc.Ua.Simulation    the server's own
/// 2  urn:plant                         the layout's first   ✓
/// 3  urn:line                          the layout's second  ✓
/// </code>
/// </example>
internal static class ServerNamespaceCheck
{
    /// <summary>
    /// The server's number for the layout's first namespace: 0 is OPC UA's own, and 1 the server's own.
    /// </summary>
    public const int FirstLayoutNamespaceIndex = 2;

    /// <summary>
    /// Gets the layout's namespaces the server numbers differently, or doesn't have, each as a sentence for an error
    /// message.
    /// </summary>
    /// <param name="layoutNamespaces">The layout's namespaces, in its order, e.g. <c>[ "urn:plant", "urn:line" ]</c>.</param>
    /// <param name="serverNamespaces">The server's namespace table, from index 0.</param>
    /// <returns>
    /// One sentence per namespace that is numbered differently, e.g.
    /// <c>'urn:line' is ns=4 on the server, not ns=3 as in the layout</c>; empty when every one matches.
    /// </returns>
    public static IReadOnlyList<string> GetMisnumbered(
        IReadOnlyList<string> layoutNamespaces,
        IReadOnlyList<string> serverNamespaces)
    {
        var misnumbered = new List<string>();

        for (var position = 0; position < layoutNamespaces.Count; position++)
        {
            var uri = layoutNamespaces[position];
            var expected = FirstLayoutNamespaceIndex + position;
            var actual = IndexOf(serverNamespaces, uri);

            if (actual == expected)
            {
                continue;
            }

            misnumbered.Add(actual < 0
                ? $"'{uri}' isn't on the server, though the layout has it as ns={expected}"
                : $"'{uri}' is ns={actual} on the server, not ns={expected} as in the layout");
        }

        return misnumbered;
    }

    private static int IndexOf(
        IReadOnlyList<string> namespaces,
        string uri)
    {
        for (var index = 0; index < namespaces.Count; index++)
        {
            if (string.Equals(namespaces[index], uri, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}