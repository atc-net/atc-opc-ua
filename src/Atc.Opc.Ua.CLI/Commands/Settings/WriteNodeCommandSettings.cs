namespace Atc.Opc.Ua.CLI.Commands.Settings;

public sealed class WriteNodeCommandSettings : OpcUaBaseCommandSettings
{
    [CommandOption("-n|--node-id <NODE-ID>")]
    [Description("OPC UA NodeId")]
    public string NodeId { get; init; } = string.Empty;

    [CommandOption("--value <VALUE>")]
    [Description("The value as text, converted by the variable's own data type, e.g. 21.5, True or 8 for an enum")]
    public string? Value { get; init; }

    public override ValidationResult Validate()
    {
        var validationResult = base.Validate();
        if (!validationResult.Successful)
        {
            return validationResult;
        }

        if (string.IsNullOrWhiteSpace(NodeId))
        {
            return ValidationResult.Error("--node-id is not set.");
        }

        // An empty text is a valid value for a String variable, so only a missing --value is an error.
        return Value is null
            ? ValidationResult.Error("--value is not set.")
            : ValidationResult.Success();
    }
}