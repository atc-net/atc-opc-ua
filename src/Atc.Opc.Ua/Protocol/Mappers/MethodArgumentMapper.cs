namespace Atc.Opc.Ua.Protocol.Mappers;

/// <summary>
/// Converts a method's arguments: the input arguments, given as text, into the values sent to the server, each by the
/// data type the method gives it; and the output arguments the server returns into text with a data type.
/// </summary>
internal static class MethodArgumentMapper
{
    /// <summary>
    /// Converts a method's input arguments.
    /// </summary>
    /// <param name="methodNodeId">The method, for the messages.</param>
    /// <param name="inputArguments">The input arguments the method takes, as the server describes them.</param>
    /// <param name="arguments">The arguments as text, in the method's order.</param>
    /// <returns>One value for each argument, in the same order.</returns>
    /// <remarks>
    /// Each text is converted as <see cref="TextValueConverter"/> converts it: e.g. a number with a <c>.</c> as decimal
    /// point and no thousands separator, an enum value as its number, and a date and time without a time zone as UTC.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// The number of arguments isn't the number the method takes, a text isn't valid for its argument's data type, or an
    /// argument is an array or of a data type that can't be given as text.
    /// </exception>
    public static List<Variant> ToVariants(
        string methodNodeId,
        IReadOnlyList<MethodInputArgument> inputArguments,
        IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(inputArguments);
        ArgumentNullException.ThrowIfNull(arguments);

        if (arguments.Count != inputArguments.Count)
        {
            // A method without input arguments has an empty InputArguments property or none at all; say so, as a server
            // that leaves the property out for a method that does take arguments shows up here.
            var reason = inputArguments.Count == 0
                ? "; the server lists no InputArguments for it"
                : string.Empty;

            throw new ArgumentException(
                $"Method '{methodNodeId}' takes {CountArguments(inputArguments.Count)}, but {CountGiven(arguments.Count)}{reason}.",
                nameof(arguments));
        }

        var variants = new List<Variant>(arguments.Count);
        for (var i = 0; i < arguments.Count; i++)
        {
            if (!TryConvertArgument(methodNodeId, inputArguments[i], i, arguments[i], out var value, out var error))
            {
                throw new ArgumentException(error, nameof(arguments));
            }

            variants.Add(value);
        }

        return variants;
    }

    /// <summary>
    /// Converts a method's output arguments.
    /// </summary>
    /// <param name="outputArguments">The output arguments the server returned.</param>
    /// <returns>
    /// One result for each output argument, in the same order. An output without a value, or of a type that has no
    /// <see cref="OpcUaDataEncodingType"/>, gets <see cref="OpcUaDataEncodingType.None"/>. The value is formatted as
    /// <see cref="VariantExtensions.ToInvariantString"/> formats a node's value, and is empty for an output without a value.
    /// </returns>
    public static List<MethodExecutionResult> ToResults(
        IReadOnlyList<Variant> outputArguments)
    {
        ArgumentNullException.ThrowIfNull(outputArguments);

        var results = new List<MethodExecutionResult>(outputArguments.Count);
        foreach (var outputArgument in outputArguments)
        {
            // The enum's values are the OPC UA built-in type ids; an empty output has the built-in type Null.
            var dataEncoding = (OpcUaDataEncodingType)outputArgument.TypeInfo.BuiltInType;
            if (!Enum.IsDefined(dataEncoding))
            {
                dataEncoding = OpcUaDataEncodingType.None;
            }

            results.Add(new MethodExecutionResult(dataEncoding, outputArgument.ToInvariantString() ?? string.Empty));
        }

        return results;
    }

    /// <summary>
    /// Converts one argument's text.
    /// </summary>
    /// <param name="methodNodeId">The method, for the message.</param>
    /// <param name="inputArgument">The argument, as the server describes it.</param>
    /// <param name="index">The argument's position, from 0.</param>
    /// <param name="text">The argument as text.</param>
    /// <param name="value">The value, when the text could be converted.</param>
    /// <param name="error">The reason the text can't be converted, when it can't; otherwise empty.</param>
    /// <returns><see langword="true"/> when the text could be converted.</returns>
    private static bool TryConvertArgument(
        string methodNodeId,
        MethodInputArgument inputArgument,
        int index,
        string text,
        out Variant value,
        out string error)
    {
        value = default;
        error = string.Empty;

        var argument = DescribeArgument(inputArgument, index);
        if (inputArgument.IsArray)
        {
            error = $"Method '{methodNodeId}' takes {argument} as an array, which can't be given as text.";
            return false;
        }

        var builtInType = inputArgument.BuiltInType;
        if (!TextValueConverter.IsSupported(builtInType))
        {
            error = $"Method '{methodNodeId}' takes {argument} as {builtInType}, which can't be given as text.";
            return false;
        }

        if (TextValueConverter.TryConvert(builtInType, text, out value))
        {
            return true;
        }

        error = builtInType == BuiltInType.Enumeration
            ? $"'{text}' isn't a valid value for {argument} of method '{methodNodeId}'; an enum value is given as its number."
            : $"'{text}' isn't a valid {builtInType} for {argument} of method '{methodNodeId}'.";

        return false;
    }

    /// <summary>
    /// E.g. <c>argument 2 ('b')</c>, or <c>argument 2</c> when the method gives no name.
    /// </summary>
    private static string DescribeArgument(
        MethodInputArgument inputArgument,
        int index)
        => string.IsNullOrEmpty(inputArgument.Name)
            ? $"argument {index + 1}"
            : $"argument {index + 1} ('{inputArgument.Name}')";

    private static string CountArguments(int count)
        => count switch
        {
            0 => "no arguments",
            1 => "1 argument",
            _ => $"{count} arguments",
        };

    private static string CountGiven(int count)
        => count == 1
            ? "1 was given"
            : $"{count} were given";
}