using static Atc.Opc.Ua.Simulation.Layout.Reading.LayoutJsonPaths;

namespace Atc.Opc.Ua.Simulation.Layout.Reading;

/// <summary>
/// Checks a layout before a server is built from it, so a mistake shows as a clear error instead of a wrong address
/// space. It finds every error in one go, and each names its place in the JSON, e.g.
/// <c>$.nodes[0].children[1].dataType: 'Floatt' is neither a built-in type … nor a name in dataTypes.</c>
/// </summary>
/// <remarks>
/// <see cref="Validate"/> is the only way in. It creates an instance for that one check, which keeps what it has seen
/// so far (the data types, the NodeIds, the errors) in fields, instead of passing them to every method. Nothing is
/// shared between two checks.
/// </remarks>
internal sealed class LayoutFileValidator
{
    private readonly LayoutFile layout;

    /// <summary>
    /// The errors found so far.
    /// </summary>
    private readonly List<SimulationFileError> errors = [];

    /// <summary>
    /// The layout's data types by name, e.g. <c>"Motor"</c>, to resolve the types of variables and fields.
    /// </summary>
    private readonly Dictionary<string, LayoutDataType> dataTypes = new(StringComparer.Ordinal);

    /// <summary>
    /// Where each data type is declared, e.g. <c>"Motor"</c> → <c>$.dataTypes[1]</c>, for the errors that point at it.
    /// </summary>
    private readonly Dictionary<string, string> dataTypePaths = new(StringComparer.Ordinal);

    /// <summary>
    /// Every NodeId so far, by its key from <see cref="LayoutNodeIds.Check"/>, and what uses it, e.g.
    /// <c>"2|s=Line.pump.pump[1]"</c> → <c>$.nodes[0] (element pump[1])</c>. A second node with the same NodeId is an
    /// error that names the first.
    /// </summary>
    private readonly Dictionary<string, string> nodeIdOwners = new(StringComparer.Ordinal);

    /// <summary>
    /// The structures that contain themselves, e.g. <c>A</c> with a field of type <c>B</c>, which has a field of type
    /// <c>A</c>. Each is reported once, and isn't expanded into members, which would never end.
    /// </summary>
    private readonly HashSet<string> structuresInCycles = new(StringComparer.Ordinal);

    private LayoutFileValidator(LayoutFile layout)
        => this.layout = layout;

    /// <summary>
    /// Checks a layout, in three steps: the namespaces first, as every NodeId is checked against them; then the data
    /// types, as every variable is checked against them; then the tree of objects and variables.
    /// </summary>
    /// <param name="layout">The layout.</param>
    /// <returns>The errors; empty when the layout is valid.</returns>
    public static IReadOnlyList<SimulationFileError> Validate(LayoutFile layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var validator = new LayoutFileValidator(layout);
        validator.ValidateNamespaces();
        validator.ValidateDataTypes();
        validator.ValidateNodes(layout.Nodes, NodesPath, parent: null);
        return validator.errors;
    }

