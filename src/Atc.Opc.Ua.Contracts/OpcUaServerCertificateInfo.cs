namespace Atc.Opc.Ua.Contracts;

/// <summary>
/// The certificate an OPC UA server presents on an endpoint.
/// </summary>
public sealed class OpcUaServerCertificateInfo
{
    /// <summary>
    /// Gets or sets the certificate's subject, e.g. <c>CN=PLC</c>.
    /// </summary>
    public string Subject { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the certificate's issuer, e.g. <c>CN=Project CA</c>; the same as <see cref="Subject"/> for a
    /// self-signed certificate.
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the certificate is self-signed: its issuer is its subject.
    /// </summary>
    public bool IsSelfSigned { get; set; }

    /// <summary>
    /// Gets or sets the certificate's SHA-1 thumbprint, in hexadecimal.
    /// </summary>
    public string Thumbprint { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets when the certificate becomes valid, in UTC.
    /// </summary>
    public DateTime ValidFrom { get; set; }

    /// <summary>
    /// Gets or sets when the certificate expires, in UTC.
    /// </summary>
    public DateTime ValidTo { get; set; }

    /// <summary>
    /// Gets or sets the algorithm of the certificate's key, e.g. <c>RSA</c> or <c>ECDSA</c>.
    /// </summary>
    public string KeyAlgorithm { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the size of the certificate's key in bits, e.g. <c>2048</c>; <see langword="null"/> for a key that
    /// is neither RSA nor ECDSA.
    /// </summary>
    public int? KeySize { get; set; }

    /// <summary>
    /// Gets or sets the algorithm the certificate is signed with, e.g. <c>sha256RSA</c>.
    /// </summary>
    public string SignatureAlgorithm { get; set; } = string.Empty;

    /// <summary>
    /// Gets the application URIs in the certificate, e.g. <c>urn:plc:server</c>.
    /// </summary>
    public IList<string> ApplicationUris { get; } = new List<string>();

    /// <summary>
    /// Gets the host names and IP addresses in the certificate's subject alternative name, as the certificate writes
    /// them, e.g. <c>plc-host</c> and <c>192.0.2.20</c>.
    /// </summary>
    public IList<string> HostNames { get; } = new List<string>();

    /// <summary>
    /// Gets or sets how many CA certificates the server sends with its own.
    /// </summary>
    public int CaCertificateCount { get; set; }
}