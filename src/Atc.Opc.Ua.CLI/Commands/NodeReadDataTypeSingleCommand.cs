namespace Atc.Opc.Ua.CLI.Commands;

internal sealed class NodeReadDataTypeSingleCommand : AsyncCommand<ReadDataTypeCommandSettings>
{
    private readonly OpcUaClientFactory clientFactory;
    private readonly ILogger<NodeReadDataTypeSingleCommand> logger;

    public NodeReadDataTypeSingleCommand(
        OpcUaClientFactory clientFactory,
        ILogger<NodeReadDataTypeSingleCommand> logger)
    {
        this.clientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override Task<int> ExecuteAsync(
        CommandContext context,
        ReadDataTypeCommandSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return ExecuteInternalAsync(settings, cancellationToken);
    }

    private async Task<int> ExecuteInternalAsync(
        ReadDataTypeCommandSettings settings,
        CancellationToken cancellationToken)
    {
        await ConsoleHelper.WriteHeaderAsync(cancellationToken);

        var nodeId = settings.NodeId;

        return await OpcUaCommandRunner.RunAsync(
            clientFactory,
            settings,
            logger,
            async (client, ct) =>
            {
                var enumDataType = await client.ReadEnumDataTypeAsync(nodeId, ct)
                                   ?? throw OpcUaCommandRunner.NodeNotFound(nodeId);

                enumDataType.Render(logger);
            },
            cancellationToken);
    }
}