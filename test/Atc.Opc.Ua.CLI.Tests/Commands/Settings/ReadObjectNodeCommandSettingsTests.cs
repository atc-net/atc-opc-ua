namespace Atc.Opc.Ua.CLI.Tests.Commands.Settings;

public sealed class ReadObjectNodeCommandSettingsTests
{
    [Fact]
    public void Validate_NodeId_ShouldBeValid()
        => new ReadObjectNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeId = "ns=2;s=Line" }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_WithoutNodeId_ShouldSayNodeIdIsNotSet()
        => new ReadObjectNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840" }
            .Validate().Message.Should().Be("--node-id is not set.");

    [Fact]
    public void Validate_NegativeObjectReadDepth_ShouldSayItCantBeNegative()
        => new ReadObjectNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeId = "ns=2;s=Line", NodeObjectReadDepth = -1 }
            .Validate().Message.Should().Be("--node-object-read-depth can't be negative.");

    [Fact]
    public void Validate_NegativeVariableReadDepth_ShouldSayItCantBeNegative()
        => new ReadObjectNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeId = "ns=2;s=Line", NodeVariableReadDepth = -1 }
            .Validate().Message.Should().Be("--node-variable-read-depth can't be negative.");
}