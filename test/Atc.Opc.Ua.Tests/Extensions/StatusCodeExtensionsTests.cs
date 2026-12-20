namespace Atc.Opc.Ua.Tests.Extensions;

public sealed class StatusCodeExtensionsTests
{
    [Fact]
    public void ToText_KnownStatusCode_ShouldReturnItsName()
        => StatusCodes.BadNodeIdUnknown.ToText().Should().Be("BadNodeIdUnknown");

    [Fact]
    public void ToText_UnknownStatusCode_ShouldReturnItsNumberInHex()
        => new StatusCode(0xBFFF0000).ToText().Should().Be("0xBFFF0000");
}