namespace Atc.Opc.Ua.Simulation.Tests.Values;

public sealed class LayoutValueConverterTests
{
    /// <summary>
    /// An enumeration without 0 among its values: Stop = 4 and Run = 8.
    /// </summary>
    private static readonly AddressSpaceType OperatingState = AddressSpaceType.Of(new AddressSpaceDataType(
        "OperatingState",
        LayoutDataTypeKind.Enum,
        new NodeId("OperatingState", 2),
        encodingNodeId: null,
        new NodeId("OperatingState.EnumValues", 2),
        new Dictionary<string, int>(StringComparer.Ordinal) { ["Stop"] = 4, ["Run"] = 8 }));

    [Theory]
    [InlineData(BuiltInType.Boolean, "true", "True")]
    [InlineData(BuiltInType.SByte, "-128", "-128")]
    [InlineData(BuiltInType.Byte, "255", "255")]
    [InlineData(BuiltInType.Int16, "-300", "-300")]
    [InlineData(BuiltInType.UInt16, "65535", "65535")]
    [InlineData(BuiltInType.Int32, "-70000", "-70000")]
    [InlineData(BuiltInType.UInt32, "4000000000", "4000000000")]
    [InlineData(BuiltInType.Int64, "-5000000000", "-5000000000")]
    [InlineData(BuiltInType.UInt64, "18446744073709551615", "18446744073709551615")]
    [InlineData(BuiltInType.Float, "-999.9", "-999.9")]
    [InlineData(BuiltInType.Double, "2.25", "2.25")]
    [InlineData(BuiltInType.String, "\"m/s\"", "m/s")]
    public void Convert_ValueOfABuiltInType_ShouldBeThatValueOfThatType(
        BuiltInType type,
        string json,
        string expected)
    {
        // Act
        var value = LayoutValueConverter.Convert(AddressSpaceType.BuiltIn(type), Parse(json));

        // Assert
        value.TypeInfo.BuiltInType.Should().Be(type);
        System.Convert.ToString(value.AsBoxedObject(), CultureInfo.InvariantCulture).Should().Be(expected);
    }

    [Theory]
    [InlineData("\"2026-11-26T07:45:30Z\"")]
    [InlineData("\"2026-11-26T08:45:30+01:00\"")]
    [InlineData("\"2026-11-26T07:45:30\"")]
    public void Convert_DateTime_ShouldBeThatTimeInUtc(string json)
        => LayoutValueConverter.Convert(AddressSpaceType.BuiltIn(BuiltInType.DateTime), Parse(json))
            .Should().Be(new Variant(new DateTimeUtc(2026, 11, 26, 7, 45, 30)));

    [Theory]
    [InlineData(BuiltInType.Boolean, "False")]
    [InlineData(BuiltInType.SByte, "0")]
    [InlineData(BuiltInType.Byte, "0")]
    [InlineData(BuiltInType.Int16, "0")]
    [InlineData(BuiltInType.UInt16, "0")]
    [InlineData(BuiltInType.Int32, "0")]
    [InlineData(BuiltInType.UInt32, "0")]
    [InlineData(BuiltInType.Int64, "0")]
    [InlineData(BuiltInType.UInt64, "0")]
    [InlineData(BuiltInType.Float, "0")]
    [InlineData(BuiltInType.Double, "0")]
    [InlineData(BuiltInType.String, "")]
    public void Convert_NoValue_ShouldBeTheTypesZero(
        BuiltInType type,
        string expected)
    {
        // Act
        var value = LayoutValueConverter.Convert(AddressSpaceType.BuiltIn(type), value: null);

        // Assert
        value.TypeInfo.BuiltInType.Should().Be(type);
        System.Convert.ToString(value.AsBoxedObject(), CultureInfo.InvariantCulture).Should().Be(expected);
    }

    [Fact]
    public void Convert_NoDateTime_ShouldBeNoDate()
        => LayoutValueConverter.Convert(AddressSpaceType.BuiltIn(BuiltInType.DateTime), value: null)
            .Should().Be(new Variant(DateTimeUtc.MinValue));

    [Theory]
    [InlineData("\"Run\"", 8)]
    [InlineData("4", 4)]
    public void Convert_EnumValueByNameOrNumber_ShouldBeItsNumber(
        string json,
        int expected)
        => LayoutValueConverter.Convert(OperatingState, Parse(json)).Should().Be(new Variant(expected));

    [Fact]
    public void Convert_NoEnumValue_ShouldBeZeroEvenWhenNotOneOfItsValues()
        => LayoutValueConverter.Convert(OperatingState, value: null).Should().Be(new Variant(0));

    [Fact]
    public void Convert_Structure_ShouldThrow()
    {
        // Arrange
        var motor = AddressSpaceType.Of(new AddressSpaceDataType(
            "Motor",
            LayoutDataTypeKind.Structure,
            new NodeId("MotorType", 2),
            new NodeId("MotorType.DefaultBinary", 2),
            enumValuesNodeId: null,
            new Dictionary<string, int>(StringComparer.Ordinal)));

        // Act
        var act = () => LayoutValueConverter.Convert(motor, Parse("""{ "Speed": 1.5 }"""));

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("'Motor' is a structure, whose value is composed from its members.*");
    }

    private static JsonElement Parse(string json)
        => JsonElement.Parse(json);
}