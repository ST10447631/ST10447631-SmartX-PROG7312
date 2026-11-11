namespace SmartX.Application.DTOs;

// One reading in a history response. Severity is a string ("Info", "Warning", "Critical")
// so the JSON is readable in Swagger, unlike the numeric enums used earlier.
public record HistoryPointDto(DateTime Timestamp, double Value, string Severity);

// Min, max and average are null when the range holds no readings.
public record HistorySummaryDto(int Count, double? Min, double? Max, double? Average);

// Shows how much work the tree did, so the UI and README can prove the range query is not a full scan.
public record HistoryQueryStatsDto(int NodesVisited, int EntriesInTree, int TreeHeight, double ElapsedMicroseconds);

public record HistoryQueryResultDto(
    string DeviceMac,
    string Category,
    IReadOnlyList<HistoryPointDto> Items,
    int TotalInRange,
    bool Truncated,
    HistorySummaryDto Summary,
    HistoryQueryStatsDto QueryStats);

public record HistoryStoreStatsDto(int DeviceCount, long TotalEntries, int MaxTreeHeight, long TotalRotations);
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//