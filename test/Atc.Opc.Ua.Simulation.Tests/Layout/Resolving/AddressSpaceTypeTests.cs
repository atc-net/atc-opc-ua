namespace Atc.Opc.Ua.Simulation.Tests.Layout.Resolving;

public sealed class AddressSpaceTypeTests
{
    [Fact]
    public void ValueType_BuiltInType_ShouldBeThatType()
        => AddressSpaceType.BuiltIn(BuiltInType.Float).ValueType.Should().Be(BuiltInType.Float);

    [Fact]
    public void ValueType_Enumeration_ShouldBeInt32()
        => AddressSpaceType.Of(DataType("Mode", LayoutDataTypeKind.Enum)).ValueType.Should().Be(BuiltInType.Int32);

    [Fact]
    public void ValueType_Structure_ShouldBeExtensionObject()
        => AddressSpaceType.Of(DataType("Motor", LayoutDataTypeKind.Structure)).ValueType.Should().Be(BuiltInType.ExtensionObject);

    private static AddressSpaceDataType DataType(
        string name,
        LayoutDataTypeKind kind)
        => new(
            name,
            kind,
            new NodeId(name, 2),
            encodingNodeId: null,
            enumValuesNodeId: null,
            new Dictionary<string, int>(StringComparer.Ordinal));
}