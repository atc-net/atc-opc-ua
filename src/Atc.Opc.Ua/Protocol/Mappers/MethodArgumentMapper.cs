namespace Atc.Opc.Ua.Protocol.Mappers;

/// <summary>
/// Converts a method's arguments: the input arguments, given as text with a data type, into the values sent to the
/// server, and the output arguments the server returns into text with a data type.
/// </summary>
internal static class MethodArgumentMapper
{
    /// <summary>
    /// Converts a method's input arguments.
    /// </summary>
    /// <param name="arguments">The arguments, in the method's order.</param>
    /// <returns>One value for each argument, in the same order.</returns>
    /// <remarks>
    /// Each text is converted as <see cref="TextValueConverter"/> converts it: e.g. a number with a <c>.</c> as decimal
    /// point and no thousands separator, and a date and time without a time zone as UTC.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// An argument's value isn't valid for its data type, or its data type can't be sent as a method argument.
    /// </exception>
    public static List<Variant> ToVariants(
        IReadOnlyList<MethodExecutionParameter> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        var variants = new List<Variant>(arguments.Count);
        for (var i = 0; i < arguments.Count; i++)
        {
            variants.Add(ToVariant(arguments, i));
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

    private static Variant ToVariant(
        IReadOnlyList<MethodExecutionParameter> arguments,
        int index)
    {
        var (dataEncoding, value) = arguments[index];

        // The enum's values are the OPC UA built-in type ids.
        var builtInType = (BuiltInType)dataEncoding;
        if (!TextValueConverter.IsSupported(builtInType))
        {
            throw new ArgumentException(
                $"Method argument {index + 1} has data type {dataEncoding}, which can't be sent as a method argument.",
                nameof(arguments));
        }

        return TextValueConverter.TryToVariant(builtInType, value, out var variant)
            ? variant
            : throw new ArgumentException(
                $"Method argument {index + 1} ('{value}') isn't a valid {dataEncoding}.",
                nameof(arguments));
    }
}