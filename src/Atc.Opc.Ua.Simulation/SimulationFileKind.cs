namespace Atc.Opc.Ua.Simulation;

/// <summary>
/// The kinds of file the simulator reads.
/// </summary>
public enum SimulationFileKind
{
    /// <summary>
    /// A layout: the PLC's address space, e.g. <c>plant.layout.json</c>, with its namespaces, data types, objects and
    /// variables.
    /// </summary>
    Layout,

    /// <summary>
    /// A rules file: what changes, e.g. <c>plant.rules.json</c>, with its devices, generators and chaos scenarios.
    /// </summary>
    Rules,
}