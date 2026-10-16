using SmartX.Application.DTOs;
using SmartX.Domain.Entities;

namespace SmartX.Application.Interfaces;

public interface ILiveDeviceRegistry
{
    // Returns true only when this reading opened a NEW active error.
    bool Apply(PipelineItem item);

    LiveDevice? GetDevice(string deviceMac);               // O(1) dictionary lookup
    IReadOnlyList<LiveDevice> GetAllDevices();
    IReadOnlyList<TimelinePoint> GetTimeline(string deviceMac);  // already time-ordered
    IReadOnlyCollection<string> GetActiveErrors();
    RegistryStatsDto GetStats();
}