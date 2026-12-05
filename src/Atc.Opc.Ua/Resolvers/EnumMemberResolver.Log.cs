namespace Atc.Opc.Ua.Resolvers;

internal sealed partial class EnumMemberResolver
{
    [LoggerMessage(
        EventId = LoggingEventIdConstants.SessionReadDataTypeDefinitionFailed,
        Level = LogLevel.Trace,
        Message = "Reading DataTypeDefinition attribute for nodeId '{NodeId}' failed (not supported or not available)")]
    private partial void LogReadDataTypeDefinitionFailed(Exception ex, string nodeId);

    [LoggerMessage(
        EventId = LoggingEventIdConstants.SessionReadEnumValuesFailed,
        Level = LogLevel.Trace,
        Message = "Reading EnumValues property for nodeId '{NodeId}' failed")]
    private partial void LogReadEnumValuesFailed(Exception ex, string nodeId);

    [LoggerMessage(
        EventId = LoggingEventIdConstants.SessionReadEnumStringsFailed,
        Level = LogLevel.Trace,
        Message = "Reading EnumStrings property for nodeId '{NodeId}' failed")]
    private partial void LogReadEnumStringsFailed(Exception ex, string nodeId);

    [LoggerMessage(
        EventId = LoggingEventIdConstants.SessionBrowsePropertyFailed,
        Level = LogLevel.Trace,
        Message = "Browsing for property '{PropertyName}' on nodeId '{NodeId}' failed")]
    private partial void LogBrowsePropertyFailed(Exception ex, string nodeId, string propertyName);
}