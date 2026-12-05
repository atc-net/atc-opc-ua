namespace Atc.Opc.Ua.Simulation.Layout.Resolving;

/// <summary>
/// Works out the address space of a layout file: every node the server will contain, also the array elements and
/// structure members the simulator creates, with their final NodeIds and their types looked up.
/// </summary>
/// <remarks>
/// <see cref="Resolve"/> is the only way in, and creates an instance for that one layout file, which keeps the looked-up
/// data types in a field, as <see cref="Reading.LayoutFileValidator"/> does.
/// </remarks>
internal sealed class LayoutFileResolver
{
    private readonly LayoutFile layout;

    /// <summary>
    /// The address space's data types by name, e.g. <c>"Motor"</c>, to look up the types of variables and fields.
    /// </summary>
    private readonly Dictionary<string, AddressSpaceDataType> dataTypes = new(StringComparer.Ordinal);

    private LayoutFileResolver(LayoutFile layout)
        => this.layout = layout;

    /// <summary>
    /// Works out the address space of a layout file that <see cref="Reading.LayoutFileReader"/> has read, and so
    /// checked: first the data types, without their fields, so a field can use a type declared further down; then the
    /// fields; then the tree of objects and variables, with the elements and members the simulator creates.
    /// </summary>
    /// <param name="layout">The layout file.</param>
    /// <returns>The address space.</returns>
    public static AddressSpace Resolve(LayoutFile layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var resolver = new LayoutFileResolver(layout);
        resolver.AddDataTypes();
        resolver.AddFields();

        var nodes = layout.Nodes
            .Select(node => resolver.ResolveNode(node, parent: null))
            .ToList();

        var addressSpaceDataTypes = layout.DataTypes
            .Select(dataType => resolver.dataTypes[dataType.Name])
            .ToList();

        return new AddressSpace(layout.Namespaces, addressSpaceDataTypes, nodes);
    }

    /// <summary>
    /// Creates each data type, without its fields yet; a structure gets its encoding node's NodeId, and an enumeration
    /// its <c>EnumValues</c> property's.
    /// </summary>
    private void AddDataTypes()
    {
        foreach (var dataType in layout.DataTypes)
        {
            var kind = dataType.Kind ?? LayoutDataTypeKind.Structure;
            var encodingNodeId = kind == LayoutDataTypeKind.Structure
                ? ToNodeId(LayoutNodeIds.GetEncoding(dataType.NodeId))
                : (NodeId?)null;

            var enumValuesNodeId = kind == LayoutDataTypeKind.Enum
                ? ToNodeId(LayoutNodeIds.GetEnumValues(dataType.NodeId))
                : (NodeId?)null;

            dataTypes[dataType.Name] = new AddressSpaceDataType(
                dataType.Name,
                kind,
                ToNodeId(dataType.NodeId),
                encodingNodeId,
                enumValuesNodeId,
                dataType.Values);
        }
    }

    /// <summary>
    /// Adds the structures' fields, each with its type looked up.
    /// </summary>
    private void AddFields()
    {
        foreach (var structure in layout.DataTypes.Where(t => t.Kind == LayoutDataTypeKind.Structure))
        {
            foreach (var field in structure.Fields)
            {
                dataTypes[structure.Name].AddField(new AddressSpaceField(field.Name, LookUpType(field.Type)));
            }
        }
    }

    /// <summary>
    /// Works out one node of the layout file and everything under it: for an array variable its elements, for a
    /// structure variable its members, and the children written in the file.
    /// </summary>
    private AddressSpaceNode ResolveNode(
        LayoutNode node,
        AddressSpaceNode? parent)
    {
        if (!node.IsVariable)
        {
            var addressSpaceObject = new AddressSpaceNode(
                AddressSpaceNodeKind.Object,
                node.Name,
                ToNodeId(node.NodeId),
                parent,
                dataType: null,
                arrayLength: null,
                initialValue: null,
                AddressSpaceNodeSource.Layout);

            AddChildren(addressSpaceObject, node);
            return addressSpaceObject;
        }

        var type = LookUpType(node.DataType!);
        var variable = new AddressSpaceNode(
            AddressSpaceNodeKind.Variable,
            node.Name,
            ToNodeId(node.NodeId),
            parent,
            type,
            node.ArrayOf?.Count,
            node.InitialValue,
            AddressSpaceNodeSource.Layout)
        {
            IsWritable = node.Writable,
        };

        if (node.ArrayOf is { } array)
        {
            AddElements(variable, node.NodeId, array, type);
        }
        else
        {
            AddMembers(variable, node.NodeId, type);
        }

        AddChildren(variable, node);
        return variable;
    }

