namespace Atc.Opc.Ua.CLI.Commands.Settings;

public sealed class ExecuteMethodCommandSettings : OpcUaBaseCommandSettings
{
    [CommandOption("--parent-node-id <PARENT-NODE-ID>")]
    [Description("OPC UA ParentNodeId")]
    public string ParentNodeId { get; init; } = string.Empty;

    [CommandOption("--method-node-id <METHOD-NODE-ID>")]
    [Description("OPC UA NodeId")]
    public string MethodNodeId { get; init; } = string.Empty;

    [CommandOption("--argument <ARGUMENT>")]
    [Description("An input argument as text, converted by the data type the method gives it, e.g. 21.5, True or 8 for an enum. Repeat it for each argument, in the method's order.")]
    public string[] Arguments { get; init; } = [];

    public override ValidationResult Validate()
    {
        var validationResult = base.Validate();
        if (!validationResult.Successful)
        {
            return validationResult;
        }

        if (string.IsNullOrWhiteSpace(ParentNodeId))
        {
            return ValidationResult.Error("--parent-node-id is not set.");
        }

        return string.IsNullOrWhiteSpace(MethodNodeId)
            ? ValidationResult.Error("--method-node-id is not set.")
            : ValidationResult.Success();
    }
}