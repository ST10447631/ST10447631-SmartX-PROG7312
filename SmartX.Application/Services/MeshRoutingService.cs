using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;
using SmartX.Domain.Mesh;

namespace SmartX.Application.Services;

// Stateless: every call reads the registry first, then computes on a snapshot. No registry
// lock is held while the algorithms run, so no lock cycles are possible.
public class MeshRoutingService(MeshGraph graph, ILiveDeviceRegistry registry) : IMeshRoutingService
{
    private static readonly IReadOnlySet<string> NoneDown = new HashSet<string>();

    private sealed record Snapshot(
        HashSet<string> Down, HashSet<string> ErrorMacs, MstResult Current, Dictionary<string, int> Hops);

    private Snapshot Take()
    {
        // Registry keys look like "ESP32-014:DISCONNECTED": strip everything after the LAST colon.
        var down = registry.GetDisconnectedDevices()
            .Select(MacOf)
            .Where(mac => mac != MeshGraph.GatewayId && graph.Contains(mac))
            .ToHashSet();
        var errors = registry.GetActiveErrors().Select(MacOf).ToHashSet();

        return new Snapshot(
            down,
            errors,
            MeshAlgorithms.Prim(graph, MeshGraph.GatewayId, down),
            MeshAlgorithms.Bfs(graph, MeshGraph.GatewayId, down));
    }

    private static string MacOf(string registryKey)
    {
        int colon = registryKey.LastIndexOf(':');
        return colon < 0 ? registryKey : registryKey[..colon];
    }

    private static string StateOf(string id, Snapshot s)
    {
        if (id == MeshGraph.GatewayId) return "Gateway";
        if (s.Down.Contains(id)) return "Down";
        return s.Hops.ContainsKey(id) ? "Up" : "Unreachable";
    }

    private static int? HopsInTree(MstResult mst, string id)
    {
        var path = mst.PathToRoot(id);
        return path is null ? null : path.Count - 1;
    }

    private static bool IsTreeEdge(MstResult mst, MeshLink link) =>
        (mst.Parent.TryGetValue(link.From, out var p) && p == link.To) ||
        (mst.Parent.TryGetValue(link.To, out var q) && q == link.From);

    public TopologyDto GetTopology()
    {
        var s = Take();
        var healthy = MeshAlgorithms.Prim(graph, MeshGraph.GatewayId, NoneDown);

        var nodes = graph.Nodes
            .OrderBy(n => n.Id, StringComparer.Ordinal)
            .Select(n => new MeshNodeDto(
                n.Id, n.Subnet, n.X, n.Y, StateOf(n.Id, s),
                s.ErrorMacs.Contains(n.Id),
                HopsInTree(s.Current, n.Id),
                s.Current.Parent.GetValueOrDefault(n.Id)))
            .ToList();

        var links = graph.Links
            .Select(l => new MeshLinkDto(
                l.From, l.To, Math.Round(l.DistanceMetres, 1), Math.Round(l.Cost, 2),
                IsTreeEdge(s.Current, l)))
            .ToList();

        var summary = new TopologySummaryDto(
            nodes.Count(n => n.State == "Up"),
            nodes.Count(n => n.State == "Down"),
            nodes.Count(n => n.State == "Unreachable"),
            links.Count,
            Math.Round(s.Current.TotalCost, 2),
            Math.Round(healthy.TotalCost, 2),
            graph.RadioRangeMetres,
            graph.PathLossExponent);

        return new TopologyDto(nodes, links, summary);
    }

    public RouteDto? GetRoute(string deviceMac)
    {
        if (!graph.TryGetNode(deviceMac, out var node)) return null;

        var s = Take();
        string state = StateOf(node.Id, s);

        if (state == "Down")
            return new RouteDto(node.Id, node.Subnet, state, [], 0, 0, "The node is down, so it has no active route.");
        if (state == "Unreachable")
            return new RouteDto(node.Id, node.Subnet, state, [], 0, 0, "The node is up but every path to the gateway is cut.");

        var path = s.Current.PathToRoot(node.Id)!;
        return new RouteDto(
            node.Id, node.Subnet, state, path, path.Count - 1,
            Math.Round(s.Current.CostToRoot(node.Id), 2), null);
    }

    public RerouteReportDto GetReroutes()
    {
        var s = Take();
        // Baseline: the same mesh with every node up.
        var healthy = MeshAlgorithms.Prim(graph, MeshGraph.GatewayId, NoneDown);
        var reroutes = new List<RerouteDto>();

        foreach (var node in graph.Nodes.OrderBy(n => n.Id, StringComparer.Ordinal))
        {
            // A down node has no route of its own; it is listed under DownNodes instead.
            if (node.Id == MeshGraph.GatewayId || s.Down.Contains(node.Id)) continue;

            var oldPath = healthy.PathToRoot(node.Id)!;
            var newPath = s.Current.PathToRoot(node.Id);
            double oldCost = Math.Round(healthy.CostToRoot(node.Id), 2);

            if (newPath is null)
                reroutes.Add(new RerouteDto(node.Id, "Unreachable", oldPath, [], oldCost, null));
            else if (!oldPath.SequenceEqual(newPath))
                reroutes.Add(new RerouteDto(
                    node.Id, "Rerouted", oldPath, newPath, oldCost,
                    Math.Round(s.Current.CostToRoot(node.Id), 2)));
        }

        var downNodes = s.Down
            .OrderBy(id => id, StringComparer.Ordinal)
            .Select(id => new DownNodeDto(
                id,
                graph.Neighbours(id)
                    .Select(e => e.To)
                    .Where(n => !s.Down.Contains(n) && s.Current.Contains(n))
                    .OrderBy(n => n, StringComparer.Ordinal)
                    .ToList()))
            .ToList();

        return new RerouteReportDto(
            Math.Round(healthy.TotalCost, 2), Math.Round(s.Current.TotalCost, 2), reroutes, downNodes);
    }

    public ConnectivityDto? GetConnected(string? subnet)
    {
        string? filter = string.IsNullOrWhiteSpace(subnet) ? null : subnet.Trim().ToUpperInvariant();
        if (filter is not null && !graph.Nodes.Any(n => n.Id != MeshGraph.GatewayId && n.Subnet == filter))
            return null;

        var s = Take();
        var members = graph.Nodes
            .Where(n => n.Id != MeshGraph.GatewayId && (filter is null || n.Subnet == filter))
            .OrderBy(n => n.Id, StringComparer.Ordinal)
            .ToList();

        var connected = members
            .Where(n => s.Hops.ContainsKey(n.Id))
            .Select(n => new ConnectedNodeDto(n.Id, n.Subnet, s.Hops[n.Id]))
            .OrderBy(c => c.Hops)
            .ThenBy(c => c.DeviceMac, StringComparer.Ordinal)
            .ToList();

        var down = members.Where(n => s.Down.Contains(n.Id)).Select(n => n.Id).ToList();
        var unreachable = members
            .Where(n => !s.Down.Contains(n.Id) && !s.Hops.ContainsKey(n.Id))
            .Select(n => n.Id)
            .ToList();

        return new ConnectivityDto(filter, connected, down, unreachable);
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//