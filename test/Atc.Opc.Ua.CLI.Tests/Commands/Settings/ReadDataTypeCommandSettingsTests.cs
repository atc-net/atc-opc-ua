namespace Atc.Opc.Ua.CLI.Tests.Commands.Settings;

public sealed class ReadDataTypeCommandSettingsTests
{
    [Fact]
    public void Validate_NodeId_ShouldBeValid()
        => new ReadDataTypeCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeId = "ns=2;s=ModeType" }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_WithoutNodeId_ShouldSayNodeIdIsNotSet()
        => new ReadDataTypeCommandSettings { ServerUrl = "opc.tcp://plc:4840" }
            .Validate().Message.Should().Be("--node-id is not set.");
}