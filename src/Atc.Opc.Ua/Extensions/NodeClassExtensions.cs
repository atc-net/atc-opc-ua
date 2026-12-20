namespace Atc.Opc.Ua.Extensions;

internal static class NodeClassExtensions
{
    /// <summary>
    /// The node class as <see cref="NodeClassType"/>, or <see cref="NodeClassType.Unspecified"/> for a value that isn't
    /// one of OPC UA's node classes.
    /// </summary>
    /// <param name="nodeClass">The node class.</param>
    /// <returns>The node class type.</returns>
    public static NodeClassType ToNodeClassType(this NodeClass nodeClass)
        => nodeClass switch
        {
            NodeClass.Object => NodeClassType.Object,
            NodeClass.Variable => NodeClassType.Variable,
            NodeClass.Method => NodeClassType.Method,
            NodeClass.ObjectType => NodeClassType.ObjectType,
            NodeClass.VariableType => NodeClassType.VariableType,
            NodeClass.ReferenceType => NodeClassType.ReferenceType,
            NodeClass.DataType => NodeClassType.DataType,
            NodeClass.View => NodeClassType.View,
            _ => NodeClassType.Unspecified,
        };
}