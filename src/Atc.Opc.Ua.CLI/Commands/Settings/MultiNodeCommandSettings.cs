namespace Atc.Opc.Ua.CLI.Commands.Settings;

public sealed class MultiNodeCommandSettings : OpcUaBaseCommandSettings
{
    [CommandOption("-n|--node-id <NODE-ID>")]
    [Description("OPC UA NodeIds")]
    public string[] NodeIds { get; init; } = [];

    [CommandOption("--include-sample-values")]
    [Description("Indicates if sample values for the nodes should be included.")]
    [DefaultValue(false)]
    public bool IncludeSampleValues { get; init; }

    [CommandOption("--node-variable-read-depth")]
    [Description("Sets the max depth for variable hierarchy retrieval. Default set to 0.")]
    [DefaultValue(0)]
    public int NodeVariableReadDepth { get; init; }

    public override ValidationResult Validate()
    {
        var validationResult = base.Validate();
        if (!validationResult.Successful)
        {
            return validationResult;
        }

        if (NodeIds.Length == 0)
        {
            return ValidationResult.Error("--node-id is not set.");
        }

        return GetNegativeDepthError("--node-variable-read-depth", NodeVariableReadDepth)
            ?? ValidationResult.Success();
    }
}