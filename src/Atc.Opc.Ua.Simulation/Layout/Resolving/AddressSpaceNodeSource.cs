namespace Atc.Opc.Ua.Simulation.Layout.Resolving;

/// <summary>
/// Where a node of the address space comes from.
/// </summary>
internal enum AddressSpaceNodeSource
{
    /// <summary>
    /// Written in the layout file, e.g. <c>Line</c> or <c>pump</c>.
    /// </summary>
    Layout,

    /// <summary>
    /// Created by the simulator for an array variable, e.g. <c>pump[0]</c>.
    /// </summary>
    ArrayElement,

    /// <summary>
    /// Created by the simulator for a structure variable's field, e.g. <c>pump[0].Speed</c>.
    /// </summary>
    StructureMember,
}