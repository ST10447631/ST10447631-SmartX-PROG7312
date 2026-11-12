using SmartX.Domain.Collections;
using SmartX.Domain.Mesh;

namespace SmartX.Application.Services;

// A spanning tree grown from the gateway. Parent is the next-hop table: following
// parents from any node leads to the gateway, which is the node's route.
public sealed class MstResult(
    string root,
    Dictionary<string, string> parent,
    Dictionary<string, double> linkCost,
    double totalCost)
{
    public string Root { get; } = root;
    public IReadOnlyDictionary<string, string> Parent { get; } = parent;       // child -> parent
    public IReadOnlyDictionary<string, double> LinkCost { get; } = linkCost;   // child -> cost of its link to the parent
    public double TotalCost { get; } = totalCost;

    public bool Contains(string id) => id == Root || Parent.ContainsKey(id);

    // Node first, gateway last. Null when the node is not in the tree.
    public IReadOnlyList<string>? PathToRoot(string id)
    {
        if (!Contains(id)) return null;

        var path = new List<string> { id };
        while (path[^1] != Root) path.Add(Parent[path[^1]]);
        return path;
    }

    public double CostToRoot(string id)
    {
        double cost = 0;
        string current = id;
        while (current != Root)
        {
            cost += LinkCost[current];
            current = Parent[current];
        }
        return cost;
    }
}

// Pure graph algorithms. No registry, no locks: the caller passes the set of nodes that are down.
public static class MeshAlgorithms
{
    // Prim's minimum spanning tree, started at the gateway. The MinHeap always yields the
    // cheapest link that reaches a new node. O(E log V).
    public static MstResult Prim(MeshGraph graph, string root, IReadOnlySet<string> down)
    {
        var parent = new Dictionary<string, string>();
        var linkCost = new Dictionary<string, double>();
        var visited = new HashSet<string>();
        double total = 0;

        // Each heap entry is (node to add, node it came from), ordered by link cost.
        var heap = new MinHeap<(string Node, string? From), double>();
        heap.Enqueue((root, null), 0);

        while (heap.TryDequeue(out var entry, out double cost))
        {
            // Lazy deletion: a node can be queued several times. Only the first (cheapest)
            // pop counts, later ones are skipped.
            if (!visited.Add(entry.Node)) continue;

            if (entry.From is not null)
            {
                parent[entry.Node] = entry.From;
                linkCost[entry.Node] = cost;
                total += cost;
            }

            foreach (var edge in graph.Neighbours(entry.Node))
            {
                if (visited.Contains(edge.To) || down.Contains(edge.To)) continue;
                heap.Enqueue((edge.To, entry.Node), edge.Cost);
            }
        }

        return new MstResult(root, parent, linkCost, total);
    }

    // Breadth-first search from the root over nodes that are up. Returns the fewest hops to
    // every reachable node. A node missing from the result is cut off.
    public static Dictionary<string, int> Bfs(MeshGraph graph, string root, IReadOnlySet<string> down)
    {
        var hops = new Dictionary<string, int> { [root] = 0 };
        var queue = new Queue<string>();
        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            string current = queue.Dequeue();
            foreach (var edge in graph.Neighbours(current))
            {
                if (down.Contains(edge.To) || hops.ContainsKey(edge.To)) continue;
                hops[edge.To] = hops[current] + 1;
                queue.Enqueue(edge.To);
            }
        }

        return hops;
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//