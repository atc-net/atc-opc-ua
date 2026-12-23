namespace Atc.Opc.Ua.Contracts;

/// <summary>
/// How a user identifies itself to an OPC UA server.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<OpcUaUserTokenType>))]
public enum OpcUaUserTokenType
{
    /// <summary>
    /// Without a user.
    /// </summary>
    Anonymous,

    /// <summary>
    /// With a user name and a password.
    /// </summary>
    UserName,

    /// <summary>
    /// With an X.509 certificate of the user.
    /// </summary>
    Certificate,

    /// <summary>
    /// With a token from an authorization service, e.g. a JSON web token.
    /// </summary>
    IssuedToken,
}