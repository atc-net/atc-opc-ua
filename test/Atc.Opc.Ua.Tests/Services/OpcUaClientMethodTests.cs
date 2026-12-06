namespace Atc.Opc.Ua.Tests.Services;

/// <summary>
/// What <see cref="OpcUaClient.ExecuteMethodAsync"/> does with arguments as text, against the test methods of the OPC
/// PLC simulator, which <see cref="OpcPlcSimulator"/> starts in Docker. <c>Add</c> takes a Float and a UInt32.
/// </summary>
[Trait("category", "integration")]
[Collection(nameof(SharedOpcPlc))]
public sealed class OpcUaClientMethodTests(OpcPlcSimulator simulator)
{
    private const string MethodsObject = "ns=6;s=Methods";
    private const string AddMethod = "ns=6;s=Methods_Add";

    [Fact]
    public async Task ExecuteMethodAsync_ArgumentsAsText_ShouldConvertEachByItsDataType()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = await simulator.ConnectAsync(cancellationToken);

        // Act
        var results = await client.ExecuteMethodAsync(MethodsObject, AddMethod, ["1.5", "2"], cancellationToken);

        // Assert
        results.Should().Equal(new MethodExecutionResult(OpcUaDataEncodingType.Float, "3.5"));
    }

    [Fact]
    public async Task ExecuteMethodAsync_TooFewArguments_ShouldThrowNamingBothNumbers()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = await simulator.ConnectAsync(cancellationToken);

        // Act
        var act = () => client.ExecuteMethodAsync(MethodsObject, AddMethod, ["1.5"], cancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("Method 'ns=6;s=Methods_Add' takes 2 arguments, but 1 was given.*");
    }

    [Fact]
    public async Task ExecuteMethodAsync_DecimalComma_ShouldThrowNamingTheArgument()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = await simulator.ConnectAsync(cancellationToken);

        // Act
        var act = () => client.ExecuteMethodAsync(MethodsObject, AddMethod, ["1,5", "2"], cancellationToken);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("'1,5' isn't a valid Float for argument 1 ('Float value') of method 'ns=6;s=Methods_Add'.*");
    }

    [Fact]
    public async Task ExecuteMethodAsync_MethodThatDoesntExist_ShouldThrowBadNodeIdUnknownNamingTheMethod()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = await simulator.ConnectAsync(cancellationToken);

        // Act
        var act = () => client.ExecuteMethodAsync(MethodsObject, "ns=6;s=Methods_Missing", [], cancellationToken);

        // Assert
        (await act.Should().ThrowAsync<ServiceResultException>().WithMessage("Method 'ns=6;s=Methods_Missing' doesn't exist."))
            .Which.StatusCode.Should().Be(StatusCodes.BadNodeIdUnknown);
    }

    [Fact]
    public async Task ExecuteMethodAsync_MethodTheObjectDoesntHave_ShouldThrowTheServersStatus()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = await simulator.ConnectAsync(cancellationToken);

        // Act
        var act = () => client.ExecuteMethodAsync("i=85", AddMethod, ["1.5", "2"], cancellationToken);

        // Assert
        (await act.Should().ThrowAsync<ServiceResultException>())
            .Which.StatusCode.Should().Be(StatusCodes.BadMethodInvalid);
    }
}