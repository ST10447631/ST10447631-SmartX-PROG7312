namespace SmartX.Client.Models
{
    public enum SensorCategory { Environmental, PowerConsumption, Actuator }
    public enum AlertSeverity { Info = 0, Warning = 1, Critical = 2 }

    public class SensorRegistrationRequest
    {
        public string DeviceMac { get; set; } = string.Empty;
        public string ZoneId { get; set; } = string.Empty;
        public string? ParentZoneId { get; set; }
        public SensorCategory Category { get; set; } = SensorCategory.Environmental;
    }
    public record SensorResponse(string DeviceMac, string ZoneId, SensorCategory Category, bool ZoneChainValid, List<string> AttachedFiles);

    public record MoistureBatchRequest(string DeviceMac, float[] Readings);
    public record PowerBatchRequest(string DeviceMac, int[] Readings);
    public record ValveBatchRequest(string DeviceMac, bool[] Readings);

    public record AlarmFloodStatus(int AlertsInWindow, int CriticalCount, double CriticalPercentage, bool IsFlooding, bool CriticalCapExceeded);
    public record TelemetryIngestResult(int PacketsIngested, int WarningCount, int CriticalCount, AlarmFloodStatus FloodStatus, int SpikeCount = 0);
    public record AggregatePowerLoad(int DeviceCount, int TotalWatts, DateTime AsOf);

    // Actuators are binary. Numeric on the wire (0 = Off, 1 = On), matching the API's enum.
    public enum ActuatorState { Off = 0, On = 1 }

    public record IssueCommandRequest(string DeviceMac, ActuatorState State);
    public record CommandRecordItem(long Id, string DeviceMac, ActuatorState NewState, ActuatorState PreviousState, DateTime IssuedAt);
    public record CommandResult(bool Success, string Message, CommandRecordItem? Command);
    public record CommandStats(int UndoStackDepth, int ActuatorCount, long TotalIssued);

    public record Suggestion(string Kind, string Title, string Reason, double Confidence, string EventKey);
    public record PredictionStats(int TrackedStates, int TransitionsLearned, long EventsRecorded);

    // RecordSearch stays false for polling; the page sets it only on an explicit search.
    public record DeviceSearchRequest(string? Term, SensorCategory? Category, bool ActiveErrorsOnly, bool RecordSearch = false);
    public record DeviceSummary(string DeviceMac, SensorCategory Category, double LastValue, AlertSeverity LastSeverity,
        DateTime LastSeen, bool IsConnected, long ReadingCount, bool HasActiveError);
    public record TimelinePoint(DateTime Timestamp, double Value);

    public record PipelineDepth(int NormalQueueDepth, int PriorityQueueDepth, long TotalEnqueued, long CriticalBypassCount);
    public record RegistryStats(int DeviceCount, int ActiveErrorCount, long DuplicateErrorsSuppressed, int TimelinePointCount,
        int DisconnectedCount, long DuplicateDisconnectsSuppressed);
    public record Structures(PipelineDepth Pipeline, RegistryStats Registry, CommandStats Commands,
        PredictionStats Prediction, List<string> ActiveErrors, List<string> DisconnectedNodes);

    public record ApiError(string Message);

    // ---- Part 3: topology (states are strings on the wire, not numeric enums) ----
    public record MeshNodeItem(string Id, string Subnet, double X, double Y, string State,
        bool HasActiveError, int? MstHops, string? NextHop);
    public record MeshLinkItem(string From, string To, double DistanceMetres, double Cost, bool OnMst);
    public record TopologySummary(int UpCount, int DownCount, int UnreachableCount, int LinkCount,
        double CurrentMstCost, double HealthyMstCost, double RadioRangeMetres, double PathLossExponent);
    public record TopologyResponse(List<MeshNodeItem> Nodes, List<MeshLinkItem> Links, TopologySummary Summary);

    public record RouteResponse(string DeviceMac, string Subnet, string State, List<string> Path,
        int HopCount, double TotalCost, string? Message);

    public record RerouteItem(string DeviceMac, string Status, List<string> OldPath, List<string> NewPath,
        double OldCost, double? NewCost);
    public record DownNodeItem(string DeviceMac, List<string> HopCandidates);
    public record RerouteResponse(double HealthyCost, double CurrentCost, List<RerouteItem> Reroutes,
        List<DownNodeItem> DownNodes);

    public record ConnectedNodeItem(string DeviceMac, string Subnet, int Hops);
    public record ConnectedResponse(string? Subnet, List<ConnectedNodeItem> Connected,
        List<string> Down, List<string> Unreachable);

    public record SilencedResponse(List<string> Silenced);

    // ---- Part 3: history (severity and category are strings on the wire) ----
    public record HistoryPoint(DateTime Timestamp, double Value, string Severity);
    public record HistorySummary(int Count, double? Min, double? Max, double? Average);
    public record HistoryQueryStats(int NodesVisited, int EntriesInTree, int TreeHeight, double ElapsedMicroseconds);
    public record HistoryQueryResult(string DeviceMac, string Category, List<HistoryPoint> Items,
        long TotalInRange, bool Truncated, HistorySummary Summary, HistoryQueryStats QueryStats);
    public record HistoryStoreStats(int DeviceCount, long TotalEntries, int MaxTreeHeight, long TotalRotations);
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//
