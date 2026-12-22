namespace Atc.Opc.Ua.Contracts.Tests;

public sealed class OpcUaDataTypeTests
{
    [Fact]
    public void ToString_ShouldGiveItsIdItsNameItsKindAndWhetherItsAnArray()
        => new OpcUaDataType
            {
                NodeId = "i=10",
                Name = "Float",
                DisplayName = "Float",
                IdentifierType = "Numeric",
                Identifier = "10",
                Kind = OpcUaTypeKind.Primitive,
            }
            .ToString()
            .Should().Be("NodeId: i=10, Name: Float, IdentifierType: Numeric, Identifier: 10, Kind: Primitive, IsArray: False");
}