namespace Atc.Opc.Ua.Extensions;

/// <summary>
/// Extensions on the stack's <see cref="Argument"/>: a method's input or output argument, as the method describes it.
/// </summary>
internal static class ArgumentExtensions
{
    /// <summary>
    /// Whether the argument is an array, by its ValueRank, see <see cref="ValueRankExtensions"/>.
    /// </summary>
    /// <param name="argument">The argument.</param>
    /// <returns><see langword="true"/> for an array.</returns>
    public static bool IsArray(this Argument argument)
        => argument.ValueRank.IsArray();
}