namespace Atc.Opc.Ua.CLI.Tests.Commands.Settings;

public sealed class SingleNodeCommandSettingsTests
{
    [Fact]
    public void Validate_NodeId_ShouldBeValid()
        => new SingleNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeId = "ns=2;s=Speed" }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_WithoutNodeId_ShouldSayNodeIdIsNotSet()
        => new SingleNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840" }
            .Validate().Message.Should().Be("--node-id is not set.");

    [Fact]
    public void Validate_NegativeVariableReadDepth_ShouldSayItCantBeNegative()
        => new SingleNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeId = "ns=2;s=Speed", NodeVariableReadDepth = -1 }
            .Validate().Message.Should().Be("--node-variable-read-depth can't be negative.");
}