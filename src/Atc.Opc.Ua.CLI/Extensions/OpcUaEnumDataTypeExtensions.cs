namespace Atc.Opc.Ua.CLI.Extensions;

internal static class OpcUaEnumDataTypeExtensions
{
    /// <summary>
    /// Shows an enum data type: its name, node id and description in the log, then its members as a table, by value.
    /// </summary>
    /// <param name="enumDataType">The enum data type.</param>
    /// <param name="logger">The command's logger.</param>
    public static void Render(
        this OpcUaEnumDataType enumDataType,
        ILogger logger)
    {
        logger.LogInformation("Enum DataType: {Name} ({NodeId})", enumDataType.Name, enumDataType.NodeId);
        logger.LogInformation("HasEnumValues: {HasEnumValues}", enumDataType.HasEnumValues);

        if (!string.IsNullOrEmpty(enumDataType.Description))
        {
            logger.LogInformation("Description: {Description}", enumDataType.Description);
        }

        logger.LogInformation("Members ({Count}):", enumDataType.Members.Count);

        var table = new Table();
        table.AddColumn("Value");
        table.AddColumn("Name");
        table.AddColumn("DisplayName");
        table.AddColumn("Description");

        foreach (var member in enumDataType.Members.OrderBy(x => x.Value))
        {
            table.AddRow(
                member.Value.ToString(CultureInfo.InvariantCulture),
                member.Name,
                member.DisplayName,
                member.Description);
        }

        AnsiConsole.Write(table);
    }
}