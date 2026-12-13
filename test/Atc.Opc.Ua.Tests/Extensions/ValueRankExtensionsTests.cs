namespace Atc.Opc.Ua.Tests.Extensions;

public sealed class ValueRankExtensionsTests
{
    [Theory]
    [InlineData(-3, false)]
    [InlineData(-2, false)]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public void IsArray_ValueRank_ShouldBeAnArrayFromZeroUp(
        int valueRank,
        bool expected)
        => valueRank.IsArray().Should().Be(expected);
}