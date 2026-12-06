namespace Atc.Opc.Ua.CLI.Tests.Commands.Settings;

public sealed class ScanNodeCommandSettingsTests
{
    [Fact]
    public void Validate_ServerUrlOnly_ShouldBeValid()
        => new ScanNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840" }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_NegativeObjectDepth_ShouldSayItCantBeNegative()
        => new ScanNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", ObjectDepth = -1 }
            .Validate().Message.Should().Be("--object-depth can't be negative.");

    [Fact]
    public void Validate_NegativeVariableDepth_ShouldSayItCantBeNegative()
        => new ScanNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", VariableDepth = -1 }
            .Validate().Message.Should().Be("--variable-depth can't be negative.");

    [Fact]
    public void Validate_WithoutServerUrl_ShouldSayServerUrlIsNotSet()
        => new ScanNodeCommandSettings()
            .Validate().Message.Should().Be("--server-url is not set.");
}