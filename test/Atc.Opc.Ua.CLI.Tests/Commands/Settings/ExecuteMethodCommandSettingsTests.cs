namespace Atc.Opc.Ua.CLI.Tests.Commands.Settings;

public sealed class ExecuteMethodCommandSettingsTests
{
    [Fact]
    public void Validate_NodeIdsAndArguments_ShouldBeValid()
        => new ExecuteMethodCommandSettings { ServerUrl = "opc.tcp://plc:4840", ParentNodeId = "ns=2;s=Line", MethodNodeId = "ns=2;s=Line.Start", Arguments = ["21.5", "8"] }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_WithoutArguments_ShouldBeValid()
        => new ExecuteMethodCommandSettings { ServerUrl = "opc.tcp://plc:4840", ParentNodeId = "ns=2;s=Line", MethodNodeId = "ns=2;s=Line.Stop" }
            .Validate().Successful.Should().BeTrue();

    [Fact]
    public void Validate_WithoutParentNodeId_ShouldSayParentNodeIdIsNotSet()
        => new ExecuteMethodCommandSettings { ServerUrl = "opc.tcp://plc:4840", MethodNodeId = "ns=2;s=Line.Stop" }
            .Validate().Message.Should().Be("--parent-node-id is not set.");

    [Fact]
    public void Validate_WithoutMethodNodeId_ShouldSayMethodNodeIdIsNotSet()
        => new ExecuteMethodCommandSettings { ServerUrl = "opc.tcp://plc:4840", ParentNodeId = "ns=2;s=Line" }
            .Validate().Message.Should().Be("--method-node-id is not set.");
}