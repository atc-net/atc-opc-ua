namespace Atc.Opc.Ua.Simulation.Layout.Resolving;

/// <summary>
/// A field of a structure data type, with its type looked up, e.g. <c>Speed</c> of the built-in type Float.
/// </summary>
/// <param name="Name">The field's name, e.g. <c>Speed</c>.</param>
/// <param name="Type">The field's type, e.g. the built-in type Float, or the layout's <c>DTL</c> structure.</param>
internal sealed record AddressSpaceField(
    string Name,
    AddressSpaceType Type);