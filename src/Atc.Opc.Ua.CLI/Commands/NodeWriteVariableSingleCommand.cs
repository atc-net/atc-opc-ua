namespace Atc.Opc.Ua.CLI.Commands;

internal sealed class NodeWriteVariableSingleCommand : AsyncCommand<WriteNodeCommandSettings>
{
    private readonly OpcUaClientFactory clientFactory;
    private readonly ILogger<NodeWriteVariableSingleCommand> logger;

    public NodeWriteVariableSingleCommand(
        OpcUaClientFactory clientFactory,
        ILogger<NodeWriteVariableSingleCommand> logger)
    {
        this.clientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override Task<int> ExecuteAsync(
        CommandContext context,
        WriteNodeCommandSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return ExecuteInternalAsync(settings, cancellationToken);
    }

    private async Task<int> ExecuteInternalAsync(
        WriteNodeCommandSettings settings,
        CancellationToken cancellationToken)
    {
        await ConsoleHelper.WriteHeaderAsync(cancellationToken);

        return await OpcUaCommandRunner.RunAsync(
            clientFactory,
            settings,
            logger,
            async (client, ct) =>
            {
                logger.LogInformation("Connection succeeded");

                await client.WriteNodeTextAsync(settings.NodeId, settings.Value ?? string.Empty, ct);
                logger.LogInformation("Value is updated.");
            },
            cancellationToken);
    }
}