namespace Atc.Opc.Ua.Extensions;

/// <summary>
/// Reads a ValueRank, the attribute of a variable (and the field of a method argument) that says whether it holds a
/// single value or an array, and how many dimensions the array has.
/// </summary>
/// <remarks>
/// The standard's values (Part 3, 8.6):
/// <list type="bullet">
///   <item><c>-3</c> (ScalarOrOneDimension): a single value or a one-dimensional array; not known which.</item>
///   <item><c>-2</c> (Any): a single value or an array of any number of dimensions; not known which.</item>
///   <item><c>-1</c> (Scalar): a single value.</item>
///   <item><c>0</c> (OneOrMoreDimensions): an array, of one or more dimensions.</item>
///   <item><c>1</c> (OneDimension): an array of one dimension, e.g. a list of numbers.</item>
///   <item><c>2</c> and up: an array of that many dimensions, e.g. <c>2</c> for a table.</item>
/// </list>
/// ValueRank alone says whether it's an array. ArrayDimensions only gives each dimension's maximum length, and is empty
/// for a ValueRank of 0 or below, so it can't tell an array of any length from a single value.
/// </remarks>
internal static class ValueRankExtensions
{
    /// <summary>
    /// Whether the ValueRank is always an array: <c>0</c> and up. <c>-3</c> and <c>-2</c>, which may be a single
    /// value, aren't.
    /// </summary>
    /// <param name="valueRank">The ValueRank.</param>
    /// <returns><see langword="true"/> for an array.</returns>
    public static bool IsArray(this int valueRank)
        => valueRank >= ValueRanks.OneOrMoreDimensions;

    /// <summary>
    /// The number of dimensions of an array: the ValueRank itself, or <c>1</c> for <c>0</c> (one or more dimensions,
    /// not known how many), as most such arrays have one.
    /// </summary>
    /// <param name="valueRank">The ValueRank of an array, see <see cref="IsArray"/>.</param>
    /// <returns>The number of dimensions.</returns>
    public static int GetArrayDimensionCount(this int valueRank)
        => valueRank == ValueRanks.OneOrMoreDimensions
            ? ValueRanks.OneDimension
            : valueRank;
}