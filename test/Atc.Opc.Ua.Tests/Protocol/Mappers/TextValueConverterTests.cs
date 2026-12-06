namespace Atc.Opc.Ua.Tests.Protocol.Mappers;

public sealed class TextValueConverterTests
{
    [Theory]
    [InlineData(BuiltInType.Boolean, "True", true)]
    [InlineData(BuiltInType.Boolean, "false", false)]
    [InlineData(BuiltInType.SByte, "-5", (sbyte)-5)]
    [InlineData(BuiltInType.Byte, "200", (byte)200)]
    [InlineData(BuiltInType.Int16, "-300", (short)-300)]
    [InlineData(BuiltInType.UInt16, "60000", (ushort)60000)]
    [InlineData(BuiltInType.Int32, "-70000", -70000)]
    [InlineData(BuiltInType.UInt32, "4000000000", 4000000000u)]
    [InlineData(BuiltInType.Int64, "-5000000000", -5000000000L)]
    [InlineData(BuiltInType.UInt64, "10000000000000000000", 10000000000000000000UL)]
    [InlineData(BuiltInType.Float, "21.5", 21.5f)]
    [InlineData(BuiltInType.Double, "-1.5E3", -1500d)]
    [InlineData(BuiltInType.String, "", "")]
    [InlineData(BuiltInType.String, "21,5", "21,5")]
    [InlineData(BuiltInType.Enumeration, "8", 8)]
    public void TryToVariant_ValidText_ShouldGiveTheValueOfTheType(
        BuiltInType builtInType,
        string text,
        object expected)
    {
        // Act
        var isValid = TextValueConverter.TryToVariant(builtInType, text, out var value);

        // Assert
        isValid.Should().BeTrue();
        value.AsBoxedObject().Should().Be(expected);
    }

    [Fact]
    public void TryToVariant_DateTimeWithoutTimeZone_ShouldReadItAsUtc()
    {
        // Act
        var isValid = TextValueConverter.TryToVariant(BuiltInType.DateTime, "2026-11-30T08:00:00", out var value);

        // Assert
        isValid.Should().BeTrue();
        value.TryGetValue(out DateTimeUtc dateTime).Should().BeTrue();
        dateTime.ToDateTime().Should().Be(new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void TryToVariant_Guid_ShouldGiveTheGuid()
    {
        // Act
        var isValid = TextValueConverter.TryToVariant(BuiltInType.Guid, "0f8fad5b-d9cb-469f-a165-70867728950e", out var value);

        // Assert
        isValid.Should().BeTrue();
        value.AsBoxedObject().Should().Be(new Uuid(new Guid("0f8fad5b-d9cb-469f-a165-70867728950e")));
    }

    [Theory]
    [InlineData(BuiltInType.Float, "21,5")]
    [InlineData(BuiltInType.Double, "21,5")]
    [InlineData(BuiltInType.Int32, "1,000")]
    [InlineData(BuiltInType.Double, "$5")]
    [InlineData(BuiltInType.Int32, "1.5")]
    [InlineData(BuiltInType.Byte, "-1")]
    [InlineData(BuiltInType.Boolean, "yes")]
    [InlineData(BuiltInType.Enumeration, "Run")]
    [InlineData(BuiltInType.DateTime, "not a date")]
    public void TryToVariant_InvalidText_ShouldGiveNoValue(
        BuiltInType builtInType,
        string text)
        => TextValueConverter.TryToVariant(builtInType, text, out _).Should().BeFalse();

    [Theory]
    [InlineData(BuiltInType.ExtensionObject)]
    [InlineData(BuiltInType.ByteString)]
    [InlineData(BuiltInType.NodeId)]
    [InlineData(BuiltInType.LocalizedText)]
    public void TypeWithoutATextForm_ShouldBeUnsupportedAndGiveNoValue(
        BuiltInType builtInType)
    {
        // Act
        var isSupported = TextValueConverter.IsSupported(builtInType);
        var isValid = TextValueConverter.TryToVariant(builtInType, "x", out _);

        // Assert
        isSupported.Should().BeFalse();
        isValid.Should().BeFalse();
    }
}