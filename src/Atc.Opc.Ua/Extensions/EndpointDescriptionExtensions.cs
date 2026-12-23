namespace Atc.Opc.Ua.Extensions;

/// <summary>
/// Describes the endpoint a session uses, in the library's own contract.
/// </summary>
internal static class EndpointDescriptionExtensions
{
    /// <summary>
    /// The object identifier of the X.509 subject alternative name extension (RFC 5280, section 4.2.1.6).
    /// </summary>
    private const string SubjectAlternativeNameOid = "2.5.29.17";

    /// <summary>
    /// Describes the endpoint, the ways the server accepts a user on it, and the certificate the server presents on it.
    /// </summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="userNameSent">Whether the connection sent a user name.</param>
    /// <param name="telemetry">The telemetry context for parsing the server's certificate chain.</param>
    /// <returns>The connection's description.</returns>
    public static OpcUaConnectionInfo ToConnectionInfo(
        this EndpointDescription endpoint,
        bool userNameSent,
        ITelemetryContext telemetry)
    {
        var connection = new OpcUaConnectionInfo
        {
            EndpointUrl = endpoint.EndpointUrl ?? string.Empty,
            SecurityMode = ToSecurityMode(endpoint.SecurityMode),
            SecurityPolicy = GetPolicyName(endpoint.SecurityPolicyUri),
            UserNameSent = userNameSent,
            ServerCertificate = ReadServerCertificate(endpoint.ServerCertificate, telemetry),
        };

        foreach (var userTokenPolicy in endpoint.UserIdentityTokens)
        {
            connection.UserTokens.Add(ToUserTokenInfo(userTokenPolicy, endpoint));
        }

        return connection;
    }

    /// <summary>
    /// Describes one way the server accepts a user, and for a user name, how the password travels to the server.
    /// </summary>
    /// <param name="userTokenPolicy">The user token policy.</param>
    /// <param name="endpoint">The endpoint the policy belongs to.</param>
    /// <returns>The user token's description.</returns>
    private static OpcUaUserTokenInfo ToUserTokenInfo(
        UserTokenPolicy userTokenPolicy,
        EndpointDescription endpoint)
    {
        // A user token policy without a security policy of its own uses the endpoint's.
        var securityPolicyUri = string.IsNullOrEmpty(userTokenPolicy.SecurityPolicyUri)
            ? endpoint.SecurityPolicyUri
            : userTokenPolicy.SecurityPolicyUri;

        return new OpcUaUserTokenInfo
        {
            TokenType = ToUserTokenType(userTokenPolicy.TokenType),
            SecurityPolicy = GetPolicyName(securityPolicyUri),
            PasswordProtection = userTokenPolicy.TokenType == UserTokenType.UserName
                ? GetPasswordProtection(securityPolicyUri, endpoint.SecurityMode)
                : null,
        };
    }

    /// <summary>
    /// How a password travels: encrypted by the token's security policy, unless that's None; otherwise protected by an
    /// encrypted channel, if the endpoint has one; otherwise as it is.
    /// </summary>
    private static OpcUaPasswordProtection GetPasswordProtection(
        string? securityPolicyUri,
        MessageSecurityMode securityMode)
    {
        if (!string.IsNullOrEmpty(securityPolicyUri) &&
            !string.Equals(securityPolicyUri, SecurityPolicies.None, StringComparison.Ordinal))
        {
            return OpcUaPasswordProtection.Encrypted;
        }

        return securityMode == MessageSecurityMode.SignAndEncrypt
            ? OpcUaPasswordProtection.Channel
            : OpcUaPasswordProtection.None;
    }

