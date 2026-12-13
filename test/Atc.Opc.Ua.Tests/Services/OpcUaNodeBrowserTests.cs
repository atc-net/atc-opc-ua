namespace Atc.Opc.Ua.Tests.Services;

public sealed class OpcUaNodeBrowserTests
{
    [Theory, AutoNSubstituteData]
    public Task BrowseChildrenAsync_ClientNotConnected_ShouldThrowInvalidOperationException(
        IOpcUaClient client,
        CancellationToken cancellationToken)
    {
        // Arrange
        client.IsConnected().Returns(false);
        var browser = new OpcUaNodeBrowser();

        // Act
        var act = () => browser.BrowseChildrenAsync(client, "i=85", cancellationToken);

        // Assert
        return act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("The client isn't connected. Call ConnectAsync first.");
    }

    [Theory, AutoNSubstituteData]
    public Task ReadNodeAttributesAsync_ClientNotConnected_ShouldThrowInvalidOperationException(
        IOpcUaClient client,
        CancellationToken cancellationToken)
    {
        // Arrange
        client.IsConnected().Returns(false);
        var browser = new OpcUaNodeBrowser();

        // Act
        var act = () => browser.ReadNodeAttributesAsync(client, "i=85", cancellationToken);

        // Assert
        return act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("The client isn't connected. Call ConnectAsync first.");
    }
}