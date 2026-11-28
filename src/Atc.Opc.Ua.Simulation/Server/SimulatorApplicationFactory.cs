namespace Atc.Opc.Ua.Simulation.Server;

/// <summary>
/// Creates the OPC UA application the simulator's server runs in: its configuration, with one endpoint without
/// security for anonymous clients, and its certificate.
/// </summary>
internal static partial class SimulatorApplicationFactory
{
    /// <summary>
    /// The server's name, in its certificate's subject and its application URI.
    /// </summary>
    public const string ApplicationName = "Atc.Opc.Ua.Simulation";

    private const string ProductUri = "urn:atc:opc-ua:simulation";

    private const string LocalHost = "localhost";

    /// <summary>
    /// Creates the application, with its certificate: the one in <see cref="OpcUaSimulatorOptions.PkiPath"/>, or a new
    /// one made there on the first start, or when a host name isn't on the one there.
    /// </summary>
    /// <param name="options">The simulator's options: its port, host names and certificate folder.</param>
    /// <param name="telemetry">The OPC UA stack's telemetry, for its logging.</param>
    /// <param name="logger">The simulator's logger.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The application, which starts the server; disposing it stops the server.</returns>
    /// <exception cref="InvalidOperationException">The server's certificate can't be found or made.</exception>
    public static async Task<ApplicationInstance> CreateAsync(
        OpcUaSimulatorOptions options,
        ITelemetryContext telemetry,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var hostNames = GetHostNames(options);
        var application = new ApplicationInstance(telemetry)
        {
            ApplicationName = ApplicationName,
            ApplicationType = ApplicationType.Server,
        };

        try
        {
            // The first host name is the address the server listens on; the others are more names for it
            var addresses = hostNames
                .Select(hostName => $"{Utils.UriSchemeOpcTcp}://{hostName}:{options.Port}")
                .ToArray();

            var certificateFolder = Path.Combine(options.PkiPath, "own");
            var certificate = new CertificateIdentifier
            {
                StoreType = CertificateStoreType.Directory,
                StorePath = certificateFolder,
                SubjectName = $"CN={ApplicationName}",
                CertificateType = ObjectTypeIds.RsaSha256ApplicationCertificateType,
            };

            var configuration = await application
                .Build($"urn:{Utils.GetHostName()}:{ApplicationName}", ProductUri)
                .AsServer([addresses[0]], addresses[1..])
                .AddUnsecurePolicyNone()
                .AddUserTokenPolicy(UserTokenType.Anonymous)
                .AddSecurityConfiguration([certificate], options.PkiPath)
                .CreateAsync(cancellationToken);

            await DeleteCertificateWithoutAllHostNamesAsync(
                application,
                configuration,
                certificate,
                telemetry,
                logger,
                cancellationToken);

            // Silent, so the stack asks no one, and refuses what it would have asked about
            if (!await application.CheckApplicationInstanceCertificatesAsync(silent: true, ct: cancellationToken))
            {
                throw new InvalidOperationException(
                    $"The simulator's certificate in '{certificateFolder}' can't be used; delete the folder to have a new one made.");
            }

            return application;
        }
        catch
        {
            await application.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Gets the host names the server has that aren't on its certificate. <c>localhost</c> counts as on it when the
    /// machine's name is, as the OPC UA stack counts it.
    /// </summary>
    /// <param name="hostNames">The server's host names, e.g. <c>[ "PC-1", "localhost", "host.docker.internal" ]</c>.</param>
    /// <param name="certificateNames">The host names on its certificate, e.g. <c>[ "PC-1" ]</c>.</param>
    /// <param name="machineName">The machine's name, e.g. <c>PC-1</c>.</param>
    /// <returns>The host names that aren't on the certificate, e.g. <c>[ "host.docker.internal" ]</c>.</returns>
    internal static IReadOnlyList<string> GetMissingHostNames(
        IEnumerable<string> hostNames,
        IEnumerable<string> certificateNames,
        string machineName)
    {
        var onCertificate = certificateNames.ToHashSet(StringComparer.OrdinalIgnoreCase);

        return hostNames
            .Where(hostName => !onCertificate.Contains(hostName))
            .Where(hostName => !(string.Equals(hostName, LocalHost, StringComparison.OrdinalIgnoreCase) &&
                                 onCertificate.Contains(machineName)))
            .ToList();
    }

    /// <summary>
    /// Gets the host names clients reach the server by: the options' own, or the machine's name and
    /// <c>localhost</c>.
    /// </summary>
    /// <param name="options">The simulator's options.</param>
    /// <returns>The host names, the first one for the address the server listens on.</returns>
    private static string[] GetHostNames(OpcUaSimulatorOptions options)
        => options.HostNames.Count > 0
            ? [.. options.HostNames]
            : [Utils.GetHostName(), LocalHost];

    /// <summary>
    /// Deletes the server's certificate when one of its host names isn't on it, e.g. after
    /// <c>host.docker.internal</c> is added, so the OPC UA stack makes a new one with every host name. Without that, the
    /// stack refuses the certificate and the server doesn't start.
    /// </summary>
    /// <remarks>
    /// Only the endpoint without security uses the certificate for now, so no client has trusted it and a new one
    /// costs nothing.
    /// </remarks>
    /// <param name="application">The application, which deletes the certificate.</param>
    /// <param name="configuration">The application's configuration, with the server's host names.</param>
    /// <param name="certificate">Where the certificate is, and its subject.</param>
    /// <param name="telemetry">The OPC UA stack's telemetry, for its logging.</param>
    /// <param name="logger">The simulator's logger.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes once the certificate is checked, and deleted if it lacked a host name.</returns>
    private static async Task DeleteCertificateWithoutAllHostNamesAsync(
        ApplicationInstance application,
        ApplicationConfiguration configuration,
        CertificateIdentifier certificate,
        ITelemetryContext telemetry,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        using var existing = await CertificateIdentifierResolver.ResolveAsync(
            certificate,
            applicationUri: configuration.ApplicationUri,
            telemetry: telemetry,
            ct: cancellationToken);

        if (existing is null)
        {
            return;
        }

        var missing = GetMissingHostNames(
            [.. configuration.GetServerDomainNames()],
            [.. X509Utils.GetDomainsFromCertificate(existing)],
            Utils.GetHostName());

        if (missing.Count == 0)
        {
            return;
        }

        LogCertificateRecreated(logger, certificate.StorePath!, string.Join(", ", missing));
        await application.DeleteApplicationInstanceCertificateAsync(ct: cancellationToken);
    }
}