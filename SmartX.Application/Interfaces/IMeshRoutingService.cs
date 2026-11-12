using SmartX.Application.DTOs;

namespace SmartX.Application.Interfaces;

public interface IMeshRoutingService
{
    TopologyDto GetTopology();

    // Null for a MAC that is not in the mesh.
    RouteDto? GetRoute(string deviceMac);

    RerouteReportDto GetReroutes();

    // Null for an unknown subnet. A null or empty subnet means the whole mesh.
    ConnectivityDto? GetConnected(string? subnet);
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//