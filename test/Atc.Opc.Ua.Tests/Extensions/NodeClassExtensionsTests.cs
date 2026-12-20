namespace Atc.Opc.Ua.Tests.Extensions;

public sealed class NodeClassExtensionsTests
{
    [Theory]
    [InlineData(NodeClass.Unspecified, NodeClassType.Unspecified)]
    [InlineData(NodeClass.Object, NodeClassType.Object)]
    [InlineData(NodeClass.Variable, NodeClassType.Variable)]
    [InlineData(NodeClass.Method, NodeClassType.Method)]
    [InlineData(NodeClass.ObjectType, NodeClassType.ObjectType)]
    [InlineData(NodeClass.VariableType, NodeClassType.VariableType)]
    [InlineData(NodeClass.ReferenceType, NodeClassType.ReferenceType)]
    [InlineData(NodeClass.DataType, NodeClassType.DataType)]
    [InlineData(NodeClass.View, NodeClassType.View)]
    public void ToNodeClassType_NodeClass_ShouldBeTheNodeClassTypeOfTheSameName(
        NodeClass nodeClass,
        NodeClassType expected)
        => nodeClass.ToNodeClassType().Should().Be(expected);

    [Fact]
    public void ToNodeClassType_UnknownValue_ShouldBeUnspecified()
        => ((NodeClass)3).ToNodeClassType().Should().Be(NodeClassType.Unspecified);
}