namespace Atc.Opc.Ua.Tests;

/// <summary>
/// The library's public members that use a type from the OPC UA stack.
/// Each one is listed on purpose: a new one fails the test, and so does a listed one that no longer uses the stack.
/// </summary>
public sealed class PublicApiTests
{
    private const BindingFlags DeclaredMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    [Fact]
    public void PublicMembers_StackTypes_ShouldBeOnlyTheAllowedOnes()
    {
        // Arrange
        // The way through to the stack's session, kept on purpose.
        string[] sessionAccess =
        [
            "IOpcUaClient.Session: ISession",
            "OpcUaClient.Session: ISession",
        ];

        // Builds the stack's configuration; the README shows calling it.
        string[] stackConfiguration =
        [
            "ApplicationConfigurationFactory.Create: ApplicationConfiguration, ITelemetryContext",
        ];

        string[] usedOnlyInsideTheLibrary =
        [
            "BrowserFactory.GetBackwardsBrowser: Browser, ISession",
            "BrowserFactory.GetForwardBrowser: Browser, ISession",
            "IdTypeExtensions.GetIdentifierTypeName: IdType",
            "NodeIdExtensions.GetIdentifierAsString: NodeId",
            "ReferenceDescriptionExtensions.MapToNodeObject: ReferenceDescription",
            "TransportQuotaConfigExtensions.DefaultTransportQuotas: TransportQuotas",
            "TransportQuotaConfigExtensions.ToEndpointConfiguration: EndpointConfiguration",
            "TransportQuotaConfigExtensions.ToTransportQuotas: TransportQuotas",
            "VariableNodeExtensions.CreateBasicDotNetTypeDescriptor: VariableNode",
            "VariableNodeExtensions.CreateBasicOpcUaDataType: VariableNode",
        ];

        string[] expected = [.. sessionAccess, .. stackConfiguration, .. usedOnlyInsideTheLibrary];

        // Act
        var actual = FindMembersUsingStackTypes(typeof(OpcUaClient).Assembly);

        // Assert
        actual.Should().BeEquivalentTo(expected);
    }

    private static List<string> FindMembersUsingStackTypes(Assembly assembly)
    {
        var found = new List<string>();

        foreach (var type in assembly.GetExportedTypes())
        {
            var signatureTypes = new List<Type>();
            if (type.BaseType is not null)
            {
                signatureTypes.Add(type.BaseType);
            }

            signatureTypes.AddRange(type.GetInterfaces());
            AddWhenUsingStackTypes(found, type.Name, signatureTypes);

            foreach (var member in type.GetMembers(DeclaredMembers))
            {
                if (IsVisibleOutsideTheLibrary(member))
                {
                    AddWhenUsingStackTypes(found, $"{type.Name}.{member.Name}", GetSignatureTypes(member));
                }
            }
        }

        return found;
    }

    private static void AddWhenUsingStackTypes(
        List<string> found,
        string name,
        IEnumerable<Type> signatureTypes)
    {
        var stackTypeNames = signatureTypes
            .SelectMany(GetTypeAndItsParts)
            .Where(IsStackType)
            .Select(stackType => stackType.Name)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        if (stackTypeNames.Count > 0)
        {
            found.Add($"{name}: {string.Join(", ", stackTypeNames)}");
        }
    }

    /// <summary>
    /// Public or protected members. Property and event accessors are left out: their property or event is checked instead.
    /// </summary>
    private static bool IsVisibleOutsideTheLibrary(MemberInfo member)
        => member switch
        {
            MethodBase { IsSpecialName: true } and not ConstructorInfo => false,
            MethodBase method => IsVisibleOutsideTheLibrary(method),
            FieldInfo field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly,
            PropertyInfo property => property.GetAccessors(nonPublic: true).Any(IsVisibleOutsideTheLibrary),
            EventInfo { AddMethod: { } addMethod } => IsVisibleOutsideTheLibrary(addMethod),
            _ => false,
        };

    private static bool IsVisibleOutsideTheLibrary(MethodBase method)
        => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;

    private static IEnumerable<Type> GetSignatureTypes(MemberInfo member)
        => member switch
        {
            MethodInfo method => method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType),
            ConstructorInfo constructor => constructor.GetParameters().Select(parameter => parameter.ParameterType),
            PropertyInfo property => [property.PropertyType],
            FieldInfo field => [field.FieldType],
            EventInfo { EventHandlerType: { } handlerType } => [handlerType],
            _ => [],
        };

    /// <summary>
    /// The type itself, plus the types inside it: the element of an array or a ref parameter, and generic arguments,
    /// so <c>Task&lt;ISession&gt;</c> and <c>NodeId[]</c> both count.
    /// </summary>
    private static IEnumerable<Type> GetTypeAndItsParts(Type type)
    {
        if (type.GetElementType() is { } elementType)
        {
            return GetTypeAndItsParts(elementType);
        }

        var parts = new List<Type> { type };
        if (type.IsGenericType)
        {
            parts.AddRange(type.GetGenericArguments().SelectMany(GetTypeAndItsParts));
        }

        return parts;
    }

    private static bool IsStackType(Type type)
        => type.Namespace is { } typeNamespace &&
           (typeNamespace.Equals("Opc.Ua", StringComparison.Ordinal) ||
            typeNamespace.StartsWith("Opc.Ua.", StringComparison.Ordinal));
}