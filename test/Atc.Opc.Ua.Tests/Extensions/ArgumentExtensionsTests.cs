namespace Atc.Opc.Ua.Tests.Extensions;

public sealed class ArgumentExtensionsTests
{
    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    public void IsArray_ArgumentWithValueRank_ShouldBeAnArrayFromZeroUp(
        int valueRank,
        bool expected)
        => new Argument { Name = "levels", DataType = DataTypeIds.Int32, ValueRank = valueRank }
            .IsArray().Should().Be(expected);
}