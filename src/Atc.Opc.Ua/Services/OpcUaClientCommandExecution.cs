namespace Atc.Opc.Ua.Services;

/// <summary>
/// OpcUaClient Command Execution.
/// </summary>
[SuppressMessage("Design", "MA0048:File name must match type name", Justification = "OK - By Design")]
[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "OK")]
public partial class OpcUaClient
{
    /// <inheritdoc/>
    public Task<IList<MethodExecutionResult>> ExecuteMethodAsync(
        string parentNodeId,
        string methodNodeId,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(parentNodeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(methodNodeId);
        ArgumentNullException.ThrowIfNull(arguments);

        for (var i = 0; i < arguments.Count; i++)
        {
            if (arguments[i] is null)
            {
                throw new ArgumentException($"Argument {i + 1} is null; an empty String is given as an empty text.", nameof(arguments));
            }
        }

        return InvokeExecuteMethodAsync(parentNodeId.Trim(), methodNodeId.Trim(), arguments, cancellationToken)
            .NormalizeCancellation(cancellationToken);
    }

    /// <summary>
    /// Reads the method's input arguments, converts each text by its argument's data type, calls the method, and checks
    /// the server's result.
    /// </summary>
    /// <param name="parentNodeId">The object the method belongs to.</param>
    /// <param name="methodNodeId">The method.</param>
    /// <param name="arguments">The method's input arguments as text.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The method's output arguments.</returns>
    /// <exception cref="ServiceResultException">The server rejected the call, with its status code.</exception>
    private async Task<IList<MethodExecutionResult>> InvokeExecuteMethodAsync(
        string parentNodeId,
        string methodNodeId,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        EnsureConnected();

        var request = new CallMethodRequest
        {
            ObjectId = NodeIdParser.Parse(parentNodeId, nameof(parentNodeId)),
            MethodId = NodeIdParser.Parse(methodNodeId, nameof(methodNodeId)),
        };

        var inputArguments = await ReadInputArgumentsAsync(request.MethodId, methodNodeId, cancellationToken);
        var values = MethodArgumentMapper.ToVariants(methodNodeId, inputArguments, arguments);
        if (values.Count > 0)
        {
            request.InputArguments = values;
        }

        LogSessionExecuteCommandRequest(parentNodeId, methodNodeId, string.Join(", ", arguments));

        var callResponse = await CurrentSession.CallAsync(requestHeader: null, [request], cancellationToken);
        if (callResponse?.Results is not { Count: > 0 } results)
        {
            throw new ServiceResultException(StatusCodes.BadUnexpectedError, "The server didn't return a result for the method call.");
        }

        var statusCode = results[0].StatusCode.Code;
        if (StatusCode.IsBad(statusCode))
        {
            throw new ServiceResultException(
                statusCode,
                $"Calling method '{methodNodeId}' on '{parentNodeId}' failed: {GetStatusCodeName(statusCode) ?? $"0x{statusCode:X8}"}.");
        }

        return MethodArgumentMapper.ToResults(results[0].OutputArguments.ToList());
    }

    /// <summary>
    /// Reads the input arguments the method takes from the server, from its InputArguments property, on every call, so a
    /// changed method is seen at once. A method without that property takes none, as the standard says.
    /// </summary>
    /// <param name="methodId">The method.</param>
    /// <param name="methodNodeId">The method, as the caller gave it, for the messages.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The input arguments, in the method's order.</returns>
    /// <exception cref="ServiceResultException">
    /// The method doesn't exist (<c>BadNodeIdUnknown</c>), or the server describes an input argument in a way the client
    /// can't read.
    /// </exception>
    private async Task<List<MethodInputArgument>> ReadInputArgumentsAsync(
        NodeId methodId,
        string methodNodeId,
        CancellationToken cancellationToken)
    {
        Variant inputArgumentsProperty;

        try
        {
            inputArgumentsProperty = await CurrentSession.ReadPropertyValueAsync(methodId, BrowseNames.InputArguments, cancellationToken);
        }
        catch (ServiceResultException ex) when (ex.StatusCode == StatusCodes.BadNodeIdUnknown)
        {
            throw new ServiceResultException(StatusCodes.BadNodeIdUnknown, $"Method '{methodNodeId}' doesn't exist.", ex);
        }

        if (!inputArgumentsProperty.TryGetValue(out ArrayOf<ExtensionObject> extensionObjects))
        {
            return [];
        }

        var inputArguments = new List<MethodInputArgument>(extensionObjects.Count);
        for (var i = 0; i < extensionObjects.Count; i++)
        {
            if (!extensionObjects[i].TryGetValue<Argument>(out var argument))
            {
                throw new ServiceResultException(
                    StatusCodes.BadUnexpectedError,
                    $"Method '{methodNodeId}' describes input argument {i + 1} in a way the client can't read.");
            }

            var builtInType = await TypeInfo.GetBuiltInTypeAsync(argument.DataType, CurrentSession.TypeTree, cancellationToken);
            inputArguments.Add(new MethodInputArgument(
                argument.Name ?? string.Empty,
                builtInType,
                IsArray: argument.ValueRank >= ValueRanks.OneOrMoreDimensions));
        }

        return inputArguments;
    }
}