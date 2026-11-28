namespace Atc.Opc.Ua.Simulation.Server;

/// <summary>
/// The telemetry context the OPC UA stack logs, measures and traces through, with the host's loggers.
/// </summary>
internal sealed class SimulatorTelemetryContext : TelemetryContextBase
{
    public SimulatorTelemetryContext(ILoggerFactory loggerFactory)
        : base(loggerFactory)
    {
    }
}