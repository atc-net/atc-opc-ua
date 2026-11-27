namespace Atc.Opc.Ua.Simulation.Layout.Resolving;

/// <summary>
/// The kinds of node in the address space.
/// </summary>
internal enum AddressSpaceNodeKind
{
    /// <summary>
    /// An object, e.g. a <c>Line</c> that holds variables.
    /// </summary>
    Object,

    /// <summary>
    /// A variable, e.g. a <c>temperature</c> with a value.
    /// </summary>
    Variable,
}