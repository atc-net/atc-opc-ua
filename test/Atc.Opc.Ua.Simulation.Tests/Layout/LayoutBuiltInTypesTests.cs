namespace Atc.Opc.Ua.Simulation.Tests.Layout;

public sealed class LayoutBuiltInTypesTests
{
    [Theory]
    [InlineData(BuiltInType.Boolean, "true")]
    [InlineData(BuiltInType.SByte, "-128")]
    [InlineData(BuiltInType.Byte, "255")]
    [InlineData(BuiltInType.UInt16, "65535")]
    [InlineData(BuiltInType.Int32, "-70000")]
    [InlineData(BuiltInType.UInt64, "18446744073709551615")]
    [InlineData(BuiltInType.Float, "-999.9")]
    [InlineData(BuiltInType.Double, "2.25")]
    [InlineData(BuiltInType.String, "\"Supply temperature\"")]
    [InlineData(BuiltInType.DateTime, "\"2026-11-26T07:45:30Z\"")]
    public void CheckValue_ValueOfTheType_ShouldFindNoProblem(
        BuiltInType type,
        string json)
        => LayoutBuiltInTypes.CheckValue(type, Parse(json)).Should().BeNull();

    [Theory]
    [InlineData(BuiltInType.Boolean, "1", "1 isn't a valid Boolean (true or false)")]
    [InlineData(BuiltInType.Byte, "256", "256 isn't a valid Byte (a number in its range)")]
    [InlineData(BuiltInType.SByte, "-129", "-129 isn't a valid SByte")]
    [InlineData(BuiltInType.UInt32, "-1", "-1 isn't a valid UInt32")]
    [InlineData(BuiltInType.Int32, "1.5", "1.5 isn't a valid Int32")]
    [InlineData(BuiltInType.Float, "\"abc\"", "\"abc\" isn't a valid Float")]
    [InlineData(BuiltInType.Float, "1e40", "1e40 isn't a valid Float")]
    [InlineData(BuiltInType.String, "5", "5 isn't a valid String (text in quotes)")]
    [InlineData(BuiltInType.DateTime, "\"yesterday\"", "\"yesterday\" isn't a valid DateTime, e.g. \"2026-11-26T07:45:30Z\"")]
    public void CheckValue_ValueNotOfTheType_ShouldNameTheProblem(
        BuiltInType type,
        string json,
        string expected)
        => LayoutBuiltInTypes.CheckValue(type, Parse(json)).Should().StartWith(expected);

    [Theory]
    [InlineData("Float", BuiltInType.Float)]
    [InlineData("DateTime", BuiltInType.DateTime)]
    public void TryGet_BuiltInTypeName_ShouldFindTheType(
        string name,
        BuiltInType expected)
    {
        // Act
        var found = LayoutBuiltInTypes.TryGet(name, out var type);

        // Assert
        found.Should().BeTrue();
        type.Should().Be(expected);
    }

    [Theory]
    [InlineData("float")]
    [InlineData("DTL")]
    [InlineData("Guid")]
    public void TryGet_OtherName_ShouldFindNone(string name)
        => LayoutBuiltInTypes.TryGet(name, out _).Should().BeFalse();

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}