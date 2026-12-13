namespace Atc.Opc.Ua.Extensions;

internal static class VariableNodeExtensions
{
    /// <summary>
    /// Whether the variable is an array, by its ValueRank, see <see cref="ValueRankExtensions"/>.
    /// </summary>
    /// <param name="variableNode">The variable.</param>
    /// <returns><see langword="true"/> for an array.</returns>
    internal static bool IsArray(this VariableNode variableNode)
        => variableNode.ValueRank.IsArray();
}