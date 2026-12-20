namespace Atc.Opc.Ua.CLI.Commands;

internal sealed class NodeReadDataTypeMultiCommand : AsyncCommand<ReadDataTypesCommandSettings>
{
    private readonly OpcUaClientFactory clientFactory;
    private readonly ILogger<NodeReadDataTypeMultiCommand> logger;

    public NodeReadDataTypeMultiCommand(
        OpcUaClientFactory clientFactory,
        ILogger<NodeReadDataTypeMultiCommand> logger)
    {
        this.clientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override Task<int> ExecuteAsync(
        CommandContext context,
        ReadDataTypesCommandSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return ExecuteInternalAsync(settings, cancellationToken);
    }

    private async Task<int> ExecuteInternalAsync(
        ReadDataTypesCommandSettings settings,
        CancellationToken cancellationToken)
    {
        await ConsoleHelper.WriteHeaderAsync(cancellationToken);

        var nodeIds = settings.NodeIds;

        return await OpcUaCommandRunner.RunAsync(
            clientFactory,
            settings,
            logger,
            async (client, ct) =>
            {
                var enumDataTypes = await client.ReadEnumDataTypesAsync(nodeIds, ct);
                foreach (var enumDataType in enumDataTypes)
                {
                    enumDataType.Render(logger);
                    AnsiConsole.WriteLine();
                }
            },
            cancellationToken);
    }
}