using System.Diagnostics.CodeAnalysis;

namespace SmartX.Domain.Mesh;

// The mesh as a graph: vertices are the gateway and the ESP32 sensors, edges are wireless
// links. An adjacency list (Dictionary of lists) keeps vertex lookup O(1) and lets BFS and
// Prim walk only the links a node actually has, instead of scanning every pair.
public class MeshGraph(double radioRangeMetres, double pathLossExponent)
{
    public const string GatewayId = "SMARTX-GW-01";

    private readonly Dictionary<string, MeshNode> _nodes = new();
    private readonly Dictionary<string, List<MeshEdge>> _adjacency = new();
    private readonly List<MeshLink> _links = new();

    public double RadioRangeMetres { get; } = radioRangeMetres;
    public double PathLossExponent { get; } = pathLossExponent;

    public IReadOnlyCollection<MeshNode> Nodes => _nodes.Values;
    public IReadOnlyList<MeshLink> Links => _links;

    public void AddNode(MeshNode node)
    {
        _nodes[node.Id] = node;
        _adjacency[node.Id] = new List<MeshEdge>();
    }

    // A wireless link works both ways, so it is stored on both ends.
    public void AddLink(string a, string b, double distanceMetres, double cost)
    {
        _links.Add(new MeshLink(a, b, distanceMetres, cost));
        _adjacency[a].Add(new MeshEdge(b, cost));
        _adjacency[b].Add(new MeshEdge(a, cost));
    }

    public bool Contains(string id) => _nodes.ContainsKey(id);

    public bool TryGetNode(string id, [NotNullWhen(true)] out MeshNode? node) =>
        _nodes.TryGetValue(id, out node);

    public IReadOnlyList<MeshEdge> Neighbours(string id)
    {
        if (_adjacency.TryGetValue(id, out var list)) return list;
        return Array.Empty<MeshEdge>();
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//