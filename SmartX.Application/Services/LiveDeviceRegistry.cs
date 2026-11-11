using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;

namespace SmartX.Application.Services;

public class LiveDeviceRegistry(IHistoryStore history) : ILiveDeviceRegistry
{
    // Cap per device so a long-running demo cannot grow memory without limit.
    private const int MaxTimelinePoints = 500;

    // O(1) live lookup by MAC.
    private readonly Dictionary<string, LiveDevice> _devices = new();

    // Per-device history kept sorted by time, so timeline graphs need no sorting at read time.
    private readonly Dictionary<string, SortedDictionary<DateTime, double>> _timelines = new();

    // Unique active errors. Add() returns false for a duplicate, which is how
    // the same fault is stopped from being processed twice.
    private readonly HashSet<string> _activeErrors = new();

    // None of these collections are thread-safe and the brief wants these exact
    // types. One lock because a single reading updates all three together.
    private readonly Lock _lock = new();

    private long _duplicatesSuppressed;
    // When anything was last heard from each device, by the SERVER clock. Device
    // timestamps come from the ESP32's own drifting clock, so they are not trusted for this.
    private readonly Dictionary<string, DateTime> _lastHeard = new();

    // Unique disconnected nodes, keys like "ESP32-014:DISCONNECTED". Separate from
    // _activeErrors so everything that treats that set as "critical errors" stays correct.
    private readonly HashSet<string> _disconnected = new();

    private long _duplicateDisconnectsSuppressed;

    public bool Apply(PipelineItem item)
    {
        // Every live reading also goes into the long-term AVL history. Done BEFORE taking the
        // registry lock, so the registry lock and the history lock never nest.
        history.Add(item);

        lock (_lock)
        {
            // History first: SortedDictionary orders by timestamp, so even a
            // late-processed reading lands in the right place.
            if (!_timelines.TryGetValue(item.DeviceMac, out var timeline))
            {
                timeline = new SortedDictionary<DateTime, double>();
                _timelines[item.DeviceMac] = timeline;
            }

            // Two readings in one batch can share a timestamp; nudge by a tick
            // so neither is overwritten.
            DateTime key = item.Timestamp;
            while (timeline.ContainsKey(key)) key = key.AddTicks(1);
            timeline[key] = item.Value;

            if (timeline.Count > MaxTimelinePoints)
                timeline.Remove(timeline.Keys.First());


            MarkAlive(item.DeviceMac);
            // Stale reading (older than live state): history only, no live update.
            _devices.TryGetValue(item.DeviceMac, out var existing);
            if (existing is not null && item.Timestamp < existing.LastSeen)
                return false;

            _devices[item.DeviceMac] = new LiveDevice(
                item.DeviceMac, item.Category, item.Value, item.Severity,
                item.Timestamp, IsConnected: true, (existing?.ReadingCount ?? 0) + 1);

            string errorKey = $"{item.DeviceMac}:CRITICAL";

            if (item.Severity == AlertSeverity.Critical)
            {
                if (_activeErrors.Add(errorKey)) return true;   // new error
                _duplicatesSuppressed++;                        // already active, skip
                return false;
            }

            // Device has dropped below Critical: the error is resolved.
            _activeErrors.Remove(errorKey);
            return false;
        }
    }

    public LiveDevice? GetDevice(string deviceMac)
    {
        lock (_lock)
            return _devices.TryGetValue(deviceMac, out var device) ? device : null;
    }

    public IReadOnlyList<LiveDevice> GetAllDevices()
    {
        lock (_lock)
            return _devices.Values.ToList();
    }

    public IReadOnlyList<TimelinePoint> GetTimeline(string deviceMac)
    {
        lock (_lock)
        {
            if (!_timelines.TryGetValue(deviceMac, out var timeline))
                return [];

            return timeline.Select(kv => new TimelinePoint(kv.Key, kv.Value)).ToList();
        }
    }

    public IReadOnlyCollection<string> GetActiveErrors()
    {
        lock (_lock)
            return _activeErrors.ToList();
    }

    public bool Heartbeat(string deviceMac)
    {
        lock (_lock)
        {
            if (!_devices.ContainsKey(deviceMac)) return false;
            MarkAlive(deviceMac);
            return true;
        }
    }

    public IReadOnlyList<string> SweepSilentDevices(DateTime utcNow, TimeSpan timeout)
    {
        lock (_lock)
        {
            var newlyDisconnected = new List<string>();

            // ToList: we replace dictionary values below, which is not allowed mid-enumeration.
            foreach (var device in _devices.Values.ToList())
            {
                if (!_lastHeard.TryGetValue(device.DeviceMac, out var heard) || utcNow - heard <= timeout)
                    continue;

                // Add() is false when the node is already known to be down: no second alert.
                if (_disconnected.Add($"{device.DeviceMac}:DISCONNECTED"))
                {
                    _devices[device.DeviceMac] = device with { IsConnected = false };
                    newlyDisconnected.Add(device.DeviceMac);
                }
                else
                {
                    _duplicateDisconnectsSuppressed++;
                }
            }
            return newlyDisconnected;
        }
    }

    public IReadOnlyCollection<string> GetDisconnectedDevices()
    {
        lock (_lock)
            return _disconnected.ToList();
    }

    // Caller must hold _lock. Any reading or heartbeat brings a disconnected node back.
    private void MarkAlive(string mac)
    {
        _lastHeard[mac] = DateTime.UtcNow;
        if (_disconnected.Remove($"{mac}:DISCONNECTED") && _devices.TryGetValue(mac, out var device))
            _devices[mac] = device with { IsConnected = true };
    }

    public RegistryStatsDto GetStats()
    {
        lock (_lock)
        {
            return new RegistryStatsDto(
                _devices.Count,
                _activeErrors.Count,
                _duplicatesSuppressed,
                _timelines.Values.Sum(t => t.Count),
                _disconnected.Count,
                _duplicateDisconnectsSuppressed);
        }
    }
}