    /// <summary>
    /// Adds the children written in the layout file under a node.
    /// </summary>
    private void AddChildren(
        AddressSpaceNode addressSpaceNode,
        LayoutNode node)
    {
        foreach (var child in node.Children)
        {
            addressSpaceNode.AddChild(ResolveNode(child, addressSpaceNode));
        }
    }

    /// <summary>
    /// Adds an array variable's elements, e.g. <c>pump[0]</c> and <c>pump[1]</c>, each with its own initial value, and
    /// with members when the elements are structures.
    /// </summary>
    private void AddElements(
        AddressSpaceNode arrayVariable,
        string arrayNodeId,
        LayoutArray array,
        AddressSpaceType type)
    {
        for (var i = 0; i < array.Count; i++)
        {
            var name = array.ElementName(i);
            var nodeId = LayoutNodeIds.GetChild(arrayNodeId, name);
            var element = new AddressSpaceNode(
                AddressSpaceNodeKind.Variable,
                name,
                ToNodeId(nodeId),
                arrayVariable,
                type,
                arrayLength: null,
                ElementValue(arrayVariable.InitialValue, i),
                AddressSpaceNodeSource.ArrayElement);

            arrayVariable.AddChild(element);
            AddMembers(element, nodeId, type);
        }
    }

    /// <summary>
    /// Adds a structure variable's members, e.g. <c>Speed</c>, each with its field's initial value, and their members in
    /// turn when a field is a structure itself. Does nothing for a variable of any other type.
    /// </summary>
    private void AddMembers(
        AddressSpaceNode variable,
        string variableNodeId,
        AddressSpaceType type)
    {
        if (!type.IsStructure)
        {
            return;
        }

        foreach (var field in type.DataType!.Fields)
        {
            var nodeId = LayoutNodeIds.GetChild(variableNodeId, field.Name);
            var member = new AddressSpaceNode(
                AddressSpaceNodeKind.Variable,
                field.Name,
                ToNodeId(nodeId),
                variable,
                field.Type,
                arrayLength: null,
                MemberValue(variable.InitialValue, field.Name),
                AddressSpaceNodeSource.StructureMember);

            variable.AddChild(member);
            AddMembers(member, nodeId, field.Type);
        }
    }

    /// <summary>
    /// Looks up a type's text, e.g. <c>"Float"</c> gives the built-in type Float, and <c>"Motor"</c> the layout's
    /// <c>Motor</c> structure.
    /// </summary>
    private AddressSpaceType LookUpType(string type)
        => LayoutBuiltInTypes.TryGet(type, out var builtInType)
            ? AddressSpaceType.BuiltIn(builtInType)
            : AddressSpaceType.Of(dataTypes[type]);

    private NodeId ToNodeId(string nodeId)
        => LayoutNodeIds.ToNodeId(nodeId, layout.Namespaces);

    /// <summary>
    /// An array element's initial value: its own from a list, e.g. <c>2.5</c> from <c>[ 1.5, 2.5 ]</c> for element 1,
    /// or the one value given for every element.
    /// </summary>
    private static JsonElement? ElementValue(
        JsonElement? arrayValue,
        int index)
        => arrayValue is { ValueKind: JsonValueKind.Array } list
            ? list[index]
            : arrayValue;

    /// <summary>
    /// A structure member's initial value: its field's value, e.g. <c>0</c> for <c>Speed</c> from
    /// <c>{ "Speed": 0, "Running": false }</c>, or <see langword="null"/> when the structure's value leaves it out.
    /// </summary>
    private static JsonElement? MemberValue(
        JsonElement? structureValue,
        string fieldName)
        => structureValue is { ValueKind: JsonValueKind.Object } value && value.TryGetProperty(fieldName, out var field)
            ? field
            : null;
}