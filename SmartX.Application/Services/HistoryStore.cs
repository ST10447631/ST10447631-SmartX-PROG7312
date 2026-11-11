using System.Diagnostics;
using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;
using SmartX.Domain.Collections;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;

namespace SmartX.Application.Services;

// Long-term telemetry history. One AVL tree per device, found in O(1) through a Dictionary
// keyed by MAC. The registry's SortedDictionary timelines stay as the small "hot window"
// for the Command Stream page; this store is the full history that range queries run on.
public class HistoryStore : IHistoryStore
{
    private sealed class DeviceHistory
    {
        // The registry takes the category from every packet, so this is kept the same way.
        public SensorCategory Category;
        public readonly AvlTree<HistoryKey, HistoryEntry> Tree = new();
    }

    private readonly Dictionary<string, DeviceHistory> _devices = new();

    // Neither the Dictionary nor the trees are thread-safe, so one lock guards them.
    // The registry calls Add outside its own lock, so the two locks never nest.
    private readonly Lock _lock = new();

    public void Add(PipelineItem item)
    {
        lock (_lock)
        {
            if (!_devices.TryGetValue(item.DeviceMac, out var history))
            {
                history = new DeviceHistory();
                _devices[item.DeviceMac] = history;
            }

            history.Category = item.Category;
            history.Tree.Insert(
                new HistoryKey(item.Timestamp, item.Sequence),
                new HistoryEntry(item.Value, item.Severity));
        }
    }

    public HistoryQueryResultDto? QueryRange(
        string deviceMac, DateTime fromUtc, DateTime toUtc, int limit, bool newestFirst)
    {
        limit = Math.Max(1, limit);

        // Sequence min/max on the two ends makes the timestamp range inclusive both sides,
        // whatever sequence numbers the readings at those instants have.
        var fromKey = new HistoryKey(fromUtc, long.MinValue);
        var toKey = new HistoryKey(toUtc, long.MaxValue);

        List<KeyValuePair<HistoryKey, HistoryEntry>> hits;
        SensorCategory category;
        int nodesVisited, entriesInTree, treeHeight;

        long start = Stopwatch.GetTimestamp();
        lock (_lock)
        {
            if (!_devices.TryGetValue(deviceMac, out var history))
                return null;

            // Whole range, so the total and the summary describe everything in range,
            // not only the page that is returned.
            hits = history.Tree.RangeQuery(fromKey, toKey, newestFirst, int.MaxValue, out nodesVisited);
            category = history.Category;
            entriesInTree = history.Tree.Count;
            treeHeight = history.Tree.Height;
        }
        var elapsed = Stopwatch.GetElapsedTime(start);

        var summary = hits.Count == 0
            ? new HistorySummaryDto(0, null, null, null)
            : new HistorySummaryDto(
                hits.Count,
                hits.Min(h => h.Value.Value),
                hits.Max(h => h.Value.Value),
                hits.Average(h => h.Value.Value));

        var items = hits
            .Take(limit)
            .Select(h => new HistoryPointDto(h.Key.Timestamp, h.Value.Value, h.Value.Severity.ToString()))
            .ToList();

        return new HistoryQueryResultDto(
            deviceMac,
            category.ToString(),
            items,
            hits.Count,
            hits.Count > limit,
            summary,
            new HistoryQueryStatsDto(nodesVisited, entriesInTree, treeHeight, elapsed.TotalMicroseconds));
    }

    public HistoryStoreStatsDto GetStats()
    {
        lock (_lock)
        {
            long entries = 0, rotations = 0;
            int maxHeight = 0;

            foreach (var history in _devices.Values)
            {
                entries += history.Tree.Count;
                rotations += history.Tree.RotationCount;
                maxHeight = Math.Max(maxHeight, history.Tree.Height);
            }

            return new HistoryStoreStatsDto(_devices.Count, entries, maxHeight, rotations);
        }
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//