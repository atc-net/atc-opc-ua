namespace Atc.Opc.Ua.Tests.Protocol.Mappers;

public sealed class MethodArgumentMapperTests
{
    private const string MethodNodeId = "ns=2;s=Line.Start";

    [Theory]
    [InlineData(BuiltInType.Float, "21.5", 21.5f)]
    [InlineData(BuiltInType.Int32, "-70000", -70000)]
    [InlineData(BuiltInType.Boolean, "True", true)]
    [InlineData(BuiltInType.String, "abc", "abc")]
    [InlineData(BuiltInType.Enumeration, "8", 8)]
    public void ToVariants_ValidText_ShouldConvertItByTheArgumentsDataType(
        BuiltInType builtInType,
        string text,
        object expected)
        => MethodArgumentMapper
            .ToVariants(MethodNodeId, [new MethodInputArgument("a", builtInType, IsArray: false)], [text])[0].AsBoxedObject()
            .Should().Be(expected);

    [Fact]
    public void ToVariants_SeveralArguments_ShouldKeepTheirOrder()
    {
        // Arrange
        MethodInputArgument[] inputArguments =
        [
            new("count", BuiltInType.Int32, IsArray: false),
            new("name", BuiltInType.String, IsArray: false),
            new("force", BuiltInType.Boolean, IsArray: false),
        ];

        // Act
        var variants = MethodArgumentMapper.ToVariants(MethodNodeId, inputArguments, ["7", "seven", "false"]);

        // Assert
        variants.Select(v => v.AsBoxedObject()).Should().Equal(7, "seven", false);
    }

    [Fact]
    public void ToVariants_MethodWithoutArguments_ShouldGiveNoValues()
        => MethodArgumentMapper.ToVariants(MethodNodeId, [], []).Should().BeEmpty();

    [Theory]
    [InlineData(2, 3, "takes 2 arguments, but 3 were given")]
    [InlineData(0, 1, "takes no arguments, but 1 was given; the server lists no InputArguments for it")]
    [InlineData(1, 0, "takes 1 argument, but 0 were given")]
    public void ToVariants_WrongNumberOfArguments_ShouldThrowNamingBothNumbers(
        int takes,
        int given,
        string expected)
    {
        // Arrange
        var inputArguments = Enumerable.Repeat(new MethodInputArgument("a", BuiltInType.Int32, IsArray: false), takes).ToList();
        var arguments = Enumerable.Repeat("1", given).ToList();

        // Act
        var act = () => MethodArgumentMapper.ToVariants(MethodNodeId, inputArguments, arguments);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage($"Method 'ns=2;s=Line.Start' {expected}.*");
    }

    [Fact]
    public void ToVariants_DecimalComma_ShouldThrowNamingTheTextTheDataTypeAndTheArgument()
        => FluentActions
            .Invoking(() => MethodArgumentMapper.ToVariants(MethodNodeId, [new MethodInputArgument("speed", BuiltInType.Float, IsArray: false)], ["21,5"]))
            .Should().Throw<ArgumentException>()
            .WithMessage("'21,5' isn't a valid Float for argument 1 ('speed') of method 'ns=2;s=Line.Start'.*");

    [Fact]
    public void ToVariants_SecondArgumentWithoutAName_ShouldNameItByItsPosition()
    {
        // Arrange
        MethodInputArgument[] inputArguments =
        [
            new(string.Empty, BuiltInType.Int32, IsArray: false),
            new(string.Empty, BuiltInType.Int32, IsArray: false),
        ];

        // Act
        var act = () => MethodArgumentMapper.ToVariants(MethodNodeId, inputArguments, ["1", "abc"]);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("'abc' isn't a valid Int32 for argument 2 of method 'ns=2;s=Line.Start'.*");
    }

    [Fact]
    public void ToVariants_EnumValuesName_ShouldThrowSayingItsGivenAsItsNumber()
        => FluentActions
            .Invoking(() => MethodArgumentMapper.ToVariants(MethodNodeId, [new MethodInputArgument("mode", BuiltInType.Enumeration, IsArray: false)], ["Run"]))
            .Should().Throw<ArgumentException>()
            .WithMessage("'Run' isn't a valid value for argument 1 ('mode') of method 'ns=2;s=Line.Start'; an enum value is given as its number.*");

    [Fact]
    public void ToVariants_ArrayArgument_ShouldThrowSayingItCantBeGivenAsText()
        => FluentActions
            .Invoking(() => MethodArgumentMapper.ToVariants(MethodNodeId, [new MethodInputArgument("levels", BuiltInType.Float, IsArray: true)], ["[1,2]"]))
            .Should().Throw<ArgumentException>()
            .WithMessage("Method 'ns=2;s=Line.Start' takes argument 1 ('levels') as an array, which can't be given as text.*");

    [Fact]
    public void ToVariants_StructureArgument_ShouldThrowSayingItCantBeGivenAsText()
        => FluentActions
            .Invoking(() => MethodArgumentMapper.ToVariants(MethodNodeId, [new MethodInputArgument("pair", BuiltInType.ExtensionObject, IsArray: false)], ["1"]))
            .Should().Throw<ArgumentException>()
            .WithMessage("Method 'ns=2;s=Line.Start' takes argument 1 ('pair') as ExtensionObject, which can't be given as text.*");

    [Fact]
    public void ToResults_EmptyOutputBetweenOthers_ShouldKeepItAsNoneAndKeepThePositions()
    {
        // Arrange
        Variant[] outputArguments =
        [
            new Variant(42),
            Variant.Null,
            new Variant("ok"),
        ];

        // Act
        var results = MethodArgumentMapper.ToResults(outputArguments);

        // Assert
        results.Should().Equal(
            new MethodExecutionResult(OpcUaDataEncodingType.Int32, "42"),
            new MethodExecutionResult(OpcUaDataEncodingType.None, string.Empty),
            new MethodExecutionResult(OpcUaDataEncodingType.String, "ok"));
    }

    [Fact]
    public void ToResults_OutputOfABuiltInTypeWithoutAnEnumValue_ShouldGetNone()
    {
        // Arrange
        Variant[] outputArguments =
        [
            new Variant(new EnumValue(3)),
        ];

        // Act
        var results = MethodArgumentMapper.ToResults(outputArguments);

        // Assert
        results.Should().Equal(new MethodExecutionResult(OpcUaDataEncodingType.None, "3"));
    }

    [Fact]
    public void ToResults_ArrayOutput_ShouldBeJsonText()
    {
        // Arrange
        Variant[] outputArguments =
        [
            new Variant(new[] { 1, 2 }),
        ];

        // Act
        var results = MethodArgumentMapper.ToResults(outputArguments);

        // Assert
        results.Should().Equal(new MethodExecutionResult(OpcUaDataEncodingType.Int32, "[1,2]"));
    }

    [Fact]
    public void ToResults_DateTimeOutput_ShouldUseTheRoundTripFormat()
    {
        // Arrange
        Variant[] outputArguments =
        [
            new Variant(new DateTimeUtc(new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc))),
        ];

        // Act
        var results = MethodArgumentMapper.ToResults(outputArguments);

        // Assert
        results.Should().Equal(new MethodExecutionResult(OpcUaDataEncodingType.DateTime, "2026-11-20T12:00:00.0000000Z"));
    }
}