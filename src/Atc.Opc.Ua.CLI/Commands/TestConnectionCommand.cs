namespace Atc.Opc.Ua.CLI.Commands;

internal sealed class TestConnectionCommand : AsyncCommand<OpcUaBaseCommandSettings>
{
    private readonly OpcUaClientFactory clientFactory;
    private readonly ILogger<TestConnectionCommand> logger;

    public TestConnectionCommand(
        OpcUaClientFactory clientFactory,
        ILogger<TestConnectionCommand> logger)
    {
        this.clientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override Task<int> ExecuteAsync(
        CommandContext context,
        OpcUaBaseCommandSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return ExecuteInternalAsync(settings, cancellationToken);
    }

    private async Task<int> ExecuteInternalAsync(
        OpcUaBaseCommandSettings settings,
        CancellationToken cancellationToken)
    {
        await ConsoleHelper.WriteHeaderAsync(cancellationToken);

        return await OpcUaCommandRunner.RunAsync(
            clientFactory,
            settings,
            logger,
            (client, _) =>
            {
                if (client.GetConnectionInfo() is { } connection)
                {
                    foreach (var line in DescribeConnection(connection))
                    {
                        logger.LogInformation(line);
                    }
                }

                return Task.CompletedTask;
            },
            cancellationToken);
    }

    /// <summary>
    /// Describes the endpoint a connection uses, the ways the server accepts a user on it, and the certificate the
    /// server presents on it.
    /// </summary>
    /// <param name="connection">The connection, as the client describes it.</param>
    /// <returns>The lines to show.</returns>
    internal static List<string> DescribeConnection(
        OpcUaConnectionInfo connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var lines = new List<string>
        {
            $"Endpoint: {connection.EndpointUrl} ({connection.SecurityMode}, {connection.SecurityPolicy ?? "unknown"})",
        };

        if (connection.SecurityMode == OpcUaSecurityMode.None)
        {
            lines.Add(connection.UserNameSent
                ? "No security on this endpoint, but the server's certificate is checked, because the password is encrypted with it."
                : "No security on this endpoint: the server's certificate isn't checked.");
        }

        if (connection.UserTokens.Count > 0)
        {
            lines.Add("User tokens:");
            foreach (var userToken in connection.UserTokens)
            {
                lines.Add($"  {DescribeUserToken(userToken)}");
            }
        }

        if (connection.ServerCertificate is not { } certificate)
        {
            lines.Add("The server presents no certificate.");
            return lines;
        }

        lines.Add("Server certificate:");
        lines.Add($"  Subject:     {certificate.Subject}");
        lines.Add($"  Issuer:      {(certificate.IsSelfSigned ? "self-signed" : certificate.Issuer)}");
        lines.Add($"  Thumbprint:  {certificate.Thumbprint}");
        lines.Add($"  Valid:       {FormatUtc(certificate.ValidFrom)} to {FormatUtc(certificate.ValidTo)}");
        lines.Add($"  Key:         {DescribeKey(certificate)}");
        lines.Add($"  URI:         {JoinOrNone(certificate.ApplicationUris)}");
        lines.Add($"  Host names:  {JoinOrNone(certificate.HostNames)}");
        if (certificate.CaCertificateCount > 0)
        {
            lines.Add($"  CA certificates sent with it: {certificate.CaCertificateCount}");
        }

        return lines;
    }

    /// <summary>
    /// Describes one way the server accepts a user, and for a user name, how the password travels to the server.
    /// </summary>
    /// <param name="userToken">The user token, as the client describes it.</param>
    /// <returns>The line to show.</returns>
    internal static string DescribeUserToken(OpcUaUserTokenInfo userToken)
    {
        ArgumentNullException.ThrowIfNull(userToken);

        var policy = userToken.SecurityPolicy ?? "unknown";

        return userToken.TokenType switch
        {
            OpcUaUserTokenType.Anonymous => "Anonymous",
            OpcUaUserTokenType.UserName => userToken.PasswordProtection switch
            {
                OpcUaPasswordProtection.Encrypted => $"UserName: the password is encrypted ({policy})",
                OpcUaPasswordProtection.Channel => "UserName: the password is protected by the encrypted channel",
                _ => "UserName: the password would be sent as it is, which the client refuses unless AllowUnencryptedUserNameTokens is on",
            },
            _ => $"{userToken.TokenType} ({policy})",
        };
    }

    private static string DescribeKey(OpcUaServerCertificateInfo certificate)
        => certificate.KeySize is { } keySize
            ? $"{certificate.KeyAlgorithm} {keySize} bit, signed with {certificate.SignatureAlgorithm}"
            : $"{certificate.KeyAlgorithm}, signed with {certificate.SignatureAlgorithm}";

    private static string JoinOrNone(IList<string> values)
        => values.Count > 0 ? string.Join(", ", values) : "none";

    private static string FormatUtc(DateTime dateTime)
        => dateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
}