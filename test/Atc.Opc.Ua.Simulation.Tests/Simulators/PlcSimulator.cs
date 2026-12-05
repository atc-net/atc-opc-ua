namespace Atc.Opc.Ua.Simulation.Tests.Simulators;

/// <summary>
/// A simulator that looks like an S7 PLC, for the tests of what a client and a scanner see.
/// </summary>
/// <remarks>
/// <code>
/// DeviceSet                 object, ns=2;i=5001
/// └─ Manufacturer           String
/// Plant                     object, ns=3;s="Root.Objects.Plant"
/// ├─ Header                 object
/// │  ├─ name                String
/// │  ├─ heartbeat           UInt32, without a value
/// │  ├─ mode                OperatingMode (enum)
/// │  └─ clock               DTL (structure)
/// └─ slots                  an array of 3 Slot structures: full, partly filled, empty
/// </code>
/// </remarks>
public sealed class PlcSimulator : SimulatorFixture
{
    protected override string Layout
        => """
        {
          "namespaces": [
            "urn:atc:sim:di",   // ns=2 (ns=0 and ns=1 are OPC UA's and the server's own)
            "urn:atc:sim:plc"   // ns=3
          ],
          "dataTypes": [
            { "name": "DTL", "kind": "Structure", "nodeId": "ns=3;s=\"Root.Types.DTL\"",
              "fields": [ { "name": "YEAR", "type": "UInt16" }, { "name": "MONTH", "type": "Byte" }, { "name": "DAY", "type": "Byte" },
                          { "name": "WEEKDAY", "type": "Byte" }, { "name": "HOUR", "type": "Byte" }, { "name": "MINUTE", "type": "Byte" },
                          { "name": "SECOND", "type": "Byte" }, { "name": "NANOSECOND", "type": "UInt32" } ] },
            { "name": "OperatingMode", "kind": "Enum", "nodeId": "ns=3;s=\"Root.Types.OperatingMode\"",
              "values": { "Off": 0, "Manual": 1, "Auto": 2 } },
            { "name": "Slot", "kind": "Structure", "nodeId": "ns=3;s=\"Root.Types.Slot\"",
              "fields": [ { "name": "deviceId", "type": "String" }, { "name": "deviceValue", "type": "Float" },
                          { "name": "online", "type": "Boolean" }, { "name": "mode", "type": "OperatingMode" },
                          { "name": "lastSeen", "type": "DTL" } ] }
          ],
          "nodes": [
            { "object": "DeviceSet", "nodeId": "ns=2;i=5001", "children": [
              { "variable": "Manufacturer", "nodeId": "ns=2;i=6001", "dataType": "String", "initialValue": "Atc" }
            ] },
            { "object": "Plant", "nodeId": "ns=3;s=\"Root.Objects.Plant\"", "children": [
              { "object": "Header", "nodeId": "ns=3;s=\"Root.Objects.Plant.Header\"", "children": [
                { "variable": "name", "nodeId": "ns=3;s=\"Root.Objects.Plant.Header.name\"", "dataType": "String",
                  "initialValue": "Line 1" },
                { "variable": "heartbeat", "nodeId": "ns=3;s=\"Root.Objects.Plant.Header.heartbeat\"", "dataType": "UInt32" },
                { "variable": "mode", "nodeId": "ns=3;s=\"Root.Objects.Plant.Header.mode\"", "dataType": "OperatingMode",
                  "initialValue": "Auto" },
                { "variable": "clock", "nodeId": "ns=3;s=\"Root.Objects.Plant.Header.clock\"", "dataType": "DTL",
                  "initialValue": { "YEAR": 2026, "MONTH": 11, "DAY": 30 } }
              ] },
              { "variable": "slots", "nodeId": "ns=3;s=\"Root.Objects.Plant.slots\"", "dataType": "Slot",
                "arrayOf": { "count": 3, "name": "slots[{i}]" },
                "initialValue": [ { "deviceId": "pump-1", "deviceValue": 21.5, "online": true, "mode": "Auto" },
                                  { "deviceId": "pump-2", "mode": "Manual" },
                                  { } ] }
            ] }
          ]
        }
        """;
}