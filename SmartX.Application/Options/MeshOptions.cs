namespace SmartX.Application.Options;

public class MeshOptions
{
    public const string SectionName = "Mesh";

    // A link exists only when two nodes are within this distance.
    public double RadioRangeMetres { get; set; } = 60;

    // Simplified free-space model: link cost = distance^exponent / 100.
    public double PathLossExponent { get; set; } = 2;
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//