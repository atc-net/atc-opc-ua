namespace Atc.Opc.Ua.Tests.Services;

public sealed class OpcUaClientConfigurationTests : IDisposable
{
    private readonly string pkiRootPath = Path.Combine(Path.GetTempPath(), "atc-opc-ua-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Constructor_ShouldNotCreateTheCertificateFolder()
    {
        // Act
        using var client = CreateClient();

        // Assert
        Directory.Exists(pkiRootPath).Should().BeFalse();
    }

    [Fact]
    public async Task GetConfigurationAsync_NoCertificate_ShouldCreateOne()
    {
        // Arrange
        using var client = CreateClient();

        // Act
        await client.GetConfigurationAsync(TestContext.Current.CancellationToken);

        // Assert
        Directory.GetFiles(Path.Combine(pkiRootPath, "own", "certs")).Should().ContainSingle();
    }

    [Fact]
    public async Task GetConfigurationAsync_CalledTwice_ShouldReturnTheSameConfiguration()
    {
        // Arrange
        using var client = CreateClient();
        var first = await client.GetConfigurationAsync(TestContext.Current.CancellationToken);

        // Act
        var second = await client.GetConfigurationAsync(TestContext.Current.CancellationToken);

        // Assert
        second.Should().BeSameAs(first);
    }

    public void Dispose()
    {
        if (Directory.Exists(pkiRootPath))
        {
            Directory.Delete(pkiRootPath, recursive: true);
        }
    }

    private OpcUaClient CreateClient()
        => new(new OptionsWrapper<OpcUaSecurityOptions>(new OpcUaSecurityOptions { PkiRootPath = pkiRootPath }));
}