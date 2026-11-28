namespace Atc.Opc.Ua.Simulation;

/// <summary>
/// The log messages of <see cref="OpcUaSimulator"/>.
/// </summary>
public sealed partial class OpcUaSimulator
{
    [LoggerMessage(
        EventId = LoggingEventIdConstants.OpcUaSimulator.Started,
        Level = LogLevel.Information,
        Message = "The simulator serves '{LayoutPath}' at {EndpointUrls}.")]
    private partial void LogStarted(
        string layoutPath,
        string endpointUrls);

    [LoggerMessage(
        EventId = LoggingEventIdConstants.OpcUaSimulator.Stopped,
        Level = LogLevel.Information,
        Message = "The simulator at {EndpointUrls} has stopped.")]
    private partial void LogStopped(string endpointUrls);
}