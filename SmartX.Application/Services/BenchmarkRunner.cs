using System.Diagnostics;
using System.Runtime.InteropServices;
using SmartX.Application.DTOs;
using SmartX.Domain.Collections;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;
using SmartX.Domain.Mesh;

namespace SmartX.Application.Services;

// Separate synthetic data keeps timing experiments away from the running demo.
public static class BenchmarkRunner
{
    private const int Seed = 42;
    private const int HistoryBatch = 20;

    public static BenchmarkReportDto<HistoryBenchmarkRowDto> History(
        int maxSize, int repetitions, CancellationToken cancellationToken)
    {
        if (maxSize is < 1_000 or > 200_000)
            throw new ArgumentOutOfRangeException(nameof(maxSize));
        ValidateRepetitions(repetitions);

        var rows = new List<HistoryBenchmarkRowDto>();
        var epoch = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        foreach (int size in Sizes(maxSize, 1_000, 10_000, 100_000))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tree = new AvlTree<HistoryKey, HistoryEntry>();
            var list = new List<KeyValuePair<HistoryKey, HistoryEntry>>(size);

            // Chronological insertion also exercises balancing on sorted input.
            for (int i = 0; i < size; i++)
            {
                var key = new HistoryKey(epoch.AddMinutes(i), i);
                var value = new HistoryEntry(i % 100, AlertSeverity.Info);
                tree.Insert(key, value);
                list.Add(new KeyValuePair<HistoryKey, HistoryEntry>(key, value));
            }

            var random = new Random(Seed);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }

            // Always return 121 minute-spaced entries, with inclusive endpoints.
            // A fixed result size exposes the cost of searching a growing history.
            var from = new HistoryKey(epoch.AddMinutes(size / 2), long.MinValue);
            var to = new HistoryKey(epoch.AddMinutes(size / 2 + 120), long.MaxValue);

            List<KeyValuePair<HistoryKey, HistoryEntry>> QueryTree() =>
                tree.RangeQuery(from, to, false, int.MaxValue, out _);

            List<KeyValuePair<HistoryKey, HistoryEntry>> QueryList()
            {
                var matches = new List<KeyValuePair<HistoryKey, HistoryEntry>>();
                foreach (var item in list)
                    if (item.Key >= from && item.Key <= to)
                        matches.Add(item);

                // Both implementations return the same ordered result.
                matches.Sort((a, b) => a.Key.CompareTo(b.Key));
                return matches;
            }

            // Check complete results outside the timed section.
            var expected = QueryList();
            var actual = tree.RangeQuery(from, to, false, int.MaxValue, out int visited);
            if (actual.Count != 121 || !actual.SequenceEqual(expected))
                throw new InvalidOperationException("AVL and list results differ.");

            Func<int> avl = () => QueryTree().Count;
            Func<int> linear = () => QueryList().Count;
            for (int i = 0; i < 5; i++)
            {
                avl();
                linear();
            }

            var avlTimes = new double[repetitions];
            var listTimes = new double[repetitions];
            for (int i = 0; i < repetitions; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                // Alternate which method runs first to reduce ordering bias.
                if (i % 2 == 0)
                {
                    avlTimes[i] = Time(avl, HistoryBatch);
                    listTimes[i] = Time(linear, HistoryBatch);
                }
                else
                {
                    listTimes[i] = Time(linear, HistoryBatch);
                    avlTimes[i] = Time(avl, HistoryBatch);
                }
            }

