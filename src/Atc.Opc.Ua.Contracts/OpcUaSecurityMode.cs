namespace Atc.Opc.Ua.Contracts;

/// <summary>
/// How the messages on a connection to an OPC UA server are protected.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<OpcUaSecurityMode>))]
public enum OpcUaSecurityMode
{
    /// <summary>
    /// Not protected: the messages are neither signed nor encrypted.
    /// </summary>
    None,

    /// <summary>
    /// Signed, so they can't be changed on the way, but not encrypted.
    /// </summary>
    Sign,

    /// <summary>
    /// Signed and encrypted.
    /// </summary>
    SignAndEncrypt,
}