    /// <summary>
    /// Checks the namespaces: there's at least one, and none is empty, listed twice, or OPC UA's own, which is always
    /// <c>ns=0</c> and would move every namespace after it.
    /// </summary>
    private void ValidateNamespaces()
    {
        if (layout.Namespaces.Count == 0)
        {
            Error(NamespacesPath, "at least one namespace is needed, e.g. \"urn:atc:sim:plant\"");
            return;
        }

        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < layout.Namespaces.Count; i++)
        {
            var uri = layout.Namespaces[i];
            if (string.IsNullOrWhiteSpace(uri))
            {
                Error(Item(NamespacesPath, i), "is empty");
            }
            else if (string.Equals(uri, Namespaces.OpcUa, StringComparison.Ordinal))
            {
                Error(Item(NamespacesPath, i), $"'{uri}' is OPC UA's own namespace (ns=0); list only the layout's own");
            }
            else if (!seen.TryAdd(uri, i))
            {
                Error(Item(NamespacesPath, i), $"'{uri}' is already at {Item(NamespacesPath, seen[uri])}");
            }
        }
    }

    /// <summary>
    /// Checks the data types in three passes: each data type on its own; then the structures' fields, in a pass of
    /// their own because a field may use a type declared further down; then whether a structure contains itself.
    /// </summary>
    private void ValidateDataTypes()
    {
        for (var i = 0; i < layout.DataTypes.Count; i++)
        {
            ValidateDataType(layout.DataTypes[i], Item(DataTypesPath, i));
        }

        for (var i = 0; i < layout.DataTypes.Count; i++)
        {
            var dataType = layout.DataTypes[i];
            if (dataType.Kind == LayoutDataTypeKind.Structure)
            {
                ValidateFields(dataType, Item(DataTypesPath, i));
            }
        }

        foreach (var dataType in dataTypes.Values.Where(t => t.Kind == LayoutDataTypeKind.Structure))
        {
            FindCycle(dataType, [dataType.Name]);
        }
    }

    /// <summary>
    /// Checks one data type: its name is set, isn't a built-in type's, and isn't used twice; its NodeId is valid;
    /// and it has what its kind needs, fields for a structure and values for an enum.
    /// </summary>
    private void ValidateDataType(
        LayoutDataType dataType,
        string path)
    {
        var namePath = Property(path, nameof(LayoutDataType.Name));
        if (string.IsNullOrWhiteSpace(dataType.Name))
        {
            Error(namePath, "is missing");
        }
        else if (LayoutBuiltInTypes.TryGet(dataType.Name, out _))
        {
            Error(namePath, $"'{dataType.Name}' is a built-in type; give the data type another name");
        }
        else if (!dataTypes.TryAdd(dataType.Name, dataType))
        {
            Error(namePath, $"'{dataType.Name}' is already declared at {dataTypePaths[dataType.Name]}");
        }
        else
        {
            dataTypePaths[dataType.Name] = path;
        }

        var hasValidNodeId = CheckNodeId(dataType.NodeId, Property(path, nameof(LayoutDataType.NodeId)), path);

        switch (dataType.Kind)
        {
            case null:
                Error(Property(path, nameof(LayoutDataType.Kind)), "is missing; use \"Structure\" or \"Enum\"");
                break;
            case LayoutDataTypeKind.Structure:
                if (dataType.Fields.Count == 0)
                {
                    Error(Property(path, nameof(LayoutDataType.Fields)), "a structure needs at least one field");
                }

                if (dataType.Values.Count > 0)
                {
                    Error(Property(path, nameof(LayoutDataType.Values)), "only an Enum has values");
                }

                // The simulator adds the structure's encoding node, so no other node may use its NodeId.
                if (hasValidNodeId)
                {
                    var encodingOwner = $"{path} (its encoding)";
                    CheckNodeId(LayoutNodeIds.GetEncoding(dataType.NodeId), encodingOwner, encodingOwner);
                }

                break;
            case LayoutDataTypeKind.Enum:
                ValidateEnumValues(dataType, path);

                // The simulator adds the enum's EnumValues property, so no other node may use its NodeId.
                if (hasValidNodeId)
                {
                    var enumValuesOwner = $"{path} (its EnumValues)";
                    CheckNodeId(LayoutNodeIds.GetEnumValues(dataType.NodeId), enumValuesOwner, enumValuesOwner);
                }

                break;
            default:
                Error(Property(path, nameof(LayoutDataType.Kind)), $"'{dataType.Kind}' isn't a kind; use \"Structure\" or \"Enum\"");
                break;
        }
    }

    /// <summary>
    /// Checks an enum's values: there's at least one, no two names share a value, and the enum has no fields.
    /// </summary>
    private void ValidateEnumValues(
        LayoutDataType dataType,
        string path)
    {
        var valuesPath = Property(path, nameof(LayoutDataType.Values));
        if (dataType.Values.Count == 0)
        {
            Error(valuesPath, "an enum needs at least one value, e.g. { \"Stop\": 4, \"Run\": 8 }");
        }

        if (dataType.Fields.Count > 0)
        {
            Error(Property(path, nameof(LayoutDataType.Fields)), "only a Structure has fields");
        }

        foreach (var group in dataType.Values.GroupBy(v => v.Value).Where(g => g.Count() > 1))
        {
            Error(valuesPath, $"{string.Join(" and ", group.Select(v => $"'{v.Key}'"))} have the same value {group.Key}");
        }
    }

    /// <summary>
    /// Checks a structure's fields: each has a name that no other field has, and a type that's built in or declared
    /// in the layout.
    /// </summary>
    private void ValidateFields(
        LayoutDataType structure,
        string path)
    {
        var fieldsPath = Property(path, nameof(LayoutDataType.Fields));
        var names = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < structure.Fields.Count; i++)
        {
            var field = structure.Fields[i];
            var fieldPath = Item(fieldsPath, i);
            var namePath = Property(fieldPath, nameof(LayoutField.Name));
            if (string.IsNullOrWhiteSpace(field.Name))
            {
                Error(namePath, "is missing");
            }
            else if (!names.TryAdd(field.Name, i))
            {
                Error(namePath, $"'{field.Name}' is already the name of {Item(fieldsPath, names[field.Name])}");
            }

            if (!IsKnownType(field.Type))
            {
                Error(Property(fieldPath, nameof(LayoutField.Type)), UnknownType(field.Type));
            }
        }
    }

    /// <summary>
    /// Reports a structure that contains itself, directly or through other structures, e.g. <c>A</c> has a field of
    /// type <c>B</c>, and <c>B</c> has a field of type <c>A</c>. Such a structure would have members without end.
    /// </summary>
    /// <param name="structure">The structure whose fields are followed.</param>
    /// <param name="chain">The structures followed so far, starting with the one being checked.</param>
    private void FindCycle(
        LayoutDataType structure,
        List<string> chain)
    {
        foreach (var field in structure.Fields)
        {
            if (!dataTypes.TryGetValue(field.Type, out var fieldType) ||
                fieldType.Kind != LayoutDataTypeKind.Structure)
            {
                continue;
            }

            if (string.Equals(fieldType.Name, chain[0], StringComparison.Ordinal))
            {
                if (structuresInCycles.Add(chain[0]))
                {
                    Error(dataTypePaths[chain[0]], $"structure '{chain[0]}' contains itself: {string.Join(" → ", chain)} → {fieldType.Name}");
                }

                return;
            }

            if (!chain.Contains(fieldType.Name, StringComparer.Ordinal))
            {
                FindCycle(fieldType, [.. chain, fieldType.Name]);
            }
        }
    }

    /// <summary>
    /// Checks a list of nodes, e.g. the top-level nodes or a node's children. Each node is checked on its own, and
    /// then its children, all the way down the tree.
    /// </summary>
    private void ValidateNodes(
        IReadOnlyList<LayoutNode> nodes,
        string path,
        LayoutNode? parent)
    {
        var names = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            var nodePath = Item(path, i);
            ValidateKind(node, nodePath, parent);

            if (node.Name.Length > 0 && !names.TryAdd(node.Name, i))
            {
                Error(nodePath, $"'{node.Name}' is already the name of {Item(path, names[node.Name])}; siblings need different names");
            }

            var hasValidNodeId = CheckNodeId(node.NodeId, Property(nodePath, nameof(LayoutNode.NodeId)), nodePath);

            if (node.IsVariable)
            {
                ValidateVariable(node, nodePath, hasValidNodeId);
            }
            else
            {
                ValidateObject(node, nodePath);
            }

            ValidateNodes(node.Children, Property(nodePath, nameof(LayoutNode.Children)), node);
        }
    }

    /// <summary>
    /// Checks that a node is either an object or a variable, has a name, and isn't an object under a variable: in
    /// OPC UA, a variable can only hold variables.
    /// </summary>
    private void ValidateKind(
        LayoutNode node,
        string path,
        LayoutNode? parent)
    {
        if (node.Object is not null && node.Variable is not null)
        {
            Error(path, "has both 'object' and 'variable'; a node is one or the other");
        }
        else if (node.Object is null && node.Variable is null)
        {
            Error(path, "needs 'object' or 'variable', with the node's name");
        }
        else if (string.IsNullOrWhiteSpace(node.Name))
        {
            Error(path, "the name is empty");
        }

        if (parent is { IsVariable: true } && node.Object is not null)
        {
            Error(path, $"object '{node.Object}' can't be a child of variable '{parent.Name}'; only variables can");
        }
    }

    /// <summary>
    /// Checks that an object has no data type, initial value or array, and isn't writable: only a variable can be.
    /// </summary>
    private void ValidateObject(
        LayoutNode node,
        string path)
    {
        if (node.DataType is not null)
        {
            Error(Property(path, nameof(LayoutNode.DataType)), $"object '{node.Name}' can't have a dataType; only a variable has one");
        }

        if (node.InitialValue is not null)
        {
            Error(Property(path, nameof(LayoutNode.InitialValue)), $"object '{node.Name}' can't have a value; only a variable has one");
        }

        if (node.ArrayOf is not null)
        {
            Error(Property(path, nameof(LayoutNode.ArrayOf)), $"object '{node.Name}' can't be an array; only a variable can");
        }

        if (node.Writable)
        {
            Error(Property(path, nameof(LayoutNode.Writable)), $"object '{node.Name}' can't be writable; only a variable can");
        }
    }

    /// <summary>
    /// Checks a variable: it has a known data type, its initial value fits that type, and only a single value of a
    /// built-in type or an enum is writable. An array or structure
    /// variable has no hand-written children, because the simulator creates its elements and members; their NodeIds
    /// are worked out here, so a clash with another node is found before the server starts.
    /// </summary>
    /// <param name="node">The variable.</param>
    /// <param name="path">The variable's path.</param>
    /// <param name="hasValidNodeId">Whether its NodeId is valid; its elements' and members' NodeIds are made from it.</param>
    private void ValidateVariable(
        LayoutNode node,
        string path,
        bool hasValidNodeId)
    {
        var dataTypePath = Property(path, nameof(LayoutNode.DataType));
        if (string.IsNullOrWhiteSpace(node.DataType))
        {
            Error(dataTypePath, $"variable '{node.Name}' needs a dataType, e.g. \"Float\"");
            return;
        }

        if (!IsKnownType(node.DataType))
        {
            Error(dataTypePath, UnknownType(node.DataType));
            return;
        }

        var structure = dataTypes.TryGetValue(node.DataType, out var dataType) && dataType.Kind == LayoutDataTypeKind.Structure
            ? dataType
            : null;

        if (node.Writable && (node.ArrayOf is not null || structure is not null))
        {
            Error(
                Property(path, nameof(LayoutNode.Writable)),
                $"variable '{node.Name}' can't be writable yet; only a single value of a built-in type or an enum can");
        }

        if (node.ArrayOf is not null)
        {
            ValidateArray(node, node.ArrayOf, structure, path, hasValidNodeId);
        }
        else if (structure is not null)
        {
            if (node.Children.Count > 0)
            {
                Error(Property(path, nameof(LayoutNode.Children)), $"'{node.Name}' is a {structure.Name}; its members come from the type's fields");
            }

            if (hasValidNodeId)
            {
                AddMembers(node.NodeId, structure, path, node.Name);
            }
        }

        if (node.InitialValue is { } initialValue)
        {
            ValidateInitialValue(node, initialValue, Property(path, nameof(LayoutNode.InitialValue)));
        }
    }

    /// <summary>
    /// Checks an array: no hand-written children, at least one element, and an element name with <c>{i}</c>. Then it
    /// works out the NodeIds of the elements, and of their members when the elements are structures.
    /// </summary>
    private void ValidateArray(
        LayoutNode node,
        LayoutArray array,
        LayoutDataType? structure,
        string path,
        bool hasValidNodeId)
    {
        if (node.Children.Count > 0)
        {
            Error(Property(path, nameof(LayoutNode.Children)), $"'{node.Name}' is an array; its elements come from arrayOf");
        }

        var arrayPath = Property(path, nameof(LayoutNode.ArrayOf));
        if (array.Count < 1)
        {
            Error(Property(arrayPath, nameof(LayoutArray.Count)), $"must be 1 or more, not {array.Count}");
        }

        if (!array.Name.Contains("{i}", StringComparison.Ordinal))
        {
            Error(Property(arrayPath, nameof(LayoutArray.Name)), $"'{array.Name}' needs {{i}} for the index, e.g. \"{node.Name}[{{i}}]\"");
            return;
        }

        // The elements are named after the array's NodeId, so only a valid one gives them NodeIds to check.
        if (!hasValidNodeId)
        {
            return;
        }

        for (var i = 0; i < array.Count; i++)
        {
            var elementName = array.ElementName(i);
            var elementNodeId = AddChild(node.NodeId, elementName, path, $"element {elementName}");

            if (structure is not null)
            {
                AddMembers(elementNodeId, structure, path, elementName);
            }
        }
    }

    /// <summary>
    /// Works out the NodeIds of a structure variable's members, e.g. <c>pump[0].Speed</c>, and of their members in
    /// turn when a field is a structure itself, e.g. <c>pump[0].lastStart.YEAR</c>.
    /// </summary>
    /// <param name="nodeId">The structure variable's NodeId.</param>
    /// <param name="structure">Its type.</param>
    /// <param name="path">The path of the layout node it comes from, for errors.</param>
    /// <param name="name">Its name, e.g. <c>pump[0]</c>, for errors.</param>
    private void AddMembers(
        string nodeId,
        LayoutDataType structure,
        string path,
        string name)
    {
        if (structuresInCycles.Contains(structure.Name))
        {
            return;
        }

        foreach (var field in structure.Fields)
        {
            var memberName = $"{name}.{field.Name}";
            var memberNodeId = AddChild(nodeId, field.Name, path, $"member {memberName}");

            if (dataTypes.TryGetValue(field.Type, out var fieldType) && fieldType.Kind == LayoutDataTypeKind.Structure)
            {
                AddMembers(memberNodeId, fieldType, path, memberName);
            }
        }
    }

    /// <summary>
    /// Works out the NodeId of one element or member the simulator will create, e.g. <c>pump[1]</c>, and checks it
    /// like any other NodeId.
    /// </summary>
    /// <returns>The child's NodeId, e.g. <c>ns=2;s=Line.pump.pump[1]</c>.</returns>
    private string AddChild(
        string parentNodeId,
        string childName,
        string path,
        string description)
    {
        var childNodeId = LayoutNodeIds.GetChild(parentNodeId, childName);
        var owner = $"{path} ({description})";
        CheckNodeId(childNodeId, owner, owner);
        return childNodeId;
    }

    /// <summary>
    /// Checks a variable's initial value against its type. An array takes one value for every element, or a list
    /// with one value per element.
    /// </summary>
    private void ValidateInitialValue(
        LayoutNode node,
        JsonElement initialValue,
        string path)
    {
        var type = node.DataType!;
        if (node.ArrayOf is not { } array || initialValue.ValueKind != JsonValueKind.Array)
        {
            CheckValue(type, initialValue, path);
            return;
        }

        if (initialValue.GetArrayLength() != array.Count)
        {
            Error(path, $"has {initialValue.GetArrayLength()} values, but '{node.Name}' has {array.Count} elements; give one value for all, or one per element");
            return;
        }

        var index = 0;
        foreach (var element in initialValue.EnumerateArray())
        {
            CheckValue(type, element, Item(path, index));
            index++;
        }
    }

    /// <summary>
    /// Checks that one value fits a type: within range for a built-in type, a known name or number for an enum, and
    /// known fields with fitting values for a structure.
    /// </summary>
    private void CheckValue(
        string type,
        JsonElement value,
        string path)
    {
        if (LayoutBuiltInTypes.TryGet(type, out var builtInType))
        {
            if (LayoutBuiltInTypes.CheckValue(builtInType, value) is { } problem)
            {
                Error(path, problem);
            }

            return;
        }

        if (!dataTypes.TryGetValue(type, out var dataType))
        {
            return;
        }

        if (dataType.Kind == LayoutDataTypeKind.Enum)
        {
            CheckEnumValue(dataType, value, path);
        }
        else if (dataType.Kind == LayoutDataTypeKind.Structure && !structuresInCycles.Contains(dataType.Name))
        {
            CheckStructureValue(dataType, value, path);
        }
    }

    /// <summary>
    /// Checks an enum value, given by name, e.g. <c>"Run"</c>, or by number, e.g. <c>8</c>.
    /// </summary>
    private void CheckEnumValue(
        LayoutDataType dataType,
        JsonElement value,
        string path)
    {
        var known = value.ValueKind switch
        {
            JsonValueKind.Number => value.TryGetInt32(out var number) && dataType.Values.Values.Contains(number),
            JsonValueKind.String => dataType.Values.ContainsKey(value.GetString()!),
            _ => false,
        };

        if (!known)
        {
            Error(path, $"{LayoutBuiltInTypes.Describe(value)} isn't a value of '{dataType.Name}'; use one of {string.Join(", ", dataType.Values.Select(v => $"\"{v.Key}\" ({v.Value})"))}");
        }
    }

    /// <summary>
    /// Checks a structure value: an object with some or all of the structure's fields, each fitting its type, e.g.
    /// <c>{ "Speed": 0, "Running": false }</c>. A field that's left out gets its default value.
    /// </summary>
    private void CheckStructureValue(
        LayoutDataType structure,
        JsonElement value,
        string path)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            Error(path, $"{LayoutBuiltInTypes.Describe(value)} isn't a '{structure.Name}'; give an object with its fields, e.g. {{ \"{structure.Fields[0].Name}\": … }}");
            return;
        }

        foreach (var property in value.EnumerateObject())
        {
            var field = structure.Fields.FirstOrDefault(f => string.Equals(f.Name, property.Name, StringComparison.Ordinal));
            if (field is null)
            {
                Error($"{path}.{property.Name}", $"isn't a field of '{structure.Name}'; its fields are {string.Join(", ", structure.Fields.Select(f => f.Name))}");
            }
            else
            {
                CheckValue(field.Type, property.Value, $"{path}.{property.Name}");
            }
        }
    }

    /// <summary>
    /// Checks a NodeId: it's set, valid, in one of the layout's namespaces, and not used by another node.
    /// </summary>
    /// <param name="nodeId">The NodeId.</param>
    /// <param name="path">Where it's written, for its error.</param>
    /// <param name="owner">What it belongs to, named in the error when another node uses it again.</param>
    /// <returns>Whether it's valid.</returns>
    private bool CheckNodeId(
        string nodeId,
        string path,
        string owner)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            Error(path, "is missing");
            return false;
        }

        if (LayoutNodeIds.Check(nodeId, layout.Namespaces, out var key) is { } problem)
        {
            Error(path, problem);
            return false;
        }

        if (!nodeIdOwners.TryAdd(key, owner))
        {
            Error(path, $"'{nodeId}' is already used by {nodeIdOwners[key]}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Whether a type is built in, e.g. <c>Float</c>, or declared in the layout, e.g. <c>Motor</c>.
    /// </summary>
    private bool IsKnownType(string? type)
        => !string.IsNullOrWhiteSpace(type) &&
           (LayoutBuiltInTypes.TryGet(type, out _) || dataTypes.ContainsKey(type));

    /// <summary>
    /// The error for a type that's neither built in nor declared in the layout.
    /// </summary>
    private static string UnknownType(string? type)
        => string.IsNullOrWhiteSpace(type)
            ? "is missing"
            : $"'{type}' is neither a built-in type (e.g. Float, Int32, String) nor a name in dataTypes";

    /// <summary>
    /// Adds an error at a place in the JSON.
    /// </summary>
    private void Error(
        string path,
        string message)
        => errors.Add(new SimulationFileError(path, message));
}