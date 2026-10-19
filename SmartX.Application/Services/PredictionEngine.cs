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

        lock (_lock)
        {
            var results = new List<SuggestionDto>();

            // Proactive: a device is critical right now, so offer what users did last time that happened.
            foreach (var mac in activeMacs)
            {
                if (_transitions.TryGetValue(AlertKey(mac), out var next))
                {
                    results.AddRange(Rank(next, "Proactive", $"{mac} is in a critical state", 3));
                }
                else
                {
                    // No learned history for this device yet. Still point the operator at it,
                    // with low confidence, so an active error never gives an empty list.
                    results.Add(new SuggestionDto(
                        "Proactive", Describe($"search:{mac}"),
                        $"{mac} is in a critical state (no history yet)", 0.1, $"search:{mac}"));
                }
            }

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
            // Critical moisture on ESP32-002: users look at the pump (008), then switch it on.
            Bump(AlertKey("ESP32-002"), "search:ESP32-008", 6);
            Bump(AlertKey("ESP32-002"), "command:ESP32-008:On", 4);
            Bump(AlertKey("ESP32-002"), "search:ESP32-009", 1);

            // Critical power on ESP32-003: users shed load by switching the relay (011) off.
            Bump(AlertKey("ESP32-003"), "command:ESP32-011:Off", 5);
            Bump(AlertKey("ESP32-003"), "search:ESP32-011", 2);

            // Everyday sequences so Pattern suggestions work without any alert.
            Bump("search:ESP32-008", "command:ESP32-008:On", 7);
            Bump("search:ESP32-008", "search:ESP32-002", 1);
            Bump("command:ESP32-008:On", "search:ESP32-002", 3);
            Bump("search:ESP32-002", "search:ESP32-008", 5);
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