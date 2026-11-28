namespace Atc.Opc.Ua.Simulation.Tests.Server;

public sealed class SimulatorApplicationFactoryTests
{
    private const string MachineName = "PC-1";

    [Theory]
    [InlineData("PC-1,localhost", "PC-1")]
    [InlineData("PC-1,LOCALHOST", "pc-1")]
    [InlineData("PC-1,host.docker.internal", "PC-1,host.docker.internal")]
    [InlineData("localhost", "localhost")]
    public void GetMissingHostNames_AllOnTheCertificate_ShouldBeEmpty(
        string hostNames,
        string certificateNames)
        => SimulatorApplicationFactory
            .GetMissingHostNames(hostNames.Split(','), certificateNames.Split(','), MachineName)
            .Should().BeEmpty();

    [Theory]
    [InlineData("PC-1,localhost,host.docker.internal", "PC-1", "host.docker.internal")]
    [InlineData("PC-2,localhost", "PC-1", "PC-2")]
    [InlineData("PC-1,localhost", "OTHER", "PC-1,localhost")]
    public void GetMissingHostNames_SomeNotOnTheCertificate_ShouldBeThoseHostNames(
        string hostNames,
        string certificateNames,
        string expected)
        => SimulatorApplicationFactory
            .GetMissingHostNames(hostNames.Split(','), certificateNames.Split(','), MachineName)
            .Should().Equal(expected.Split(','));
}