namespace Atc.Opc.Ua.Contracts;

/// <summary>
/// How a password travels to an OPC UA server.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<OpcUaPasswordProtection>))]
public enum OpcUaPasswordProtection
{
    /// <summary>
    /// As it is. The client refuses to send it unless <c>AllowUnencryptedUserNameTokens</c> is on.
    /// </summary>
    None,

    /// <summary>
    /// Not encrypted itself, but protected by the encrypted channel of an endpoint with
    /// <see cref="OpcUaSecurityMode.SignAndEncrypt"/>.
    /// </summary>
    Channel,

    /// <summary>
    /// Encrypted with the server's certificate, by the user token's security policy.
    /// </summary>
    Encrypted,
}