namespace Atc.Opc.Ua.Simulation.Tests.Server;

public sealed class ServerNamespaceCheckTests
{
    private const string OpcUa = "http://opcfoundation.org/UA/";

    private const string ServerOwn = "urn:PC-1:Atc.Opc.Ua.Simulation";

    [Fact]
    public void GetMisnumbered_SameOrderFromTwo_ShouldBeEmpty()
        => ServerNamespaceCheck
            .GetMisnumbered(["urn:plant", "urn:line"], [OpcUa, ServerOwn, "urn:plant", "urn:line"])
            .Should().BeEmpty();

    [Fact]
    public void GetMisnumbered_MoreNamespacesAfterTheLayouts_ShouldBeEmpty()
        => ServerNamespaceCheck
            .GetMisnumbered(["urn:plant"], [OpcUa, ServerOwn, "urn:plant", "urn:atc:opc-ua:simulation"])
            .Should().BeEmpty();

    [Fact]
    public void GetMisnumbered_AnotherNamespaceBeforeTheLayouts_ShouldNameEachShiftedOne()
        => ServerNamespaceCheck
            .GetMisnumbered(["urn:plant", "urn:line"], [OpcUa, ServerOwn, "urn:other", "urn:plant", "urn:line"])
            .Should().Equal(
                "'urn:plant' is ns=3 on the server, not ns=2 as in the layout",
                "'urn:line' is ns=4 on the server, not ns=3 as in the layout");

    [Fact]
    public void GetMisnumbered_SwappedOrder_ShouldNameBoth()
        => ServerNamespaceCheck
            .GetMisnumbered(["urn:plant", "urn:line"], [OpcUa, ServerOwn, "urn:line", "urn:plant"])
            .Should().Equal(
                "'urn:plant' is ns=3 on the server, not ns=2 as in the layout",
                "'urn:line' is ns=2 on the server, not ns=3 as in the layout");

    [Fact]
    public void GetMisnumbered_NamespaceNotOnTheServer_ShouldSaySo()
        => ServerNamespaceCheck
            .GetMisnumbered(["urn:plant", "urn:line"], [OpcUa, ServerOwn, "urn:plant"])
            .Should().Equal("'urn:line' isn't on the server, though the layout has it as ns=3");

    [Fact]
    public void GetMisnumbered_DifferentCase_ShouldNotMatch()
        => ServerNamespaceCheck
            .GetMisnumbered(["urn:Plant"], [OpcUa, ServerOwn, "urn:plant"])
            .Should().Equal("'urn:Plant' isn't on the server, though the layout has it as ns=2");
}