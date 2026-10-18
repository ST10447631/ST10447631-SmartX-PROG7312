using SmartX.Application.DTOs;

namespace SmartX.Application.Interfaces;

public interface IPredictionEngine
{
    // Learns from one user event (a search or a command).
    void RecordEvent(string eventKey);

    // Ranked suggestions for right now, proactive ones first.
    IReadOnlyList<SuggestionDto> GetSuggestions(int max = 5);

    PredictionStatsDto GetStats();

    // Pre-loads believable history so Suggested Actions is never empty on a fresh start.
    void SeedHistory();
}