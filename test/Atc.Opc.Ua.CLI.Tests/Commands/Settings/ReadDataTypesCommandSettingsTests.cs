namespace Atc.Opc.Ua.CLI.Tests.Commands.Settings;

public sealed class ReadDataTypesCommandSettingsTests
{
    [Fact]
    public void Validate_NodeIds_ShouldBeValid()
        => new ReadDataTypesCommandSettings { ServerUrl = "opc.tcp://plc:4840", NodeIds = ["ns=2;s=ModeType", "ns=2;s=PairType"] }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_WithoutNodeIds_ShouldSayNodeIdIsNotSet()
        => new ReadDataTypesCommandSettings { ServerUrl = "opc.tcp://plc:4840" }
            .Validate().Message.Should().Be("--node-id is not set.");
}