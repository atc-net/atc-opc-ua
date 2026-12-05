using ModelTableEntry = Opc.Ua.Export.ModelTableEntry;
using UANodeSet = Opc.Ua.Export.UANodeSet;

namespace Atc.Opc.Ua.Simulation.Layout.NodeSet;

/// <summary>
/// Builds the NodeSet of an address space: the OPC UA document the server loads its nodes from. It holds the data
/// types, objects and variables, but no values; the simulator writes those once the server runs.
/// </summary>
/// <remarks>
/// The builder creates the server's nodes from the address space, and the OPC UA stack exports them into the NodeSet.
/// The stack numbers the NodeSet's namespaces its own way, from <c>ns=1</c>, and the server numbers them back when it
/// loads the NodeSet. <see cref="Build"/> is the only way in, and creates an instance for that one address space, as
/// <see cref="Resolving.LayoutFileResolver"/> does.
/// </remarks>
/// <example>
/// The element <c>pump[0]</c> of an array <c>pump</c>, once the NodeSet is written as XML: its layout NodeId
/// <c>ns=2;s=Line.pump.pump[0]</c> is <c>ns=1</c> in the NodeSet, and it's a component of <c>pump</c>:
/// <code>
/// &lt;UAVariable NodeId="ns=1;s=Line.pump.pump[0]" BrowseName="1:pump[0]" DataType="ns=1;s=MotorType"&gt;
///   &lt;DisplayName&gt;pump[0]&lt;/DisplayName&gt;
///   &lt;References&gt;
///     &lt;Reference ReferenceType="i=47" IsForward="false"&gt;ns=1;s=Line.pump&lt;/Reference&gt;
///     &lt;Reference ReferenceType="i=40"&gt;i=63&lt;/Reference&gt;
///   &lt;/References&gt;
/// &lt;/UAVariable&gt;
/// </code>
/// </example>
internal sealed class NodeSetBuilder
{
    /// <summary>
    /// A stand-in for the server's own namespace, <c>ns=1</c>, in the namespace table the builder numbers its nodes
    /// with, so the layout's namespaces start at <c>ns=2</c>, as in the layout and on the server.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A namespace number is a position in a table, and position 1 belongs to the server's own namespace. The builder
    /// runs before there's a server and doesn't know that namespace's URI, so this URI holds its place. Then each node
    /// keeps the NodeId it has in the layout, e.g. <c>ns=2;s=Line</c>:
    /// </para>
    /// <code>
    /// 0  http://opcfoundation.org/UA/   OPC UA's own
    /// 1  this placeholder               the server's own, on the server
    /// 2  urn:atc:sim:plant              the layout's first namespace
    /// </code>
    /// <para>
    /// Without it, <c>urn:atc:sim:plant</c> would be at position 1, and <c>ns=2;s=Line</c> would point at an empty one.
    /// </para>
    /// <para>
    /// It never reaches the NodeSet. The NodeSet lists only the layout's namespaces and numbers them its own way, from
    /// <c>ns=1</c>, so <c>ns=2;s=Line</c> is written as <c>ns=1;s=Line</c>. No node of a layout is in <c>ns=1</c>, so
    /// the export has no reason to add this URI. When the server loads the NodeSet, it looks each number up by its URI
    /// and gives the node the server's own number: its own namespace is <c>ns=1</c> and the layout's follow, so
    /// <c>ns=2;s=Line</c> in the layout is <c>ns=2;s=Line</c> for a client.
    /// </para>
    /// </remarks>
    private const string ServerNamespacePlaceholder = "urn:atc:opc-ua:simulation:server-namespace-placeholder";

    /// <summary>
    /// The version the NodeSet gives each of the layout's namespaces in its <c>&lt;Models&gt;</c>, which OPC UA
    /// requires; a layout has no version of its own, so each one is <c>1.0.0</c>.
    /// </summary>
    private const string ModelVersion = "1.0.0";

    private readonly AddressSpace addressSpace;

    /// <summary>
    /// What the OPC UA stack needs to export the nodes: mainly the namespace table they're numbered with, see
    /// <see cref="ServerNamespacePlaceholder"/>. <see cref="Export"/> renumbers each node with it, and encodes the
    /// <c>EnumValues</c> values with it.
    /// </summary>
    private readonly SystemContext context;

    /// <summary>
    /// The nodes, in the order they're exported: each data type with its encoding or <c>EnumValues</c>, then each
    /// object and variable before its children.
    /// </summary>
    private readonly List<NodeState> nodes = [];

    private NodeSetBuilder(
        AddressSpace addressSpace,
        ITelemetryContext telemetry)
    {
        this.addressSpace = addressSpace;
        context = new SystemContext(telemetry)
        {
            NamespaceUris = CreateNamespaceTable(addressSpace.Namespaces),
        };
    }

