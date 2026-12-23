namespace Atc.Opc.Ua.Contracts;

/// <summary>
/// One way an OPC UA server accepts a user on an endpoint.
/// </summary>
public sealed class OpcUaUserTokenInfo
{
    /// <summary>
    /// Gets or sets how the user identifies itself, e.g. <see cref="OpcUaUserTokenType.UserName"/>.
    /// </summary>
    public OpcUaUserTokenType TokenType { get; set; }

    /// <summary>
    /// Gets or sets the short name of the security policy that protects the token, e.g. <c>Basic256Sha256</c>: the
    /// token's own, or the endpoint's when the token has none; <see langword="null"/> when neither names one.
    /// </summary>
    public string? SecurityPolicy { get; set; }

    /// <summary>
    /// Gets or sets how the password travels to the server, for a <see cref="OpcUaUserTokenType.UserName"/> token;
    /// <see langword="null"/> for the others.
    /// </summary>
    public OpcUaPasswordProtection? PasswordProtection { get; set; }
}