            rows.Add(new HistoryBenchmarkRowDto(size, actual.Count, tree.Height,
                tree.RotationCount, visited, size, Median(avlTimes), Median(listTimes)));
        }

        return Report(repetitions, HistoryBatch,
            "Fixed seed; sorted AVL insertion; shuffled list; inclusive 121-entry range. " +
            "Both queries allocate and return ordered results; list sorting is timed. " +
            "Five warm-up queries per method per size; alternating measurement order. " +
            "Median of batch means in microseconds per query. Setup and validation excluded. " +
            "Allocation and natural GC costs included; not an HTTP or HistoryStore benchmark.", rows);
    }

    public static BenchmarkReportDto<PrimBenchmarkRowDto> Prim(
        int maxVertices, int repetitions, CancellationToken cancellationToken)
    {
        if (maxVertices is < 100 or > 5_000)
            throw new ArgumentOutOfRangeException(nameof(maxVertices));
        ValidateRepetitions(repetitions);

        var rows = new List<PrimBenchmarkRowDto>();
        foreach (int size in Sizes(maxVertices, 100, 500, 1_000, 2_000))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var graph = BuildGraph(size);
            var down = new HashSet<string>();
            var mst = MeshAlgorithms.Prim(graph, MeshGraph.GatewayId, down);

            // These checks validate the fixture's connectivity and spanning size.
            // The existing Kruskal-oracle unit test checks optimal MST weight.
            if (mst.Parent.Count != size - 1 ||
                MeshAlgorithms.Bfs(graph, MeshGraph.GatewayId, down).Count != size)
                throw new InvalidOperationException("Synthetic graph is not connected.");

            Func<int> run = () =>
                MeshAlgorithms.Prim(graph, MeshGraph.GatewayId, down).Parent.Count;
            for (int i = 0; i < 5; i++) run();

            var times = new double[repetitions];
            for (int i = 0; i < repetitions; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                times[i] = Time(run, 1);
            }

            rows.Add(new PrimBenchmarkRowDto(size, graph.Links.Count,
                mst.Parent.Count, mst.TotalCost, Median(times)));
        }

        return Report(repetitions, 1,
            "Fixed-seed connected grids with small coordinate jitter; vertices include gateway. " +
            "Undirected radio links join horizontal, vertical and diagonal neighbours. " +
            "Range 17.5 m; cost = distance squared / 100; all nodes up. " +
            "Existing MeshAlgorithms.Prim and custom MinHeap; five warm-up runs per size. " +
            "Median microseconds per calculation; graph setup and validation excluded. " +
            "Allocation and natural GC costs included. Sparse graphs with E proportional to V; " +
            "these runs do not describe dense-graph scaling or full topology HTTP latency.", rows);
    }

    private static MeshGraph BuildGraph(int size)
    {
        var graph = new MeshGraph(17.5, 2);
        var nodes = new MeshNode[size];
        var random = new Random(Seed);
        int width = (int)Math.Ceiling(Math.Sqrt(size));

        for (int i = 0; i < size; i++)
        {
            string id = i == 0 ? MeshGraph.GatewayId : $"BENCH-{i:D5}";
            nodes[i] = new MeshNode(id, "Benchmark",
                (i % width) * 10 + random.NextDouble() * 2 - 1,
                (i / width) * 10 + random.NextDouble() * 2 - 1);
            graph.AddNode(nodes[i]);
        }

        // Only earlier neighbours: every undirected link is added once.
        // With 10 m spacing and +/-1 m jitter, these are exactly the pairs
        // within 17.5 m. Checking nearby cells avoids an O(V squared) builder.
        (int X, int Y)[] offsets = [(-1, 0), (-1, -1), (0, -1), (1, -1)];
        for (int i = 0; i < size; i++)
        {
            foreach (var offset in offsets)
            {
                int x = i % width + offset.X;
                int y = i / width + offset.Y;
                if (x < 0 || x >= width || y < 0) continue;
                int j = y * width + x;
                if (j >= size) continue;

                double dx = nodes[i].X - nodes[j].X;
                double dy = nodes[i].Y - nodes[j].Y;
                double squared = dx * dx + dy * dy;
                graph.AddLink(nodes[i].Id, nodes[j].Id, Math.Sqrt(squared), squared / 100);
            }
        }

        return graph;
    }

    private static IEnumerable<int> Sizes(int maximum, params int[] candidates) =>
        candidates.Append(maximum).Where(n => n <= maximum).Distinct().OrderBy(n => n);

    private static void ValidateRepetitions(int repetitions)
    {
        if (repetitions is < 3 or > 31)
            throw new ArgumentOutOfRangeException(nameof(repetitions));
    }

    private static double Time(Func<int> operation, int batch)
    {
        int checksum = 0;
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < batch; i++) checksum ^= operation();
        long elapsed = Stopwatch.GetTimestamp() - start;
        GC.KeepAlive(checksum);
        return elapsed * 1_000_000.0 / Stopwatch.Frequency / batch;
    }

    private static double Median(double[] samples)
    {
        Array.Sort(samples);
        int middle = samples.Length / 2;
        return samples.Length % 2 == 1
            ? samples[middle]
            : (samples[middle - 1] + samples[middle]) / 2;
    }

    private static BenchmarkReportDto<T> Report<T>(int repetitions, int batch,
        string methodology, IReadOnlyList<T> rows)
    {
#if DEBUG
        const string configuration = "Debug";
#else
        const string configuration = "Release";
#endif
        return new BenchmarkReportDto<T>(DateTime.UtcNow,
            RuntimeInformation.FrameworkDescription, RuntimeInformation.OSDescription,
            RuntimeInformation.ProcessArchitecture.ToString(), Environment.ProcessorCount,
            configuration, Seed, repetitions, batch, methodology, rows);
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//