    /// <summary>
    /// Builds the NodeSet of an address space: first the data types, then the objects and variables.
    /// </summary>
    /// <param name="addressSpace">The address space.</param>
    /// <param name="telemetry">The OPC UA stack's telemetry, for its logging.</param>
    /// <returns>The NodeSet, which <see cref="UANodeSet.Write"/> writes as XML.</returns>
    public static UANodeSet Build(
        AddressSpace addressSpace,
        ITelemetryContext telemetry)
    {
        ArgumentNullException.ThrowIfNull(addressSpace);
        ArgumentNullException.ThrowIfNull(telemetry);

        var builder = new NodeSetBuilder(addressSpace, telemetry);
        builder.AddDataTypes();
        builder.AddObjectsAndVariables();

        return builder.Export();
    }

    /// <summary>
    /// Creates the namespace table the nodes are numbered with: OPC UA's own as <c>ns=0</c>, a placeholder for the
    /// server's as <c>ns=1</c>, then the layout's, from <c>ns=2</c>.
    /// </summary>
    /// <param name="namespaces">The layout's namespace URIs, in order, e.g. <c>[ "urn:atc:sim:plant" ]</c>.</param>
    /// <returns>The table, e.g. <c>ns=2</c> for <c>urn:atc:sim:plant</c>.</returns>
    private static NamespaceTable CreateNamespaceTable(
        IReadOnlyList<string> namespaces)
    {
        var table = new NamespaceTable();
        table.Append(ServerNamespacePlaceholder);

        foreach (var namespaceUri in namespaces)
        {
            table.Append(namespaceUri);
        }

        return table;
    }

    /// <summary>
    /// Gets the NodeId of a type, e.g. <c>i=10</c> for the built-in type Float, or the layout's NodeId for its own data
    /// type, e.g. <c>ns=2;s=MotorType</c>.
    /// </summary>
    /// <param name="type">
    /// A variable's or a field's type, e.g. the built-in type Float, or the layout's <c>Motor</c>.
    /// </param>
    /// <returns>The type's NodeId.</returns>
    private static NodeId GetDataTypeId(AddressSpaceType type)
        => type.DataType is { } dataType
            ? dataType.NodeId
            : TypeInfo.GetDataTypeId(new TypeInfo(type.BuiltInType!.Value, ValueRanks.Scalar));

    /// <summary>
    /// Creates a namespace's entry in the NodeSet's <c>&lt;Models&gt;</c>, its header that says which namespaces it
    /// defines nodes in, and what each one needs first: here only OPC UA's own, which every server has.
    /// </summary>
    /// <example>
    /// <code>
    /// &lt;Model ModelUri="urn:atc:sim:plant" Version="1.0.0"&gt;
    ///   &lt;RequiredModel ModelUri="http://opcfoundation.org/UA/" /&gt;
    /// &lt;/Model&gt;
    /// </code>
    /// </example>
    /// <param name="namespaceUri">One of the layout's namespace URIs, e.g. <c>urn:atc:sim:plant</c>.</param>
    /// <returns>The entry.</returns>
    private static ModelTableEntry CreateModel(string namespaceUri)
        => new()
        {
            ModelUri = namespaceUri,
            Version = ModelVersion,
            RequiredModel = [new ModelTableEntry { ModelUri = Namespaces.OpcUa }],
        };

    /// <summary>
    /// Adds the data types: a structure with its fields and its encoding node, an enumeration with its values and its
    /// <c>EnumValues</c> property.
    /// </summary>
    private void AddDataTypes()
    {
        foreach (var dataType in addressSpace.DataTypes)
        {
            if (dataType.Kind == LayoutDataTypeKind.Structure)
            {
                AddStructure(dataType);
            }
            else
            {
                AddEnumeration(dataType);
            }
        }
    }

