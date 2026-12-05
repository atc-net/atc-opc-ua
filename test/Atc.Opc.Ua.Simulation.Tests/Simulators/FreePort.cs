namespace Atc.Opc.Ua.Simulation.Tests.Simulators;

/// <summary>
/// A free TCP port on this machine, for a simulator in a test.
/// </summary>
internal static class FreePort
{
    /// <summary>
    /// Gets a port that's free right now: the system picks one for a listener, which then stops again.
    /// </summary>
    /// <returns>The port.</returns>
    public static int Get()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return port;
    }
}