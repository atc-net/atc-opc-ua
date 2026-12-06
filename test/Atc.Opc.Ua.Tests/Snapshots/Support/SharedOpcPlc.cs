namespace Atc.Opc.Ua.Tests.Snapshots.Support;

/// <summary>
/// The test classes that use the OPC PLC simulator share one container: it binds the fixed port 50000, so two can't run
/// at the same time. The classes in this collection run one after another.
/// </summary>
[CollectionDefinition(nameof(SharedOpcPlc))]
public sealed class SharedOpcPlc : ICollectionFixture<OpcPlcSimulator>;