namespace Atc.Opc.Ua.Simulation.Values;

/// <summary>
/// Writes every variable's value at start: the layout's value, or its type's default, with the same SourceTimestamp
/// for all. A structure's value is packed from its members' values, and an array's value from its elements' values.
/// </summary>
/// <example>
/// For an array <c>slot</c> of two <c>Slot</c> structures, the members are written first, e.g. <c>slot[0].deviceId</c>;
/// then each element, packed from its members; then <c>slot</c>, from its two elements.
/// </example>
internal static class InitialValueWriter
{
    /// <summary>
    /// Writes every variable's value at start.
    /// </summary>
    /// <param name="addressSpace">The layout's address space.</param>
    /// <param name="findVariable">Finds the server's node of a variable by its NodeId.</param>
    /// <param name="context">The server's context, for the nodes.</param>
    /// <param name="sourceTimestamp">The SourceTimestamp of every value, e.g. the time the server starts.</param>
    public static void Write(
        AddressSpace addressSpace,
        Func<NodeId, BaseVariableState> findVariable,
        ISystemContext context,
        DateTimeUtc sourceTimestamp)
    {
        ArgumentNullException.ThrowIfNull(addressSpace);
        ArgumentNullException.ThrowIfNull(findVariable);
        ArgumentNullException.ThrowIfNull(context);

        var messageContext = ServiceMessageContext.CreateEmpty(context.Telemetry);
        var written = new Dictionary<AddressSpaceNode, BaseVariableState>();

        // Every node comes after the nodes under it, so a structure or an array is made from values already written
        foreach (var node in addressSpace.AllNodes().Reverse())
        {
            if (node.Kind != AddressSpaceNodeKind.Variable)
            {
                continue;
            }

            var variable = findVariable(node.NodeId);
            variable.Value = GetValue(node, child => written[child].Value, messageContext);
            variable.Timestamp = sourceTimestamp;
            variable.StatusCode = StatusCodes.Good;

            // Tells the server the value changed, so clients subscribed to it are sent the new value
            variable.ClearChangeMasks(context, includeChildren: false);
            written.Add(node, variable);
        }
    }

    /// <summary>
    /// A variable's value at start: an array's from its elements' values, a structure's packed from its members'
    /// values, and any other from the layout.
    /// </summary>
    private static Variant GetValue(
        AddressSpaceNode variable,
        Func<AddressSpaceNode, Variant> writtenValue,
        IServiceMessageContext messageContext)
    {
        var type = variable.DataType!;

        if (variable.ArrayLength is not null)
        {
            var elements = variable.Children
                .Where(child => child.Source == AddressSpaceNodeSource.ArrayElement)
                .Select(writtenValue)
                .ToList();

            return GetArrayValue(type, elements);
        }

        return type.IsStructure
            ? new Variant(StructureEncoder.Encode(variable, writtenValue, messageContext))
            : LayoutValueConverter.Convert(type, variable.InitialValue);
    }

    /// <summary>
    /// An array's value from its elements' values, as an array of the elements' type, e.g. Float[] for an array of
    /// Floats, Int32[] for an array of an enumeration, and ExtensionObject[] for an array of structures.
    /// </summary>
    private static Variant GetArrayValue(
        AddressSpaceType type,
        List<Variant> elements)
        => type.ValueType switch
        {
            BuiltInType.Boolean => new Variant(elements.ToArrayOf(element => element.GetBoolean())),
            BuiltInType.SByte => new Variant(elements.ToArrayOf(element => element.GetSByte())),
            BuiltInType.Byte => new Variant(elements.ToArrayOf(element => element.GetByte())),
            BuiltInType.Int16 => new Variant(elements.ToArrayOf(element => element.GetInt16())),
            BuiltInType.UInt16 => new Variant(elements.ToArrayOf(element => element.GetUInt16())),
            BuiltInType.Int32 => new Variant(elements.ToArrayOf(element => element.GetInt32())),
            BuiltInType.UInt32 => new Variant(elements.ToArrayOf(element => element.GetUInt32())),
            BuiltInType.Int64 => new Variant(elements.ToArrayOf(element => element.GetInt64())),
            BuiltInType.UInt64 => new Variant(elements.ToArrayOf(element => element.GetUInt64())),
            BuiltInType.Float => new Variant(elements.ToArrayOf(element => element.GetFloat())),
            BuiltInType.Double => new Variant(elements.ToArrayOf(element => element.GetDouble())),
            BuiltInType.String => new Variant(elements.ToArrayOf(element => element.GetString())),
            BuiltInType.DateTime => new Variant(elements.ToArrayOf(element => element.GetDateTime())),
            BuiltInType.ExtensionObject => new Variant(elements.ToArrayOf(element => element.GetExtensionObject())),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type.Name, "A layout has no values of this type."),
        };
}