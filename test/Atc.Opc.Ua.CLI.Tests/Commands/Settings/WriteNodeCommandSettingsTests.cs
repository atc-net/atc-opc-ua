namespace Atc.Opc.Ua.CLI.Tests.Commands.Settings;

public sealed class WriteNodeCommandSettingsTests
{
    [Fact]
    public void Validate_NodeIdAndValue_ShouldBeValid()
        => new WriteNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeId = "ns=2;s=Speed", Value = "21.5" }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_EmptyValue_ShouldBeValid()
        => new WriteNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeId = "ns=2;s=Name", Value = string.Empty }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_WithoutValue_ShouldSayValueIsNotSet()
        => new WriteNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeId = "ns=2;s=Speed" }
            .Validate().Message.Should().Be("--value is not set.");

    [Fact]
    public void Validate_WithoutNodeId_ShouldSayNodeIdIsNotSet()
        => new WriteNodeCommandSettings { ServerUrl = "opc.tcp://plc:4840", Value = "21.5" }
            .Validate().Message.Should().Be("--node-id is not set.");
}