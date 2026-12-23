namespace Atc.Opc.Ua.Tests.Extensions;

public sealed class EndpointDescriptionExtensionsTests
{
    private const string EndpointUrl = "opc.tcp://plc:4840";
    private const string Basic256Sha256 = "http://opcfoundation.org/UA/SecurityPolicy#Basic256Sha256";

    private static readonly StackTelemetryContext Telemetry = new(NullLoggerFactory.Instance);

    [Fact]
    public void ToConnectionInfo_NoSecurityAndNoCertificate_ShouldDescribeTheEndpointOnly()
    {
        // Arrange
        var endpoint = new EndpointDescription
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = MessageSecurityMode.None,
            SecurityPolicyUri = SecurityPolicies.None,
        };

        // Act
        var connection = endpoint.ToConnectionInfo(userNameSent: false, Telemetry);

        // Assert
        connection.Should().BeEquivalentTo(new
        {
            EndpointUrl,
            SecurityMode = OpcUaSecurityMode.None,
            SecurityPolicy = "None",
            UserNameSent = false,
            UserTokens = Array.Empty<OpcUaUserTokenInfo>(),
            ServerCertificate = (OpcUaServerCertificateInfo?)null,
        });
    }

    [Fact]
    public void ToConnectionInfo_UserNameSent_ShouldSaySo()
        => new EndpointDescription { SecurityMode = MessageSecurityMode.None, SecurityPolicyUri = SecurityPolicies.None }
            .ToConnectionInfo(userNameSent: true, Telemetry)
            .UserNameSent.Should().BeTrue();

    [Theory]
    [InlineData(MessageSecurityMode.None, OpcUaSecurityMode.None)]
    [InlineData(MessageSecurityMode.Sign, OpcUaSecurityMode.Sign)]
    [InlineData(MessageSecurityMode.SignAndEncrypt, OpcUaSecurityMode.SignAndEncrypt)]
    public void ToConnectionInfo_SecurityMode_ShouldBeTheSameMode(
        MessageSecurityMode securityMode,
        OpcUaSecurityMode expected)
        => new EndpointDescription { SecurityMode = securityMode }
            .ToConnectionInfo(userNameSent: false, Telemetry)
            .SecurityMode.Should().Be(expected);

    [Fact]
    public void ToConnectionInfo_SelfSignedCertificate_ShouldDescribeIt()
    {
        // Arrange
        using var key = RSA.Create(2048);
        using var certificate = CreateCertificate("CN=PLC", key, issuer: null);
        var endpoint = new EndpointDescription
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = MessageSecurityMode.SignAndEncrypt,
            SecurityPolicyUri = Basic256Sha256,
            ServerCertificate = ByteString.From(certificate.RawData),
        };

        // Act
        var connection = endpoint.ToConnectionInfo(userNameSent: false, Telemetry);

        // Assert
        connection.ServerCertificate.Should().BeEquivalentTo(new
        {
            Subject = "CN=PLC",
            Issuer = "CN=PLC",
            IsSelfSigned = true,
            certificate.Thumbprint,
            ValidFrom = new DateTime(2025, 9, 25, 11, 53, 0, DateTimeKind.Utc),
            ValidTo = new DateTime(2037, 12, 2, 1, 0, 0, DateTimeKind.Utc),
            KeyAlgorithm = "RSA",
            KeySize = (int?)2048,
            SignatureAlgorithm = "sha256RSA",
            ApplicationUris = new[] { "urn:plc:server" },
            HostNames = new[] { "plc-host", "PLC-Host2", "192.0.2.20" },
            CaCertificateCount = 0,
        });
    }

    [Fact]
    public void ToConnectionInfo_CertificateSentWithItsCa_ShouldNameTheIssuerAndCountTheCa()
    {
        // Arrange
        using var caKey = RSA.Create(2048);
        using var ca = CreateCertificate("CN=Project CA", caKey, issuer: null, isCa: true);
        using var leafKey = RSA.Create(2048);
        using var leaf = CreateCertificate("CN=PLC", leafKey, issuer: ca);
        var endpoint = new EndpointDescription
        {
            EndpointUrl = EndpointUrl,
            SecurityMode = MessageSecurityMode.Sign,
            SecurityPolicyUri = Basic256Sha256,
            ServerCertificate = ByteString.From([.. leaf.RawData, .. ca.RawData]),
        };

        // Act
        var connection = endpoint.ToConnectionInfo(userNameSent: false, Telemetry);

        // Assert
        connection.ServerCertificate.Should().BeEquivalentTo(new
        {
            Subject = "CN=PLC",
            Issuer = "CN=Project CA",
            IsSelfSigned = false,
            CaCertificateCount = 1,
        });
    }

    [Fact]
    public void ToConnectionInfo_UserTokens_ShouldDescribeEachInOrder()
    {
        // Arrange
        var endpoint = new EndpointDescription
        {
            SecurityMode = MessageSecurityMode.SignAndEncrypt,
            SecurityPolicyUri = Basic256Sha256,
            UserIdentityTokens =
            [
                new UserTokenPolicy { TokenType = UserTokenType.Anonymous },
                new UserTokenPolicy { TokenType = UserTokenType.UserName },
                new UserTokenPolicy { TokenType = UserTokenType.UserName, SecurityPolicyUri = SecurityPolicies.None },
                new UserTokenPolicy { TokenType = UserTokenType.Certificate },
            ],
        };

        // Act
        var connection = endpoint.ToConnectionInfo(userNameSent: false, Telemetry);

        // Assert
        connection.UserTokens.Should().BeEquivalentTo(
            [
                new { TokenType = OpcUaUserTokenType.Anonymous, SecurityPolicy = "Basic256Sha256", PasswordProtection = (OpcUaPasswordProtection?)null },
                new { TokenType = OpcUaUserTokenType.UserName, SecurityPolicy = "Basic256Sha256", PasswordProtection = (OpcUaPasswordProtection?)OpcUaPasswordProtection.Encrypted },
                new { TokenType = OpcUaUserTokenType.UserName, SecurityPolicy = "None", PasswordProtection = (OpcUaPasswordProtection?)OpcUaPasswordProtection.Channel },
                new { TokenType = OpcUaUserTokenType.Certificate, SecurityPolicy = "Basic256Sha256", PasswordProtection = (OpcUaPasswordProtection?)null },
            ],
            options => options.WithStrictOrdering());
    }

    [Theory]
    [InlineData(MessageSecurityMode.None)]
    [InlineData(MessageSecurityMode.Sign)]
    public void ToConnectionInfo_UserNameWithPolicyNoneWithoutEncryption_ShouldSendThePasswordAsItIs(
        MessageSecurityMode securityMode)
    {
        // Arrange
        var endpoint = new EndpointDescription
        {
            SecurityMode = securityMode,
            SecurityPolicyUri = securityMode == MessageSecurityMode.None ? SecurityPolicies.None : Basic256Sha256,
            UserIdentityTokens = [new UserTokenPolicy { TokenType = UserTokenType.UserName, SecurityPolicyUri = SecurityPolicies.None }],
        };

        // Act
        var connection = endpoint.ToConnectionInfo(userNameSent: false, Telemetry);

        // Assert
        connection.UserTokens.Should().ContainSingle().Which.PasswordProtection.Should().Be(OpcUaPasswordProtection.None);
    }

    private static X509Certificate2 CreateCertificate(
        string subject,
        RSA key,
        X509Certificate2? issuer,
        bool isCa = false)
    {
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(isCa, hasPathLengthConstraint: false, 0, critical: true));
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, critical: false));
        if (!isCa)
        {
            var san = new SubjectAlternativeNameBuilder();
            san.AddUri(new Uri("urn:plc:server"));
            san.AddDnsName("plc-host");
            san.AddDnsName("PLC-Host2");
            san.AddIpAddress(IPAddress.Parse("192.0.2.20"));
            request.CertificateExtensions.Add(san.Build());
        }

        var notBefore = new DateTimeOffset(2025, 9, 25, 11, 53, 0, TimeSpan.Zero);
        var notAfter = new DateTimeOffset(2037, 12, 2, 1, 0, 0, TimeSpan.Zero);
        if (issuer is null)
        {
            return request.CreateSelfSigned(notBefore, notAfter);
        }

        using var issuerKey = issuer.GetRSAPrivateKey();
        var generator = X509SignatureGenerator.CreateForRSA(issuerKey, RSASignaturePadding.Pkcs1);
        return request.Create(issuer.SubjectName, generator, notBefore, notAfter, [1, 2, 3, 4]);
    }
}