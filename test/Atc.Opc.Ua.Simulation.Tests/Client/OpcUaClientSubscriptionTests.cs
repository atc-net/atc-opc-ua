namespace Atc.Opc.Ua.Simulation.Tests.Client;

/// <summary>
/// What the client's subscription does, in <see cref="WritableSimulator"/>: creating and removing it, monitoring nodes,
/// the values <see cref="OpcUaClient.NodeValueChanged"/> delivers, and unsubscribing. Each test starts without a
/// subscription, and its subscription is removed afterwards.
/// </summary>
public sealed class OpcUaClientSubscriptionTests(WritableSimulator simulator) : IClassFixture<WritableSimulator>, IAsyncLifetime
{
    private static readonly TimeSpan ValueTimeout = TimeSpan.FromSeconds(10);

    private readonly Channel<MonitoredNodeValue> values = Channel.CreateUnbounded<MonitoredNodeValue>();

    private OpcUaClient Client => simulator.Client;

    public ValueTask InitializeAsync()
    {
        Client.NodeValueChanged += OnNodeValueChanged;
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        Client.NodeValueChanged -= OnNodeValueChanged;
        await Client.RemoveSubscriptionAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task CreateSubscriptionAsync_SubscriptionExists_ShouldThrowInvalidOperationException()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Act & Assert
        await FluentActions
            .Awaiting(() => Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("A subscription already exists. Remove it first.");
    }

    [Fact]
    public async Task RemoveSubscriptionAsync_SubscriptionExists_ShouldReturnTrue()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var removed = await Client.RemoveSubscriptionAsync(TestContext.Current.CancellationToken);

        // Assert
        removed.Should().BeTrue();
    }

    [Fact]
    public async Task RemoveSubscriptionAsync_NoSubscription_ShouldReturnFalse()
        => (await Client.RemoveSubscriptionAsync(TestContext.Current.CancellationToken)).Should().BeFalse();

    [Fact]
    public async Task SubscribeToNodeAsync_Variable_ShouldRaiseNodeValueChangedWithItsCurrentValue()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var handle = await Client.SubscribeToNodeAsync("ns=2;s=Line.temperature", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        (await ReadNextValueAsync()).Should().BeEquivalentTo(new
        {
            MonitoredItemHandle = handle,
            NodeId = "ns=2;s=Line.temperature",
            DisplayName = "temperature",
            Value = 19.5f,
            ValueAsText = "19.5",
            StatusCode = 0u,
            StatusCodeName = "Good",
            DataTypeName = "Float",
            AccessLevel = (byte?)1,
        });
    }

