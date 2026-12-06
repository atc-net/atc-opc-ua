namespace Atc.Opc.Ua.CLI.Tests.Helpers;

public sealed class OpcUaClientFactoryTests
{
    private const string ServerUrl = "opc.tcp://localhost:50000";

    [Fact]
    public void CreateSecurityOptions_NoCertificateFlags_ShouldValidateWithoutAutoAccept()
    {
        // Arrange
        var settings = new OpcUaBaseCommandSettings { ServerUrl = ServerUrl };

        // Act
        var options = OpcUaClientFactory.CreateSecurityOptions(settings);

        // Assert
        options.AutoAcceptUntrustedCertificates.Should().BeFalse();
        options.ServerCertificateValidation.Should().Be(ServerCertificateValidation.Validate);
    }

    [Fact]
    public void CreateSecurityOptions_AutoAcceptAndAudit_ShouldSetBoth()
    {
        // Arrange
        var settings = new OpcUaBaseCommandSettings
        {
            ServerUrl = ServerUrl,
            AutoAccept = true,
            CertificateValidation = ServerCertificateValidation.Audit,
        };

        // Act
        var options = OpcUaClientFactory.CreateSecurityOptions(settings);

        // Assert
        options.AutoAcceptUntrustedCertificates.Should().BeTrue();
        options.ServerCertificateValidation.Should().Be(ServerCertificateValidation.Audit);
    }
}