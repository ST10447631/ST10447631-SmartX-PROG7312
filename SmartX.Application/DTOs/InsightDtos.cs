using SmartX.Domain.Enums;

namespace SmartX.Application.DTOs;

// Kind is "Proactive" (driven by an active error) or "Pattern" (driven by the last action).
// Confidence is the share of past transitions that led to this event, 0..1.
public sealed record SuggestionDto(string Kind, string Title, string Reason, double Confidence, string EventKey);

public sealed record PredictionStatsDto(int TrackedStates, int TransitionsLearned, long EventsRecorded);

// Search box plus the category and alert-state filters, in one request.
// RecordSearch is true only when the user submits a search. Background polling
// re-runs the same query every few seconds and must not count as user intent.
public sealed record DeviceSearchRequestDto(
    string? Term, SensorCategory? Category, bool ActiveErrorsOnly, bool RecordSearch = false);


public sealed record DeviceSummaryDto(
    string DeviceMac,
    SensorCategory Category,
    double LastValue,
    AlertSeverity LastSeverity,
    DateTime LastSeen,
    bool IsConnected,
    long ReadingCount,
    bool HasActiveError);

public sealed record TimelinePointDto(DateTime Timestamp, double Value);

// One payload for the "Structures" panel so every rubric row is provable on screen.
public sealed record StructuresDto(
    PipelineDepthDto Pipeline,
    RegistryStatsDto Registry,
    CommandStatsDto Commands,
    PredictionStatsDto Prediction,
    IReadOnlyCollection<string> ActiveErrors,
    IReadOnlyCollection<string> DisconnectedNodes);
