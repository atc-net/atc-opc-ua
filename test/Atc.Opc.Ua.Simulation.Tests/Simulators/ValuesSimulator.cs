namespace Atc.Opc.Ua.Simulation.Tests.Simulators;

/// <summary>
/// A simulator with values of every kind, for the value tests, on a fake clock at 2026-11-30 08:00 UTC.
/// </summary>
public sealed class ValuesSimulator : SimulatorFixture
{
    protected override string Layout
        => """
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
                          { "name": "mode", "type": "Mode" }, { "name": "lastSeen", "type": "DTL" } ] }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "count", "nodeId": "ns=2;s=Line.count", "dataType": "Int32", "initialValue": 7 },
              { "variable": "level", "nodeId": "ns=2;s=Line.level", "dataType": "Float" },
              { "variable": "mode", "nodeId": "ns=2;s=Line.mode", "dataType": "Mode", "initialValue": "Run" },
              { "variable": "modes", "nodeId": "ns=2;s=Line.modes", "dataType": "Mode",
                "arrayOf": { "count": 2, "name": "modes[{i}]" }, "initialValue": [ "Stop", "Run" ] },
              { "variable": "slot", "nodeId": "ns=2;s=Line.slot", "dataType": "Slot",
                "initialValue": { "deviceId": "pump-1", "deviceValue": 21.5, "mode": "Run",
                                  "lastSeen": { "YEAR": 2026, "MONTH": 11, "DAY": 30 } } },
              { "variable": "slots", "nodeId": "ns=2;s=Line.slots", "dataType": "Slot",
                "arrayOf": { "count": 2, "name": "slots[{i}]" },
                "initialValue": [ { "deviceId": "pump-1" }, { "deviceId": "pump-2" } ] }
            ] }
          ]
        }
        """;

    protected override TimeProvider? Clock
        => new FakeTimeProvider(new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero));
}