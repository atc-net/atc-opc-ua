namespace Atc.Opc.Ua.CLI.Tests.Commands.Settings;

public sealed class MultiNodeCommandSettingsTests
{
    [Fact]
    public void Validate_NodeIds_ShouldBeValid()
        => new MultiNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeIds = ["ns=2;s=Speed", "ns=2;s=Mode"] }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_WithoutNodeIds_ShouldSayNodeIdIsNotSet()
        => new MultiNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840" }
            .Validate().Message.Should().Be("--node-id is not set.");

    [Fact]
    public void Validate_NegativeVariableReadDepth_ShouldSayItCantBeNegative()
        => new MultiNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeIds = ["ns=2;s=Speed"], NodeVariableReadDepth = -1 }
            .Validate().Message.Should().Be("--node-variable-read-depth can't be negative.");
}