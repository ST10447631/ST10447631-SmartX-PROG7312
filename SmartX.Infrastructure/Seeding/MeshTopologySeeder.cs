using SmartX.Application.Options;
using SmartX.Domain.Mesh;

namespace SmartX.Infrastructure.Seeding;

// Builds the mesh from a hand-placed site plan (metres). A link exists when two nodes are
// within radio range, and its cost grows with distance squared (a simplified free-space
// model). That makes several short hops cheaper than one long hop, which is the reason
// real meshes relay. The positions were checked with a script: the mesh is connected,
// every node has 3+ links, and ESP32-014 relays subnet C towards the gateway.
public static class MeshTopologySeeder
{
    private static readonly (string Id, string Subnet, double X, double Y)[] Layout =
    [
        (MeshGraph.GatewayId, "Gateway", 107, 12),

        // Subnet A
        ("ESP32-001", "A", 62, 20),
        ("ESP32-002", "A", 24, 33),
        ("ESP32-003", "A", 58, 54),
        ("ESP32-004", "A", 42, 109),
        ("ESP32-005", "A", 25, 91),

        // Subnet B
        ("ESP32-006", "B", 141, 27),
        ("ESP32-007", "B", 180, 50),
        ("ESP32-008", "B", 163, 80),
        ("ESP32-009", "B", 181, 92),
        ("ESP32-010", "B", 157, 111),

        // Subnet C (014 is its uplink to the gateway)
        ("ESP32-011", "C", 89, 93),
        ("ESP32-012", "C", 113, 94),
        ("ESP32-013", "C", 108, 115),
        ("ESP32-014", "C", 104, 40),
        ("ESP32-015", "C", 113, 59),
    ];

    public static MeshGraph Build(MeshOptions options)
    {
        var graph = new MeshGraph(options.RadioRangeMetres, options.PathLossExponent);

        foreach (var n in Layout)
            graph.AddNode(new MeshNode(n.Id, n.Subnet, n.X, n.Y));

        for (int i = 0; i < Layout.Length; i++)
        {
            for (int j = i + 1; j < Layout.Length; j++)
            {
                double dx = Layout[i].X - Layout[j].X;
                double dy = Layout[i].Y - Layout[j].Y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance > options.RadioRangeMetres) continue;

                double cost = Math.Pow(distance, options.PathLossExponent) / 100.0;
                graph.AddLink(Layout[i].Id, Layout[j].Id, distance, cost);
            }
        }

        return graph;
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//