    /// <summary>
    /// Adds a structure, e.g. <c>Motor</c>: a subtype of OPC UA's Structure, with its fields in its definition, and its
    /// encoding node, which clients find through the structure's <c>HasEncoding</c> reference.
    /// </summary>
    /// <remarks>
    /// A structure's value travels as bytes, wrapped with the NodeId of its encoding rather than of the structure. A
    /// client that reads <c>pump[0]</c> gets bytes marked <c>ns=2;s=MotorType.DefaultBinary</c>, follows that node back
    /// to <c>Motor</c>, and unpacks the bytes with <c>Motor</c>'s fields, in order.
    /// </remarks>
    /// <param name="dataType">
    /// The structure, e.g. <c>Motor</c> with its fields <c>Speed</c> and <c>lastStart</c>.
    /// </param>
    private void AddStructure(AddressSpaceDataType dataType)
    {
        var encodingNodeId = dataType.EncodingNodeId!.Value;
        var definition = new StructureDefinition
        {
            BaseDataType = DataTypeIds.Structure,
            DefaultEncodingId = encodingNodeId,
            StructureType = StructureType.Structure,
            Fields =
            [
                .. dataType.Fields.Select(field => new StructureField
                {
                    Name = field.Name,
                    DataType = GetDataTypeId(field.Type),
                    ValueRank = ValueRanks.Scalar,
                })
            ],
        };

        var structure = CreateDataType(dataType, DataTypeIds.Structure, new ExtensionObject(definition));
        structure.AddReference(ReferenceTypeIds.HasEncoding, isInverse: false, encodingNodeId);
        nodes.Add(structure);

        nodes.Add(new BaseObjectState(parent: null)
        {
            NodeId = encodingNodeId,
            BrowseName = new QualifiedName(BrowseNames.DefaultBinary),
            DisplayName = new LocalizedText(BrowseNames.DefaultBinary),
            TypeDefinitionId = ObjectTypeIds.DataTypeEncodingType,
        });
    }

    /// <summary>
    /// Adds an enumeration, e.g. <c>OperatingState</c>: a subtype of OPC UA's Enumeration, with its values both in its
    /// definition and in its <c>EnumValues</c> property, as a PLC has them, e.g. <c>Stop</c> = 4 and <c>Run</c> = 8.
    /// </summary>
    /// <remarks>
    /// The two hold the same values in two forms, because a client may read either: the definition is read as the
    /// data type's <c>DataTypeDefinition</c> attribute, and <c>EnumValues</c> is a property node of its own, which is
    /// read like a variable.
    /// </remarks>
    /// <param name="dataType">
    /// The enumeration, e.g. <c>OperatingState</c> with its values <c>Stop</c> and <c>Run</c>.
    /// </param>
    private void AddEnumeration(AddressSpaceDataType dataType)
    {
        var enumValuesNodeId = dataType.EnumValuesNodeId!.Value;
        var definition = new EnumDefinition
        {
            Fields =
            [
                .. dataType.Values.Select(value => new EnumField
                {
                    Name = value.Key,
                    Value = value.Value,
                })
            ],
        };

        var enumeration = CreateDataType(dataType, DataTypeIds.Enumeration, new ExtensionObject(definition));
        enumeration.AddReference(ReferenceTypeIds.HasProperty, isInverse: false, enumValuesNodeId);
        nodes.Add(enumeration);

        var enumValues = dataType.Values
            .Select(value => new ExtensionObject(new EnumValueType
            {
                Value = value.Value,
                DisplayName = new LocalizedText(value.Key),
            }))
            .ToArray();

        var property = new PropertyState(parent: null)
        {
            NodeId = enumValuesNodeId,
            BrowseName = new QualifiedName(BrowseNames.EnumValues),
            DisplayName = new LocalizedText(BrowseNames.EnumValues),
            TypeDefinitionId = VariableTypeIds.PropertyType,
            DataType = DataTypeIds.EnumValueType,
            ValueRank = ValueRanks.OneDimension,
            AccessLevel = AccessLevels.CurrentRead,
            UserAccessLevel = AccessLevels.CurrentRead,
            Value = new Variant(enumValues),
        };

        property.AddReference(ReferenceTypeIds.HasProperty, isInverse: true, dataType.NodeId);
        nodes.Add(property);
    }

    /// <summary>
    /// Creates a data type node, e.g. <c>Motor</c>. Its browse name, the name a client sees when it browses, carries
    /// the number of its NodeId's namespace, e.g. <c>2:Motor</c>, so the same name in two namespaces stays apart.
    /// </summary>
    /// <param name="dataType">The layout's data type, e.g. <c>Motor</c>: its name and its NodeId.</param>
    /// <param name="baseTypeId">
    /// The OPC UA data type it's a kind of, like a base class in C#, which OPC UA calls its super type: Structure
    /// (<c>i=22</c>) for a structure, or Enumeration (<c>i=29</c>) for an enum. A client reads it to tell what kind of
    /// data type <c>Motor</c> is. In the XML it's the <c>HasSubtype</c> reference that points back at it, e.g.
    /// <c>&lt;Reference ReferenceType="i=45" IsForward="false"&gt;i=22&lt;/Reference&gt;</c>.
    /// </param>
    /// <param name="definition">
    /// What the data type contains, for clients: a structure's fields and their types, e.g. <c>Speed</c> is a Float, or
    /// an enum's names and numbers, e.g. <c>Run</c> = 8. In the XML it's the <c>&lt;Definition&gt;</c> element.
    /// </param>
    /// <returns>The data type node.</returns>
    private static DataTypeState CreateDataType(
        AddressSpaceDataType dataType,
        NodeId baseTypeId,
        ExtensionObject definition)
        => new()
        {
            NodeId = dataType.NodeId,
            BrowseName = new QualifiedName(dataType.Name, dataType.NodeId.NamespaceIndex),
            DisplayName = new LocalizedText(dataType.Name),
            SuperTypeId = baseTypeId,
            DataTypeDefinition = definition,
        };

