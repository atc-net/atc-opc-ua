namespace Atc.Opc.Ua.Simulation.Tests.Simulators;

/// <summary>
/// A simulator with writable variables, a Float and an enum, and read-only ones: a Float, a structure and an array,
/// for the write tests.
/// </summary>
public sealed class WritableSimulator : SimulatorFixture
{
    protected override string Layout
        => """
        {
          "namespaces": [ "urn:atc:sim:plant" ],
          "dataTypes": [
            { "name": "Mode", "kind": "Enum", "nodeId": "ns=2;s=ModeType", "values": { "Stop": 4, "Run": 8 } },
            { "name": "Pair", "kind": "Structure", "nodeId": "ns=2;s=PairType", "fields": [ { "name": "A", "type": "Int32" } ] }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "setpoint", "nodeId": "ns=2;s=Line.setpoint", "dataType": "Float", "initialValue": 21.5, "writable": true },
              { "variable": "mode", "nodeId": "ns=2;s=Line.mode", "dataType": "Mode", "initialValue": "Run", "writable": true },
              { "variable": "temperature", "nodeId": "ns=2;s=Line.temperature", "dataType": "Float", "initialValue": 19.5 },
              { "variable": "pair", "nodeId": "ns=2;s=Line.pair", "dataType": "Pair" },
              { "variable": "levels", "nodeId": "ns=2;s=Line.levels", "dataType": "Float", "arrayOf": { "count": 2, "name": "levels[{i}]" } }
            ] }
          ]
        }
        """;
}