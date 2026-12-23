namespace Atc.Opc.Ua.Contracts;

/// <summary>
/// A connection to an OPC UA server: the endpoint it uses, the ways the server accepts a user on it, and the
/// certificate the server presents, e.g. to log which endpoint and certificate a connection uses.
/// </summary>
public sealed class OpcUaConnectionInfo
{
    /// <summary>
    /// Gets or sets the endpoint's URL, e.g. <c>opc.tcp://plc:4840</c>.
    /// </summary>
    public string EndpointUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets how the endpoint protects its messages.
    /// </summary>
    public OpcUaSecurityMode SecurityMode { get; set; }

    /// <summary>
    /// Gets or sets the short name of the endpoint's security policy, e.g. <c>Basic256Sha256</c> or <c>None</c>;
    /// <see langword="null"/> when the server names none.
    /// </summary>
    public string? SecurityPolicy { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the client connected with a user name. Then the server's certificate is
    /// checked on an endpoint without security too, because the password is encrypted with it.
    /// </summary>
    public bool UserNameSent { get; set; }

    /// <summary>
    /// Gets the ways the server accepts a user on the endpoint.
    /// </summary>
    public IList<OpcUaUserTokenInfo> UserTokens { get; } = new List<OpcUaUserTokenInfo>();

    /// <summary>
    /// Gets or sets the certificate the server presents; <see langword="null"/> when it presents none.
    /// </summary>
    public OpcUaServerCertificateInfo? ServerCertificate { get; set; }
}