    [Fact]
    public async Task SubscribeToNodeAsync_ValueWritten_ShouldRaiseNodeValueChangedWithTheNewValue()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);
        await Client.SubscribeToNodeAsync("ns=2;s=Line.setpoint", cancellationToken: TestContext.Current.CancellationToken);
        await ReadNextValueAsync();

        // Act
        await Client.WriteNodeTextAsync("ns=2;s=Line.setpoint", "42.5", TestContext.Current.CancellationToken);

        // Assert
        (await ReadNextValueAsync()).Should().BeEquivalentTo(new
        {
            NodeId = "ns=2;s=Line.setpoint",
            Value = 42.5f,
            ValueAsText = "42.5",
            AccessLevel = (byte?)3,
        });
    }

    [Fact]
    public async Task SubscribeToNodeAsync_DisplayNameGiven_ShouldRaiseNodeValueChangedWithThatDisplayName()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Act
        await Client.SubscribeToNodeAsync("ns=2;s=Line.temperature", "Line temperature", TestContext.Current.CancellationToken);

        // Assert
        (await ReadNextValueAsync()).DisplayName.Should().Be("Line temperature");
    }

    [Fact]
    public async Task SubscribeToNodeAsync_NodeThatDoesNotExist_ShouldThrowBadNodeIdUnknown()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Act & Assert
        (await FluentActions
                .Awaiting(() => Client.SubscribeToNodeAsync("ns=2;s=Line.missing", cancellationToken: TestContext.Current.CancellationToken))
                .Should().ThrowAsync<ServiceResultException>())
            .Which.StatusCode.Should().Be(StatusCodes.BadNodeIdUnknown);
    }

    [Fact]
    public async Task SubscribeToNodeAsync_InvalidNodeId_ShouldThrowArgumentExceptionNamingTheParameter()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Act & Assert
        (await FluentActions
                .Awaiting(() => Client.SubscribeToNodeAsync("ns=2;i=abc", cancellationToken: TestContext.Current.CancellationToken))
                .Should().ThrowAsync<ArgumentException>()
                .WithMessage("'ns=2;i=abc' isn't a valid node id.*"))
            .Which.ParamName.Should().Be("nodeId");
    }

    [Fact]
    public Task SubscribeToNodeAsync_NoSubscription_ShouldThrowInvalidOperationException()
        => FluentActions
            .Awaiting(() => Client.SubscribeToNodeAsync("ns=2;s=Line.temperature", cancellationToken: TestContext.Current.CancellationToken))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("No active subscription. Call CreateSubscriptionAsync first.");

    [Fact]
    public async Task SubscribeToNodesAsync_ValidUnknownAndInvalidNode_ShouldReturnAResultPerNodeInOrder()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var results = await Client.SubscribeToNodesAsync(
            ["ns=2;s=Line.temperature", "ns=2;s=Line.missing", "ns=2;i=abc"],
            TestContext.Current.CancellationToken);

        // Assert
        results.Should().BeEquivalentTo(
            [
                new { NodeId = "ns=2;s=Line.temperature", Succeeded = true, StatusCode = 0u, ErrorMessage = (string?)null },
                new { NodeId = "ns=2;s=Line.missing", Succeeded = false, StatusCode = 0x80340000u, ErrorMessage = "BadNodeIdUnknown" },
                new { NodeId = "ns=2;i=abc", Succeeded = false, StatusCode = 0x80330000u, ErrorMessage = "BadNodeIdInvalid" },
            ],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task UnsubscribeFromNodeAsync_SubscribedNode_ShouldReturnTrueOnceThenFalse()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);
        var handle = await Client.SubscribeToNodeAsync("ns=2;s=Line.temperature", cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var first = await Client.UnsubscribeFromNodeAsync(handle, TestContext.Current.CancellationToken);
        var second = await Client.UnsubscribeFromNodeAsync(handle, TestContext.Current.CancellationToken);

        // Assert
        new { first, second }.Should().BeEquivalentTo(new { first = true, second = false });
    }

    [Fact]
    public async Task UnsubscribeAllAsync_TwoSubscribedNodes_ShouldRemoveBoth()
    {
        // Arrange
        await Client.CreateSubscriptionAsync(cancellationToken: TestContext.Current.CancellationToken);
        var temperature = await Client.SubscribeToNodeAsync("ns=2;s=Line.temperature", cancellationToken: TestContext.Current.CancellationToken);
        var setpoint = await Client.SubscribeToNodeAsync("ns=2;s=Line.setpoint", cancellationToken: TestContext.Current.CancellationToken);

        // Act
        await Client.UnsubscribeAllAsync(TestContext.Current.CancellationToken);

        // Assert
        var temperatureRemovedAgain = await Client.UnsubscribeFromNodeAsync(temperature, TestContext.Current.CancellationToken);
        var setpointRemovedAgain = await Client.UnsubscribeFromNodeAsync(setpoint, TestContext.Current.CancellationToken);
        new { temperatureRemovedAgain, setpointRemovedAgain }.Should().BeEquivalentTo(new { temperatureRemovedAgain = false, setpointRemovedAgain = false });
    }

    private void OnNodeValueChanged(
        object? sender,
        MonitoredNodeValue value)
        => values.Writer.TryWrite(value);

    /// <summary>
    /// Waits for the next value <see cref="OpcUaClient.NodeValueChanged"/> delivers, at most <see cref="ValueTimeout"/>.
    /// </summary>
    /// <returns>The value.</returns>
    private async Task<MonitoredNodeValue> ReadNextValueAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(ValueTimeout);

        return await values.Reader.ReadAsync(timeout.Token);
    }
}