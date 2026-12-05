namespace Atc.Opc.Ua.Simulation.Tests.Values;

public sealed class StructureEncoderTests
{
    /// <summary>
    /// A slot with text, a number, a switch, an enumeration and a nested DTL. With its initial value, it's the value
    /// OPC Publisher decoded as <c>{ "deviceId": "pump-1 ÆØÅ", "deviceValue": 21.5, …, "lastSeen": { "YEAR": 2026, … } }</c>.
    /// </summary>
    private const string SlotLayout = """
        {
          "namespaces": [ "urn:atc:sim:plant" ],
          "dataTypes": [
            { "name": "DTL", "kind": "Structure", "nodeId": "ns=2;s=DtlType",
              "fields": [ { "name": "YEAR", "type": "UInt16" }, { "name": "MONTH", "type": "Byte" }, { "name": "DAY", "type": "Byte" },
                          { "name": "WEEKDAY", "type": "Byte" }, { "name": "HOUR", "type": "Byte" }, { "name": "MINUTE", "type": "Byte" },
                          { "name": "SECOND", "type": "Byte" }, { "name": "NANOSECOND", "type": "UInt32" } ] },
            { "name": "Mode", "kind": "Enum", "nodeId": "ns=2;s=ModeType", "values": { "Stop": 4, "Run": 8 } },
            { "name": "Slot", "kind": "Structure", "nodeId": "ns=2;s=SlotType",
              "fields": [ { "name": "deviceId", "type": "String" }, { "name": "deviceValue", "type": "Float" },
                          { "name": "online", "type": "Boolean" }, { "name": "mode", "type": "Mode" },
                          { "name": "lastSeen", "type": "DTL" } ] }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "slot", "nodeId": "ns=2;s=Line.slot", "dataType": "Slot",
                "initialValue": { "deviceId": "pump-1 ÆØÅ", "deviceValue": 21.5, "online": true, "mode": "Run",
                                  "lastSeen": { "YEAR": 2026, "MONTH": 11, "DAY": 28, "WEEKDAY": 7, "HOUR": 14, "MINUTE": 30,
                                                "SECOND": 15, "NANOSECOND": 250000000 } } },
              { "variable": "empty", "nodeId": "ns=2;s=Line.empty", "dataType": "Slot" },
              { "variable": "count", "nodeId": "ns=2;s=Line.count", "dataType": "Int32" }
            ] }
          ]
        }
        """;

    private static readonly IServiceMessageContext Context = ServiceMessageContext.CreateEmpty(DefaultTelemetry.Create(_ => { }));

    [Fact]
    public void Encode_SlotWithItsInitialValue_ShouldBeTheBytesOpcPublisherDecoded()
    {
        // Arrange
        var slot = FindNode("ns=2;s=Line.slot");
        var deviceId = "0D000000" + "70756D702D3120C386C398C385"; // 13 bytes of UTF-8: "pump-1 ÆØÅ"
        var deviceValue = "0000AC41"; // 21.5
        var online = "01"; // true
        var mode = "08000000"; // Run = 8
        var lastSeen = "EA07" + "0B" + "1C" + "07" + "0E" + "1E" + "0F" + "80B2E60E"; // 2026, 11, 28, 7, 14, 30, 15, 250000000

        // Act
        var value = StructureEncoder.Encode(slot, InitialValue, Context);

        // Assert
        value.TypeId.Should().Be(new ExpandedNodeId(new NodeId("SlotType.DefaultBinary", 2)));
        value.TryGetAsBinary(out var body).Should().BeTrue();
        Convert.ToHexString(body.ToArray()).Should().Be(deviceId + deviceValue + online + mode + lastSeen);
    }

    [Fact]
    public void Encode_SlotWithoutValues_ShouldBeZerosAndEmptyText()
    {
        // Arrange
        var empty = FindNode("ns=2;s=Line.empty");
        var deviceId = "00000000"; // empty text, length 0; null text would be FFFFFFFF
        var deviceValue = "00000000";
        var online = "00";
        var mode = "00000000";
        var lastSeen = "000000000000000000000000";

        // Act
        var value = StructureEncoder.Encode(empty, InitialValue, Context);

        // Assert
        value.TryGetAsBinary(out var body).Should().BeTrue();
        Convert.ToHexString(body.ToArray()).Should().Be(deviceId + deviceValue + online + mode + lastSeen);
    }

    [Fact]
    public void Encode_NotAStructure_ShouldThrow()
    {
        // Arrange
        var count = FindNode("ns=2;s=Line.count");

        // Act
        var act = () => StructureEncoder.Encode(count, InitialValue, Context);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("'ns=2;s=Line.count' isn't a structure.*");
    }

    private static Variant InitialValue(AddressSpaceNode member)
        => LayoutValueConverter.Convert(member.DataType, member.InitialValue);

    private static AddressSpaceNode FindNode(string nodeId)
        => LayoutFileResolver.Resolve(LayoutFileReader.Parse(SlotLayout, "slot.layout.json"))
            .AllNodes()
            .Single(node => node.NodeId.ToString() == nodeId);
}