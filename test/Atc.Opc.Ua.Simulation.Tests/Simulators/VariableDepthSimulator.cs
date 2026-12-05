namespace Atc.Opc.Ua.Simulation.Tests.Simulators;

/// <summary>
/// A simulator with a structure five levels deep, for the variable depth tests.
/// </summary>
/// <remarks>
/// <code>
/// Line                  object
/// ├─ count              its own variable, level 0
/// └─ pump               its own variable, level 0
///    └─ lastStart       level 1
///       └─ inner        level 2
///          └─ deep      level 3
///             └─ Z      level 4
/// </code>
/// </remarks>
public sealed class VariableDepthSimulator : SimulatorFixture
{
    protected override string Layout
        => """
        {
          "namespaces": [ "urn:atc:sim:plant" ],
          "dataTypes": [
            { "name": "Deep", "kind": "Structure", "nodeId": "ns=2;s=DeepType", "fields": [ { "name": "Z", "type": "Byte" } ] },
            { "name": "Inner", "kind": "Structure", "nodeId": "ns=2;s=InnerType", "fields": [ { "name": "deep", "type": "Deep" } ] },
            { "name": "Start", "kind": "Structure", "nodeId": "ns=2;s=StartType", "fields": [ { "name": "inner", "type": "Inner" } ] },
            { "name": "Motor", "kind": "Structure", "nodeId": "ns=2;s=MotorType", "fields": [ { "name": "lastStart", "type": "Start" } ] }
          ],
          "nodes": [
            { "object": "Line", "nodeId": "ns=2;s=Line", "children": [
              { "variable": "count", "nodeId": "ns=2;s=Line.count", "dataType": "Int32" },
              { "variable": "pump", "nodeId": "ns=2;s=Line.pump", "dataType": "Motor" }
            ] }
          ]
        }
        """;
}