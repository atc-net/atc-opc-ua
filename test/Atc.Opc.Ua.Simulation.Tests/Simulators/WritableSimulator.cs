namespace Atc.Opc.Ua.Simulation.Tests.Simulators;

/// <summary>
/// A simulator with writable variables, a Float and an enum, and a read-only one, for the write tests.
/// </summary>
public sealed class WritableSimulator : SimulatorFixture
{
    protected override string Layout
        => """
        {
          "namespaces": [ "urn:atc:sim:plant" ],
          "dataTypes": [
            { "name": "Mode", "kind": "Enum", "nodeId": "ns=2;s=ModeType", "values": { "Stop": 4, "Run": 8 } }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "setpoint", "nodeId": "ns=2;s=Line.setpoint", "dataType": "Float", "initialValue": 21.5, "writable": true },
              { "variable": "mode", "nodeId": "ns=2;s=Line.mode", "dataType": "Mode", "initialValue": "Run", "writable": true },
              { "variable": "temperature", "nodeId": "ns=2;s=Line.temperature", "dataType": "Float", "initialValue": 19.5 }
            ] }
          ]
        }
        """;
}