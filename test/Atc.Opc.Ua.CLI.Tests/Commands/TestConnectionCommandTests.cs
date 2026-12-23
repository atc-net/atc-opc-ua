namespace Atc.Opc.Ua.CLI.Tests.Commands;

public sealed class TestConnectionCommandTests
{
    private const string EndpointUrl = "opc.tcp://plc:4840";

    [Fact]
    public void DescribeConnection_NoSecurityAndNoCertificate_ShouldSayNothingIsChecked()
    {
        // Arrange
        var connection = new OpcUaConnectionInfo
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = OpcUaSecurityMode.None,
            SecurityPolicy = "None",
        };

        // Act
        var lines = TestConnectionCommand.DescribeConnection(connection);

        // Assert
        lines.Should().Equal(
            $"Endpoint: {EndpointUrl} (None, None)",
            "No security on this endpoint: the server's certificate isn't checked.",
            "The server presents no certificate.");
    }

    [Fact]
    public void DescribeConnection_NoSecurityAndAUserNameSent_ShouldSayTheCertificateIsChecked()
    {
        // Arrange
        var connection = new OpcUaConnectionInfo
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = OpcUaSecurityMode.None,
            SecurityPolicy = "None",
            UserNameSent = true,
        };

        // Act
        var lines = TestConnectionCommand.DescribeConnection(connection);

        // Assert
        lines.Should().Contain("No security on this endpoint, but the server's certificate is checked, because the password is encrypted with it.");
    }

    [Fact]
    public void DescribeConnection_SelfSignedCertificate_ShouldDescribeIt()
    {
        // Arrange
        var connection = new OpcUaConnectionInfo
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = OpcUaSecurityMode.SignAndEncrypt,
            SecurityPolicy = "Basic256Sha256",
            ServerCertificate = CreateCertificate(),
        };

        // Act
        var lines = TestConnectionCommand.DescribeConnection(connection);

        // Assert
        lines.Should().Equal(
            $"Endpoint: {EndpointUrl} (SignAndEncrypt, Basic256Sha256)",
            "Server certificate:",
            "  Subject:     CN=PLC",
            "  Issuer:      self-signed",
            "  Thumbprint:  0123456789ABCDEF0123456789ABCDEF01234567",
            "  Valid:       2025-09-25 11:53 UTC to 2037-12-02 01:00 UTC",
            "  Key:         RSA 2048 bit, signed with sha256RSA",
            "  URI:         urn:plc:server",
            "  Host names:  plc-host, 192.0.2.20");
    }

    [Fact]
    public void DescribeConnection_CertificateSentWithItsCa_ShouldNameTheIssuerAndCountTheCa()
    {
        // Arrange
        var certificate = CreateCertificate();
        certificate.Issuer = "CN=Project CA";
        certificate.IsSelfSigned = false;
        certificate.CaCertificateCount = 1;
        var connection = new OpcUaConnectionInfo
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = OpcUaSecurityMode.Sign,
            SecurityPolicy = "Basic256Sha256",
            ServerCertificate = certificate,
        };

        // Act
        var lines = TestConnectionCommand.DescribeConnection(connection);

        // Assert
        lines.Should().Contain("  Issuer:      CN=Project CA").And.Contain("  CA certificates sent with it: 1");
    }

    [Fact]
    public void DescribeConnection_CertificateWithoutUrisAndHostNames_ShouldSayNone()
    {
        // Arrange
        var certificate = CreateCertificate();
        certificate.ApplicationUris.Clear();
        certificate.HostNames.Clear();
        var connection = new OpcUaConnectionInfo
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = OpcUaSecurityMode.Sign,
            SecurityPolicy = "Basic256Sha256",
            ServerCertificate = certificate,
        };

        // Act
        var lines = TestConnectionCommand.DescribeConnection(connection);

        // Assert
        lines.Should().Contain("  URI:         none").And.Contain("  Host names:  none");
    }

    [Fact]
    public void DescribeConnection_KeyNeitherRsaNorEcdsa_ShouldNameOnlyItsAlgorithm()
    {
        // Arrange
        var certificate = CreateCertificate();
        certificate.KeyAlgorithm = "DSA";
        certificate.KeySize = null;
        var connection = new OpcUaConnectionInfo
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = OpcUaSecurityMode.Sign,
            SecurityPolicy = "Basic256Sha256",
            ServerCertificate = certificate,
        };

        // Act
        var lines = TestConnectionCommand.DescribeConnection(connection);

        // Assert
        lines.Should().Contain("  Key:         DSA, signed with sha256RSA");
    }

    [Fact]
    public void DescribeConnection_UserTokens_ShouldListThemBeforeTheCertificate()
    {
        // Arrange
        var connection = new OpcUaConnectionInfo
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = OpcUaSecurityMode.None,
            SecurityPolicy = "None",
            UserTokens =
            {
                new OpcUaUserTokenInfo { TokenType = OpcUaUserTokenType.Anonymous, SecurityPolicy = "None" },
                new OpcUaUserTokenInfo { TokenType = OpcUaUserTokenType.UserName, SecurityPolicy = "Basic256Sha256", PasswordProtection = OpcUaPasswordProtection.Encrypted },
            },
        };

        // Act
        var lines = TestConnectionCommand.DescribeConnection(connection);

        // Assert
        lines.Should().Equal(
            $"Endpoint: {EndpointUrl} (None, None)",
            "No security on this endpoint: the server's certificate isn't checked.",
            "User tokens:",
            "  Anonymous",
            "  UserName: the password is encrypted (Basic256Sha256)",
            "The server presents no certificate.");
    }

    [Theory]
    [InlineData(OpcUaPasswordProtection.Encrypted, "UserName: the password is encrypted (Basic256Sha256)")]
    [InlineData(OpcUaPasswordProtection.Channel, "UserName: the password is protected by the encrypted channel")]
    [InlineData(OpcUaPasswordProtection.None, "UserName: the password would be sent as it is, which the client refuses unless AllowUnencryptedUserNameTokens is on")]
    public void DescribeUserToken_UserName_ShouldSayHowThePasswordTravels(
        OpcUaPasswordProtection passwordProtection,
        string expected)
        => TestConnectionCommand.DescribeUserToken(
                new OpcUaUserTokenInfo
                {
                    TokenType = OpcUaUserTokenType.UserName,
                    SecurityPolicy = "Basic256Sha256",
                    PasswordProtection = passwordProtection,
                })
            .Should().Be(expected);

    [Fact]
    public void DescribeUserToken_Certificate_ShouldNameItsSecurityPolicy()
        => TestConnectionCommand.DescribeUserToken(
                new OpcUaUserTokenInfo { TokenType = OpcUaUserTokenType.Certificate, SecurityPolicy = "Basic256Sha256" })
            .Should().Be("Certificate (Basic256Sha256)");

    /// <summary>
    /// A self-signed RSA certificate of a PLC, as the client describes it.
    /// </summary>
    private static OpcUaServerCertificateInfo CreateCertificate()
        => new()
        {
            Subject = "CN=PLC",
            Issuer = "CN=PLC",
            IsSelfSigned = true,
            Thumbprint = "0123456789ABCDEF0123456789ABCDEF01234567",
            ValidFrom = new DateTime(2025, 9, 25, 11, 53, 0, DateTimeKind.Utc),
            ValidTo = new DateTime(2037, 12, 2, 1, 0, 0, DateTimeKind.Utc),
            KeyAlgorithm = "RSA",
            KeySize = 2048,
            SignatureAlgorithm = "sha256RSA",
            ApplicationUris = { "urn:plc:server" },
            HostNames = { "plc-host", "192.0.2.20" },
        };
}