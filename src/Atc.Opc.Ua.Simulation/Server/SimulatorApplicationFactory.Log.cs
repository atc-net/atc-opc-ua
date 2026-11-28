namespace Atc.Opc.Ua.Simulation.Server;

/// <summary>
/// The log messages of <see cref="SimulatorApplicationFactory"/>.
/// </summary>
internal static partial class SimulatorApplicationFactory
{
    [LoggerMessage(
        EventId = LoggingEventIdConstants.SimulatorApplicationFactory.CertificateRecreated,
        Level = LogLevel.Warning,
        Message = "The simulator's certificate in '{StorePath}' doesn't have the host names {HostNames}; making a new one.")]
    private static partial void LogCertificateRecreated(
        ILogger logger,
        string storePath,
        string hostNames);
}