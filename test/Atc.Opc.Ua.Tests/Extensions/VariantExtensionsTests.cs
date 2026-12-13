namespace Atc.Opc.Ua.Tests.Extensions;

public sealed class VariantExtensionsTests
{
    private static readonly CultureInfo DanishCulture = new("da-DK");

    [Fact]
    public void ToInvariantString_NullValue_ShouldReturnNull()
        => Variant.Null.ToInvariantString().Should().BeNull();

    [Fact]
    public void ToInvariantString_FloatOnDanishCulture_ShouldUseDecimalPoint()
    {
        // Arrange
        var variant = new Variant(21.5f);

        // Act
        var result = WithCulture(DanishCulture, () => variant.ToInvariantString());

        // Assert
        result.Should().Be("21.5");
    }

    [Fact]
    public void ToInvariantString_DoubleOnDanishCulture_ShouldUseDecimalPoint()
    {
        // Arrange
        var variant = new Variant(-999.9);

        // Act
        var result = WithCulture(DanishCulture, () => variant.ToInvariantString());

        // Assert
        result.Should().Be("-999.9");
    }

    [Fact]
    public void ToInvariantString_FloatArrayOnDanishCulture_ShouldUseDecimalPointForEachElement()
    {
        // Arrange
        var variant = new Variant(new[] { 1.5f, 2.25f });

        // Act
        var result = WithCulture(DanishCulture, () => variant.ToInvariantString());

        // Assert
        result.Should().Be("[1.5,2.25]");
    }

    [Fact]
    public void ToInvariantString_DateTime_ShouldUseRoundTripFormat()
    {
        // Arrange
        var variant = new Variant(new DateTime(2026, 11, 10, 20, 42, 24, 500, DateTimeKind.Utc));

        // Act
        var result = WithCulture(DanishCulture, () => variant.ToInvariantString());

        // Assert
        result.Should().Be("2026-11-10T20:42:24.5000000Z");
    }

    [Fact]
    public void ToInvariantString_DateTimeArray_ShouldUseRoundTripFormatForEachElement()
    {
        // Arrange
        var variant = new Variant(new DateTimeUtc[]
        {
            new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 11, 0, 0, 0, DateTimeKind.Utc),
        });

        // Act
        var result = variant.ToInvariantString();

        // Assert
        result.Should().Be("[\"2026-11-10T00:00:00.0000000Z\",\"2026-11-11T00:00:00.0000000Z\"]");
    }

    [Fact]
    public void ToInvariantString_NoDate_ShouldReturnMinValueInRoundTripFormat()
        => new Variant(DateTimeUtc.MinValue).ToInvariantString().Should().Be("0001-01-01T00:00:00.0000000Z");

    [Theory]
    [InlineData(true, "True")]
    [InlineData(false, "False")]
    public void ToInvariantString_Boolean_ShouldReturnBooleanText(
        bool value,
        string expected)
        => new Variant(value).ToInvariantString().Should().Be(expected);

    [Fact]
    public void ToInvariantString_String_ShouldReturnTheString()
        => new Variant("Supply temperature").ToInvariantString().Should().Be("Supply temperature");

    [Fact]
    public void ToInvariantString_Int16_ShouldReturnTheNumber()
        => new Variant((short)-42).ToInvariantString().Should().Be("-42");

    [Fact]
    public void ToPlainValue_Float_ShouldKeepTheFloat()
        => new Variant(21.5f).ToPlainValue().Should().Be(21.5f);

    [Fact]
    public void ToPlainValue_FloatArray_ShouldKeepTheArray()
        => new Variant(new[] { 1.5f, 2.25f }).ToPlainValue().Should().BeEquivalentTo(new[] { 1.5f, 2.25f });

    [Fact]
    public void ToPlainValue_LocalizedText_ShouldReturnItsText()
        => new Variant(new LocalizedText("en", "Supply temperature")).ToPlainValue().Should().Be("Supply temperature");

    [Fact]
    public void ToPlainValue_NodeId_ShouldReturnItsTextForm()
        => new Variant(new NodeId("Demo.Float", 2)).ToPlainValue().Should().Be("ns=2;s=Demo.Float");

    [Fact]
    public void ToPlainValue_StatusCode_ShouldReturnItsCode()
        => new Variant(StatusCodes.BadNodeIdUnknown).ToPlainValue().Should().Be(StatusCodes.BadNodeIdUnknown.Code);

    [Fact]
    public void ToPlainValue_Guid_ShouldReturnAGuid()
    {
        // Arrange
        var guid = Guid.NewGuid();

        // Act
        var result = new Variant(new Uuid(guid)).ToPlainValue();

        // Assert
        result.Should().Be(guid);
    }

    [Fact]
    public void ToPlainValue_NoDate_ShouldReturnMinValueInUtc()
    {
        // Act
        var result = new Variant(DateTimeUtc.MinValue).ToPlainValue();

        // Assert
        result.Should().BeOfType<DateTime>().Which.Should().Be(DateTime.MinValue).And.BeIn(DateTimeKind.Utc);
    }

    [Fact]
    public void ToPlainValue_DateTimeArrayWithNoDate_ShouldReturnMinValueInUtcForIt()
    {
        // Arrange
        var variant = new Variant(new[]
        {
            DateTimeUtc.MinValue,
            new DateTimeUtc(new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc)),
        });

        // Act
        var result = variant.ToPlainValue();

        // Assert
        result.Should().BeEquivalentTo(new[]
        {
            DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc),
            new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc),
        });
    }

    [Fact]
    public void ToPlainValue_NullValue_ShouldReturnNull()
        => Variant.Null.ToPlainValue().Should().BeNull();

    [Fact]
    public void ToVariant_SByteArray_ShouldBeAnSByteArrayNotAByteString()
    {
        // Act
        var variant = VariantExtensions.ToVariant(new sbyte[] { -5, 7 }, "value");

        // Assert
        variant.TypeInfo.BuiltInType.Should().Be(BuiltInType.SByte);
        variant.TypeInfo.IsArray.Should().BeTrue();
    }

    [Fact]
    public void ToVariant_ByteArray_ShouldBeAByteString()
    {
        // Act
        var variant = VariantExtensions.ToVariant(new byte[] { 1, 255 }, "value");

        // Assert
        variant.TypeInfo.BuiltInType.Should().Be(BuiltInType.ByteString);
        variant.TypeInfo.IsScalar.Should().BeTrue();
    }

    private static string? WithCulture(
        CultureInfo culture,
        Func<string?> action)
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = culture;

        try
        {
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}