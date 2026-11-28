namespace Atc.Opc.Ua.Simulation;

/// <summary>
/// The simulator's log event ids, from 20000.
/// </summary>
internal static class LoggingEventIdConstants
{
    public static class OpcUaSimulator
    {
        public const int Started = 20000;
        public const int Stopped = 20001;
    }

    public static class SimulatorApplicationFactory
    {
        public const int CertificateRecreated = 20010;
    }
}