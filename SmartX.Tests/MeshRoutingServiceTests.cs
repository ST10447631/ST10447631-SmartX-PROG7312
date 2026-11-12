using SmartX.Application.Options;
using SmartX.Application.Services;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;
using SmartX.Infrastructure.Seeding;
using Xunit;

namespace SmartX.Tests;

public class MeshRoutingServiceTests
{
    private static (MeshRoutingService Service, LiveDeviceRegistry Registry) Build()
    {
        var registry = new LiveDeviceRegistry(new HistoryStore());
        var graph = MeshTopologySeeder.Build(new MeshOptions());
        return (new MeshRoutingService(graph, registry), registry);
    }

    // Registers ESP32-014 with the registry, then sweeps far in the future so it times out.
    private static void TakeRelayDown(LiveDeviceRegistry registry)
    {
        registry.Apply(new PipelineItem(
            "ESP32-014", SensorCategory.Actuator, 1, DateTime.UtcNow, AlertSeverity.Info, 1));
        registry.SweepSilentDevices(DateTime.UtcNow.AddMinutes(1), TimeSpan.FromSeconds(20));
    }

    [Fact]
    public void HealthyMesh_AllUpAndCostsMatch()
    {
        var (service, _) = Build();

        var topology = service.GetTopology();

        Assert.Equal(15, topology.Summary.UpCount);
        Assert.Equal(0, topology.Summary.DownCount);
        Assert.Equal(0, topology.Summary.UnreachableCount);
        Assert.Equal(38, topology.Summary.LinkCount);
        Assert.Equal(topology.Summary.HealthyMstCost, topology.Summary.CurrentMstCost);
    }

    [Fact]
    public void RelayDown_ReportsFourReroutesAndHopCandidates()
    {
        var (service, registry) = Build();
        TakeRelayDown(registry);

        var report = service.GetReroutes();

        Assert.Contains(report.DownNodes, d => d.DeviceMac == "ESP32-014");
        Assert.Equal(4, report.Reroutes.Count);
        Assert.Contains(report.Reroutes, r => r.DeviceMac == "ESP32-015" && r.Status == "Rerouted");
        Assert.True(report.CurrentCost > report.HealthyCost);
        Assert.Contains("SMARTX-GW-01", report.DownNodes.Single().HopCandidates);
    }

    [Fact]
    public void Connected_FiltersBySubnetAndRejectsUnknownSubnet()
    {
        var (service, _) = Build();

        var subnetC = service.GetConnected("c");

        Assert.NotNull(subnetC);
        Assert.Equal(5, subnetC!.Connected.Count);
        Assert.All(subnetC.Connected, n => Assert.Equal("C", n.Subnet));
        Assert.Null(service.GetConnected("Z"));
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//