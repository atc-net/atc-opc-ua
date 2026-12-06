namespace Atc.Opc.Ua.Protocol.Mappers;

/// <summary>
/// An input argument a method takes, as the server describes it in the method's InputArguments property.
/// </summary>
/// <param name="Name">The argument's name, e.g. <c>a</c>; empty when the server gives none.</param>
/// <param name="BuiltInType">
/// The built-in type of the argument's data type, e.g. <see cref="BuiltInType.Float"/>; <see cref="BuiltInType.Enumeration"/>
/// for an enum, <see cref="BuiltInType.ExtensionObject"/> for a structure.
/// </param>
/// <param name="IsArray">Whether the argument is an array.</param>
internal sealed record MethodInputArgument(
    string Name,
    BuiltInType BuiltInType,
    bool IsArray);