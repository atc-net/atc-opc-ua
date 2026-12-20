namespace Atc.Opc.Ua.CLI.Tests.Extensions;

public sealed class OpcUaEnumDataTypeExtensionsTests
{
    [Fact]
    public void Render_EnumWithDescription_ShouldLogNameHasEnumValuesDescriptionAndMemberCount()
    {
        // Arrange
        var logger = new FakeLogger();
        var enumDataType = CreateEnumDataType("The state of a pump.");

        // Act
        enumDataType.Render(logger);

        // Assert
        logger.Collector.GetSnapshot().Select(x => x.Message).Should().Equal(
            "Enum DataType: PumpState (ns=2;i=3001)",
            "HasEnumValues: True",
            "Description: The state of a pump.",
            "Members (2):");
    }

    [Fact]
    public void Render_EnumWithoutDescription_ShouldLeaveOutTheDescriptionLine()
    {
        // Arrange
        var logger = new FakeLogger();
        var enumDataType = CreateEnumDataType(description: string.Empty);

        // Act
        enumDataType.Render(logger);

        // Assert
        logger.Collector.GetSnapshot().Select(x => x.Message).Should().Equal(
            "Enum DataType: PumpState (ns=2;i=3001)",
            "HasEnumValues: True",
            "Members (2):");
    }

    private static OpcUaEnumDataType CreateEnumDataType(string description)
        => new()
        {
            NodeId = "ns=2;i=3001",
            Name = "PumpState",
            DisplayName = "PumpState",
            HasEnumValues = true,
            Description = description,
            Members =
            [
                new OpcUaEnumMember { Value = 1, Name = "Running", DisplayName = "Running", Description = "The pump runs." },
                new OpcUaEnumMember { Value = 0, Name = "Stopped", DisplayName = "Stopped", Description = "The pump is stopped." },
            ],
        };
}