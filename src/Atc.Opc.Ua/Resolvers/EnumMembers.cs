namespace Atc.Opc.Ua.Resolvers;

/// <summary>
/// An enum DataType's members, and whether they came with values of their own (from its DataTypeDefinition or
/// EnumValues), or are numbered 0, 1, 2… by their position (from its EnumStrings).
/// </summary>
/// <param name="Members">The members.</param>
/// <param name="HasEnumValues">Whether the members came with values of their own.</param>
internal sealed record EnumMembers(
    IList<OpcUaEnumMember> Members,
    bool HasEnumValues);