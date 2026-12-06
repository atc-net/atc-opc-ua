namespace Atc.Opc.Ua.CLI.Commands.Settings;

public sealed class ReadDataTypesCommandSettings : OpcUaBaseCommandSettings
{
    [CommandOption("-n|--node-id <NODE-ID>")]
    [Description("OPC UA DataType NodeIds")]
    public string[] NodeIds { get; init; } = [];

    public override ValidationResult Validate()
    {
        var validationResult = base.Validate();
        if (!validationResult.Successful)
        {
            return validationResult;
        }

        return NodeIds.Length == 0
            ? ValidationResult.Error("--node-id is not set.")
            : ValidationResult.Success();
    }
}