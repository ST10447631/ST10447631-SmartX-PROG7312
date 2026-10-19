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
    // A heartbeat proves the device is alive without being a reading, so it never
    // clears an active error. False if the MAC is not registered.
    bool Heartbeat(string deviceMac);

    // Marks devices silent for longer than the timeout. Returns only the NEWLY disconnected MACs.
    IReadOnlyList<string> SweepSilentDevices(DateTime utcNow, TimeSpan timeout);

    // Keys like "ESP32-014:DISCONNECTED".
    IReadOnlyCollection<string> GetDisconnectedDevices();
    public sealed record RegistryStatsDto(
    int DeviceCount,
    int ActiveErrorCount,
    long DuplicateErrorsSuppressed,
    int TimelinePointCount,
    int DisconnectedCount,
    long DuplicateDisconnectsSuppressed);
}