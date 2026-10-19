using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;

namespace SmartX.Application.Services;

public class PredictionEngine : IPredictionEngine
{
    private readonly ILiveDeviceRegistry _registry;

    // "After event X, event Y happened N times." Nested dictionaries give O(1) lookup
    // of the candidate next events for any state.
    private readonly Dictionary<string, Dictionary<string, int>> _transitions = new();

    // Not thread-safe and requests run concurrently, so every access is under this lock.
    private readonly Lock _lock = new();

    private string? _lastEvent;
    private long _eventsRecorded;

    public PredictionEngine(ILiveDeviceRegistry registry) => _registry = registry;

    public void RecordEvent(string eventKey)
    {
        // Read the registry BEFORE taking our own lock so the two locks are never nested.
        var activeMacs = ActiveErrorMacs();

        lock (_lock)
        {
            // Sequence pattern: what the user did right before this.
            if (_lastEvent is not null)
                Bump(_lastEvent, eventKey);

            // Context pattern: this action happened while these devices were in a critical state.
            foreach (var mac in activeMacs)
                Bump(AlertKey(mac), eventKey);

            _lastEvent = eventKey;
            _eventsRecorded++;
        }
    }

    public IReadOnlyList<SuggestionDto> GetSuggestions(int max = 5)
    {
        var activeMacs = ActiveErrorMacs();

        // Read before taking our own lock, same rule as the active errors.
        var silentMacs = DisconnectedMacs();

        lock (_lock)
        {
            var results = new List<SuggestionDto>();

            // Proactive: a device is critical right now, so offer what users did last time that happened.
            foreach (var mac in activeMacs)
            {
                // The device that is actually failing is always offered first. Confidence is 1.0
                // because the fault is a current fact, not a learned guess.
                results.Add(new SuggestionDto(
                    "Proactive", Describe($"search:{mac}"),
                    $"{mac} is in a critical state", 1.0, $"search:{mac}"));

                // Then whatever operators did last time this device failed, if we have history.
                if (_transitions.TryGetValue(AlertKey(mac), out var next))
                    // Reason names the failing device and says this is a related action, so the
                    // operator does not read it as the faulty device itself.
                    results.AddRange(Rank(next, "Proactive", $"Operators did this last time {mac} went critical", 3));
            }

            // A node that stopped reporting is a fault too: surface it before the user searches.
            foreach (var mac in silentMacs)
                results.Add(new SuggestionDto(
                    "Proactive", Describe($"search:{mac}"),
                    $"{mac} has stopped reporting", 1.0, $"search:{mac}"));

            // Pattern: based on the user's most recent action.
            if (_lastEvent is not null && _transitions.TryGetValue(_lastEvent, out var following))
                results.AddRange(Rank(following, "Pattern", $"Often follows {Describe(_lastEvent)}", 3));

            // The same event can be suggested by both sources; keep the proactive one.
            return results
                .OrderByDescending(s => s.Kind == "Proactive")
                .ThenByDescending(s => s.Confidence)
                .DistinctBy(s => s.EventKey)
                .Take(max)
                .ToList();
        }
    }

    public PredictionStatsDto GetStats()
    {
        lock (_lock)
        {
            int learned = _transitions.Values.Sum(d => d.Values.Sum());
            return new PredictionStatsDto(_transitions.Count, learned, _eventsRecorded);
        }
    }

    public void SeedHistory()
    {
        lock (_lock)
        {
            // Critical moisture on ESP32-009: operators start the irrigation pump (011), which starts Off.
            Bump(AlertKey("ESP32-009"), "command:ESP32-011:On", 5);
            Bump(AlertKey("ESP32-009"), "search:ESP32-011", 2);

            // Critical power on ESP32-007: operators shed load by switching the pump (008) off.
            // 008 ends On in the seeded state, so this command is valid on a fresh start.
            Bump(AlertKey("ESP32-007"), "command:ESP32-008:Off", 5);
            Bump(AlertKey("ESP32-007"), "search:ESP32-008", 2);

            // Everyday sequence so Pattern suggestions work without any alert.
            Bump("search:ESP32-011", "command:ESP32-011:On", 4);
        }
    }

    // Caller must hold _lock.
    private void Bump(string from, string to, int by = 1)
    {
        if (!_transitions.TryGetValue(from, out var next))
        {
            next = new Dictionary<string, int>();
            _transitions[from] = next;
        }
        next[to] = next.GetValueOrDefault(to) + by;
    }

    private static IEnumerable<SuggestionDto> Rank(
        Dictionary<string, int> next, string kind, string reason, int take)
    {
        int total = next.Values.Sum();
        return next
            .OrderByDescending(kv => kv.Value)
            .Take(take)
            .Select(kv => new SuggestionDto(
                kind, Describe(kv.Key), reason, Math.Round((double)kv.Value / total, 2), kv.Key));
    }

    // Registry keys look like "{mac}:CRITICAL"; split on the LAST colon to be safe.
    private List<string> ActiveErrorMacs() =>
        _registry.GetActiveErrors().Select(k => k[..k.LastIndexOf(':')]).ToList();


    // Registry keys look like "{mac}:DISCONNECTED".
    private List<string> DisconnectedMacs() =>
        _registry.GetDisconnectedDevices().Select(k => k[..k.LastIndexOf(':')]).ToList();

    private static string AlertKey(string mac) => $"alert:{mac}";

    // Turns an event key into text the UI can show directly.
    private static string Describe(string key)
    {
        var parts = key.Split(':', 3);
        return parts[0] switch
        {
            "search" => $"Search for \"{key["search:".Length..]}\"",
            "command" when parts.Length == 3 => $"Set {parts[1]} to {parts[2]}",
            "alert" => $"critical alert on {parts[1]}",
            _ => key
        };
    }
}