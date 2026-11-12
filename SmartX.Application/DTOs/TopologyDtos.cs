namespace SmartX.Application.DTOs;

// State is a string: "Gateway", "Up", "Down" or "Unreachable" (up, but every path to the gateway is cut).
public record MeshNodeDto(
    string Id, string Subnet, double X, double Y, string State,
    bool HasActiveError, int? MstHops, string? NextHop);

public record MeshLinkDto(string From, string To, double DistanceMetres, double Cost, bool OnMst);

public record TopologySummaryDto(
    int UpCount, int DownCount, int UnreachableCount, int LinkCount,
    double CurrentMstCost, double HealthyMstCost,
    double RadioRangeMetres, double PathLossExponent);

public record TopologyDto(
    IReadOnlyList<MeshNodeDto> Nodes, IReadOnlyList<MeshLinkDto> Links, TopologySummaryDto Summary);

// Path runs from the node to the gateway. It is empty for a Down or Unreachable node.
public record RouteDto(
    string DeviceMac, string Subnet, string State,
    IReadOnlyList<string> Path, int HopCount, double TotalCost, string? Message);

// Status is "Rerouted" or "Unreachable". NewCost is null when unreachable.
public record RerouteDto(
    string DeviceMac, string Status,
    IReadOnlyList<string> OldPath, IReadOnlyList<string> NewPath,
    double OldCost, double? NewCost);

// Up neighbours of a down node that still reach the gateway: where its traffic could hop.
public record DownNodeDto(string DeviceMac, IReadOnlyList<string> HopCandidates);

public record RerouteReportDto(
    double HealthyCost, double CurrentCost,
    IReadOnlyList<RerouteDto> Reroutes, IReadOnlyList<DownNodeDto> DownNodes);

public record ConnectedNodeDto(string DeviceMac, string Subnet, int Hops);

public record ConnectivityDto(
    string? Subnet, IReadOnlyList<ConnectedNodeDto> Connected,
    IReadOnlyList<string> Down, IReadOnlyList<string> Unreachable);
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//