    /// <summary>
    /// Describes the certificate the server presents, with the CA certificates it sends along.
    /// </summary>
    /// <param name="serverCertificate">The certificate chain, as the endpoint gives it.</param>
    /// <param name="telemetry">The telemetry context for parsing the chain.</param>
    /// <returns>The certificate's description, or <see langword="null"/> when the server presents none.</returns>
    private static OpcUaServerCertificateInfo? ReadServerCertificate(
        ByteString serverCertificate,
        ITelemetryContext telemetry)
    {
        if (serverCertificate is not { Length: > 0 })
        {
            return null;
        }

        using var chain = Utils.ParseCertificateChainBlob(serverCertificate, telemetry);
        var certificate = chain[0];

        var info = new OpcUaServerCertificateInfo
        {
            Subject = certificate.Subject,
            Issuer = certificate.Issuer,
            IsSelfSigned = string.Equals(certificate.Subject, certificate.Issuer, StringComparison.Ordinal),
            Thumbprint = certificate.Thumbprint,
            ValidFrom = certificate.NotBefore.ToUniversalTime(),
            ValidTo = certificate.NotAfter.ToUniversalTime(),
            SignatureAlgorithm = certificate.SignatureAlgorithm.FriendlyName ?? string.Empty,
            CaCertificateCount = chain.Count - 1,
        };

        SetKey(info, certificate);

        foreach (var applicationUri in X509Utils.GetApplicationUrisFromCertificate(certificate))
        {
            info.ApplicationUris.Add(applicationUri);
        }

        foreach (var hostName in GetHostNames(certificate))
        {
            info.HostNames.Add(hostName);
        }

        return info;
    }

    /// <summary>
    /// Sets the algorithm and size of the certificate's key.
    /// </summary>
    private static void SetKey(
        OpcUaServerCertificateInfo info,
        Certificate certificate)
    {
        using var rsa = certificate.GetRSAPublicKey();
        if (rsa is not null)
        {
            info.KeyAlgorithm = "RSA";
            info.KeySize = rsa.KeySize;
            return;
        }

        using var ecdsa = certificate.GetECDsaPublicKey();
        if (ecdsa is not null)
        {
            info.KeyAlgorithm = "ECDSA";
            info.KeySize = ecdsa.KeySize;
            return;
        }

        info.KeyAlgorithm = certificate.PublicKey.Oid.FriendlyName ?? string.Empty;
    }

    /// <summary>
    /// The DNS names and IP addresses in the certificate's subject alternative name, as the certificate writes them.
    /// Not <see cref="X509Utils.GetDomainsFromCertificate"/>: that one is for matching a host name, so it gives the
    /// names in capitals and adds a domain made from the subject's <c>DC=</c> parts.
    /// </summary>
    private static List<string> GetHostNames(Certificate certificate)
    {
        var extension = certificate.Extensions[SubjectAlternativeNameOid];
        if (extension is null)
        {
            return [];
        }

        var subjectAlternativeName = new X509SubjectAlternativeNameExtension(extension.RawData, extension.Critical);

        return
        [
            .. subjectAlternativeName.EnumerateDnsNames(),
            .. subjectAlternativeName.EnumerateIPAddresses().Select(x => x.ToString()),
        ];
    }

    /// <summary>
    /// The short name of a security policy, e.g. <c>Basic256Sha256</c>, or <see langword="null"/> when there is none.
    /// </summary>
    private static string? GetPolicyName(string? securityPolicyUri)
        => string.IsNullOrEmpty(securityPolicyUri)
            ? null
            : securityPolicyUri.Split('#')[^1];

    private static OpcUaSecurityMode ToSecurityMode(
        MessageSecurityMode securityMode)
        => securityMode switch
        {
            MessageSecurityMode.Sign => OpcUaSecurityMode.Sign,
            MessageSecurityMode.SignAndEncrypt => OpcUaSecurityMode.SignAndEncrypt,
            _ => OpcUaSecurityMode.None,
        };

    private static OpcUaUserTokenType ToUserTokenType(UserTokenType tokenType)
        => tokenType switch
        {
            UserTokenType.Anonymous => OpcUaUserTokenType.Anonymous,
            UserTokenType.UserName => OpcUaUserTokenType.UserName,
            UserTokenType.Certificate => OpcUaUserTokenType.Certificate,
            UserTokenType.IssuedToken => OpcUaUserTokenType.IssuedToken,
            _ => throw new ArgumentOutOfRangeException(nameof(tokenType), tokenType, "Not an OPC UA user token type."),
        };
}