    /// <summary>
    /// Adds every object and variable, each one before its children, and hangs each one under its parent: a top-level
    /// node under the server's Objects folder, with an <c>Organizes</c> reference, as a folder holds a file, and any
    /// other node under its parent object or variable, with a <c>HasComponent</c> reference, as a part of it.
    /// </summary>
    /// <remarks>
    /// The reference is put on the child and points back at its parent, an inverse reference, e.g.
    /// <c>&lt;Reference ReferenceType="i=35" IsForward="false"&gt;i=85&lt;/Reference&gt;</c> on <c>Line</c>. A
    /// top-level node needs it that way, since the Objects folder isn't in the NodeSet, and every other node does the
    /// same, so each node carries its own place in the tree. The server adds the matching reference from the parent
    /// when it loads the NodeSet, so a client browses from the parent down.
    /// </remarks>
    private void AddObjectsAndVariables()
    {
        foreach (var node in addressSpace.AllNodes())
        {
            NodeState state = node.Kind == AddressSpaceNodeKind.Object
                ? CreateObject(node)
                : CreateVariable(node);

            if (node.Parent is { } parent)
            {
                state.AddReference(ReferenceTypeIds.HasComponent, isInverse: true, parent.NodeId);
            }
            else
            {
                state.AddReference(ReferenceTypeIds.Organizes, isInverse: true, ObjectIds.ObjectsFolder);
            }

            nodes.Add(state);
        }
    }

    /// <summary>
    /// Creates an object, e.g. <c>Line</c>, of OPC UA's plain object type, <c>BaseObjectType</c> (<c>i=58</c>), which
    /// gives it no children of its own: only the ones the layout gives it.
    /// </summary>
    /// <param name="node">An object of the address space, e.g. <c>Line</c>.</param>
    /// <returns>The object node.</returns>
    private static BaseObjectState CreateObject(AddressSpaceNode node)
        => new(parent: null)
        {
            NodeId = node.NodeId,
            BrowseName = new QualifiedName(node.Name, node.NodeId.NamespaceIndex),
            DisplayName = new LocalizedText(node.Name),
            TypeDefinitionId = ObjectTypeIds.BaseObjectType,
        };

    /// <summary>
    /// Creates a variable, e.g. <c>pump</c>, of OPC UA's plain variable type, <c>BaseDataVariableType</c>
    /// (<c>i=63</c>): its data type, an array's length, and read-only for clients, unless the layout makes it writable.
    /// It has no value yet; the simulator writes one once the server runs.
    /// </summary>
    /// <param name="node">A variable of the address space, e.g. <c>pump</c>, an array of 2 <c>Motor</c>s.</param>
    /// <returns>The variable node.</returns>
    private static BaseDataVariableState CreateVariable(AddressSpaceNode node)
    {
        var accessLevel = node.IsWritable ? AccessLevels.CurrentReadOrWrite : AccessLevels.CurrentRead;

        var variable = new BaseDataVariableState(parent: null)
        {
            NodeId = node.NodeId,
            BrowseName = new QualifiedName(node.Name, node.NodeId.NamespaceIndex),
            DisplayName = new LocalizedText(node.Name),
            TypeDefinitionId = VariableTypeIds.BaseDataVariableType,
            DataType = GetDataTypeId(node.DataType!),
            ValueRank = node.ArrayLength is null ? ValueRanks.Scalar : ValueRanks.OneDimension,
            AccessLevel = accessLevel,
            UserAccessLevel = accessLevel,
        };

        if (node.ArrayLength is { } length)
        {
            variable.ArrayDimensions = new[] { (uint)length };
        }

        return variable;
    }

    /// <summary>
    /// Exports every node into a NodeSet with the layout's namespaces, in order, and a model for each. The OPC UA stack
    /// writes each node in the NodeSet's own numbering, e.g. <c>ns=2;s=Line</c> as <c>ns=1;s=Line</c>, see
    /// <see cref="ServerNamespacePlaceholder"/>.
    /// </summary>
    /// <returns>The NodeSet.</returns>
    private UANodeSet Export()
    {
        var nodeSet = new UANodeSet
        {
            NamespaceUris = [.. addressSpace.Namespaces],
            Models = [.. addressSpace.Namespaces.Select(CreateModel)],
        };

        foreach (var node in nodes)
        {
            nodeSet.Export(context, node);
        }

        return nodeSet;
    }
}