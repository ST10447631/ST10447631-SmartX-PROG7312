using SmartX.Application.Options;
using SmartX.Application.Services;
using SmartX.Domain.Mesh;
using SmartX.Infrastructure.Seeding;
using Xunit;

namespace SmartX.Tests;

public class MeshAlgorithmsTests
{
    private static readonly IReadOnlySet<string> NoneDown = new HashSet<string>();

    // Random sensors on a 100 x 100 plan, linked when within range (same cost rule as the real mesh).
    private static MeshGraph RandomGraph(int seed, int count, double range)
    {
        var rng = new Random(seed);
        var graph = new MeshGraph(range, 2);
        var points = new List<(string Id, double X, double Y)>();

        for (int i = 0; i < count; i++)
        {
            var p = (Id: $"N{i}", X: rng.NextDouble() * 100, Y: rng.NextDouble() * 100);
            points.Add(p);
            graph.AddNode(new MeshNode(p.Id, "A", p.X, p.Y));
        }

        for (int i = 0; i < count; i++)
        {
            for (int j = i + 1; j < count; j++)
            {
                double dx = points[i].X - points[j].X;
                double dy = points[i].Y - points[j].Y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance <= range)
                    graph.AddLink(points[i].Id, points[j].Id, distance, distance * distance / 100.0);
            }
        }
        return graph;
    }

    // Independent oracle: Kruskal's algorithm with union-find. Prim must reach the same total.
    private static double KruskalTotal(MeshGraph graph)
    {
        var parent = graph.Nodes.ToDictionary(n => n.Id, n => n.Id);

        string Find(string x)
        {
            while (parent[x] != x)
            {
                parent[x] = parent[parent[x]];
                x = parent[x];
            }
            return x;
        }

        double total = 0;
        foreach (var link in graph.Links.OrderBy(l => l.Cost))
        {
            string a = Find(link.From), b = Find(link.To);
            if (a == b) continue;
            parent[a] = b;
            total += link.Cost;
        }
        return total;
    }

    [Fact]
    public void Prim_MatchesKruskalAndUsesVMinusOneEdges()
    {
        int tested = 0;
        for (int seed = 1; seed <= 20; seed++)
        {
            var graph = RandomGraph(seed, 25, 60);
            // Skip the rare random layout that is not connected.
            if (MeshAlgorithms.Bfs(graph, "N0", NoneDown).Count < 25) continue;
            tested++;

            var mst = MeshAlgorithms.Prim(graph, "N0", NoneDown);

            Assert.Equal(24, mst.Parent.Count);
            Assert.Equal(KruskalTotal(graph), mst.TotalCost, 6);
        }
        Assert.True(tested >= 10, $"Only {tested} connected graphs were generated");
    }

    [Fact]
    public void Bfs_CountsFewestHopsAndSkipsDownNodes()
    {
        var graph = new MeshGraph(10, 2);
        foreach (var id in new[] { "G", "A", "B", "C", "D" })
            graph.AddNode(new MeshNode(id, "A", 0, 0));
        // G-A-B-C is a line, and G-D-C is a shortcut to C.
        graph.AddLink("G", "A", 1, 1);
        graph.AddLink("A", "B", 1, 1);
        graph.AddLink("B", "C", 1, 1);
        graph.AddLink("G", "D", 1, 1);
        graph.AddLink("D", "C", 1, 1);

        var hops = MeshAlgorithms.Bfs(graph, "G", NoneDown);
        Assert.Equal(2, hops["C"]);
        Assert.Equal(2, hops["B"]);

        // With D down, C is only reachable the long way round.
        var withoutD = MeshAlgorithms.Bfs(graph, "G", new HashSet<string> { "D" });
        Assert.False(withoutD.ContainsKey("D"));
        Assert.Equal(3, withoutD["C"]);
    }

    [Fact]
    public void SeededMesh_HealthyMst_RoutesSubnetCThroughRelay014()
    {
        var graph = MeshTopologySeeder.Build(new MeshOptions());
        var mst = MeshAlgorithms.Prim(graph, MeshGraph.GatewayId, NoneDown);

        Assert.Equal(38, graph.Links.Count);
        Assert.Equal(15, mst.Parent.Count);
        Assert.InRange(mst.TotalCost, 174.56, 174.58);
        Assert.Equal(KruskalTotal(graph), mst.TotalCost, 6);

        foreach (string mac in new[] { "ESP32-011", "ESP32-012", "ESP32-013", "ESP32-015" })
            Assert.Contains("ESP32-014", mst.PathToRoot(mac)!);
    }

    [Fact]
    public void SeededMesh_LosingRelay014_HealsThroughSubnetB()
    {
        var graph = MeshTopologySeeder.Build(new MeshOptions());
        var down = new HashSet<string> { "ESP32-014" };

        var mst = MeshAlgorithms.Prim(graph, MeshGraph.GatewayId, down);

        // Everyone else is still reachable and nobody routes through the dead relay.
        Assert.Equal(14, mst.Parent.Count);
        Assert.False(mst.Contains("ESP32-014"));
        Assert.Equal(
            new[] { "ESP32-015", "ESP32-006", MeshGraph.GatewayId },
            mst.PathToRoot("ESP32-015")!.ToArray());
        Assert.InRange(mst.TotalCost, 180.29, 180.31);
    }

    [Fact]
    public void SeededMesh_AllNeighboursDown_CutsNodeOff()
    {
        var graph = MeshTopologySeeder.Build(new MeshOptions());
        // 007 only hears 006, 008 and 009.
        var down = new HashSet<string> { "ESP32-006", "ESP32-008", "ESP32-009" };

        var mst = MeshAlgorithms.Prim(graph, MeshGraph.GatewayId, down);
        var hops = MeshAlgorithms.Bfs(graph, MeshGraph.GatewayId, down);

        Assert.False(mst.Contains("ESP32-007"));
        Assert.False(hops.ContainsKey("ESP32-007"));
        // 010 is not cut off: it still reaches the gateway through subnet C.
        Assert.True(mst.Contains("ESP32-010"));
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//