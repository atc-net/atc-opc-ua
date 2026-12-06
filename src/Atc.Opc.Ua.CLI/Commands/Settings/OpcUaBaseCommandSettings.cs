namespace Atc.Opc.Ua.CLI.Commands.Settings;

public class OpcUaBaseCommandSettings : BaseCommandSettings
{
    [CommandOption("-s|--server-url <SERVER-URL>")]
    [Description("OPC UA Server Url")]
    public string? ServerUrl { get; init; }

    [CommandOption("-u|--username [USERNAME]")]
    [Description("OPC UA UserName")]
    public FlagValue<string>? UserName { get; init; }

    [CommandOption("-p|--password [PASSWORD]")]
    [Description("OPC UA Password")]
    public FlagValue<string>? Password { get; init; }

    [CommandOption("--auto-accept")]
    [Description("Accept a server certificate that isn't trusted yet. Only that problem is accepted: an expired certificate or one with too small a key is still refused.")]
    public bool AutoAccept { get; init; }

    [CommandOption("--certificate-validation <MODE>")]
    [Description("How the server's certificate is checked: AcceptAny (accept without checking), Audit (accept, but warn when Validate would refuse) or Validate.")]
    [DefaultValue(ServerCertificateValidation.Validate)]
    public ServerCertificateValidation CertificateValidation { get; init; } = ServerCertificateValidation.Validate;

    public override ValidationResult Validate()
    {
        if (!Enum.IsDefined(CertificateValidation))
        {
            return ValidationResult.Error("--certificate-validation must be AcceptAny, Audit or Validate.");
        }

        if (string.IsNullOrWhiteSpace(ServerUrl))
        {
            return ValidationResult.Error("--server-url is not set.");
        }

        if (!ServerUrl.StartsWith("opc.tcp://", StringComparison.OrdinalIgnoreCase))
        {
            return ValidationResult.Error("--server-url must begin with opc.tcp://.");
        }

        var isUserNameGiven = UserName is { IsSet: true };
        var isPasswordGiven = Password is { IsSet: true };
        if (isUserNameGiven != isPasswordGiven)
        {
            return ValidationResult.Error("--username and --password must be given together.");
        }

        // "-u" or "-p" alone is given, but without a value. An empty password ("-p \"\"") is a value.
        if (isUserNameGiven &&
            (string.IsNullOrWhiteSpace(UserName!.Value) || Password!.Value is null))
        {
            return ValidationResult.Error("--username and --password must both have a value.");
        }

        return ValidationResult.Success();
    }

    /// <summary>
    /// The error for a depth option that's negative.
    /// </summary>
    /// <param name="option">The option, as it's typed, e.g. --object-depth.</param>
    /// <param name="depth">The option's value.</param>
    /// <returns>The error, or <see langword="null"/> when the depth isn't negative.</returns>
    protected static ValidationResult? GetNegativeDepthError(
        string option,
        int depth)
        => depth < 0
            ? ValidationResult.Error($"{option} can't be negative.")
            : null;
}