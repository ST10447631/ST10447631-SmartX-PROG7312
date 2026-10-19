namespace SmartX.Application.DTOs;

// Feeds the "Structures" panel: proves the dictionary, sorted history and
// HashSet are doing their jobs.
public sealed record RegistryStatsDto(
    int DeviceCount,
    int ActiveErrorCount,
    long DuplicateErrorsSuppressed,
    int TimelinePointCount,
    int DisconnectedCount,
    long DuplicateDisconnectsSuppressed);