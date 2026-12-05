namespace Atc.Opc.Ua.Simulation.Layout.Resolving;

/// <summary>
/// The type of a variable or a structure field, looked up from the text in the layout file: either a built-in type,
/// e.g. <c>"Float"</c> becomes the built-in type Float, or one of the layout's data types, e.g.
/// <c>"Motor"</c> becomes the <c>Motor</c> structure.
/// </summary>
internal sealed record AddressSpaceType
{
    private AddressSpaceType(
        BuiltInType? builtInType,
        AddressSpaceDataType? dataType)
    {
        BuiltInType = builtInType;
        DataType = dataType;
    }

    /// <summary>
    /// The built-in type, e.g. Float, when the type is built in.
    /// </summary>
    public BuiltInType? BuiltInType { get; }

    /// <summary>
    /// The layout's data type, e.g. <c>Motor</c>, when the type is one of the layout's own.
    /// </summary>
    public AddressSpaceDataType? DataType { get; }

    /// <summary>
    /// Whether the type is one of the layout's structures, e.g. <c>Motor</c>, whose variables get members.
    /// </summary>
    public bool IsStructure => DataType?.Kind == LayoutDataTypeKind.Structure;

    /// <summary>
    /// The built-in type its values are sent as: its own, e.g. Float; Int32 for an enumeration, e.g. <c>Run</c> as
    /// <c>8</c>; and ExtensionObject for a structure, packed from its fields.
    /// </summary>
    public BuiltInType ValueType
        => BuiltInType ?? (IsStructure ? global::Opc.Ua.BuiltInType.ExtensionObject : global::Opc.Ua.BuiltInType.Int32);

    /// <summary>
    /// The type's name, e.g. <c>Float</c> or <c>Motor</c>.
    /// </summary>
    public string Name
        => DataType?.Name ?? BuiltInType?.ToString() ?? string.Empty;

    /// <summary>
    /// A built-in type, e.g. Float.
    /// </summary>
    /// <param name="builtInType">The built-in type.</param>
    /// <returns>The type.</returns>
    public static AddressSpaceType BuiltIn(BuiltInType builtInType)
        => new(builtInType, dataType: null);

    /// <summary>
    /// One of the layout's data types, e.g. <c>Motor</c>.
    /// </summary>
    /// <param name="dataType">The data type.</param>
    /// <returns>The type.</returns>
    public static AddressSpaceType Of(AddressSpaceDataType dataType)
        => new(builtInType: null, dataType);
}