namespace Atc.Opc.Ua.Extensions;

internal static class StatusCodeExtensions
{
    /// <summary>
    /// The status code's name, e.g. <c>BadNodeIdUnknown</c>, whatever its info bits, or its number, e.g.
    /// <c>0xBFFF0000</c>, when the stack doesn't know it.
    /// </summary>
    /// <param name="statusCode">The status code.</param>
    /// <returns>The text.</returns>
    public static string ToText(this StatusCode statusCode)
        => statusCode.SymbolicId ?? $"0x{statusCode.Code:X8}";
}