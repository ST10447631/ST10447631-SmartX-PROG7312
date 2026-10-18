using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;

namespace SmartX.Application.Services;

public class DeviceSearchService : IDeviceSearchService
{
    private readonly ILiveDeviceRegistry _registry;
    private readonly IPredictionEngine _prediction;

    public DeviceSearchService(ILiveDeviceRegistry registry, IPredictionEngine prediction)
    {
        _registry = registry;
        _prediction = prediction;
    }

    public IReadOnlyList<DeviceSummaryDto> Search(DeviceSearchRequestDto request)
    {
        string? term = request.Term?.Trim();

        // Recorded even when nothing matches: the intent is the signal, not the result.
        if (request.RecordSearch && !string.IsNullOrEmpty(term))
            _prediction.RecordEvent($"search:{term}");

        // HashSet copy so the per-device "has active error" check is O(1).
        var activeErrors = _registry.GetActiveErrors().ToHashSet();

        return _registry.GetAllDevices()
            .Where(d => string.IsNullOrEmpty(term)
                        || d.DeviceMac.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Where(d => request.Category is null || d.Category == request.Category)
            .Select(d => new DeviceSummaryDto(
                d.DeviceMac, d.Category, d.LastValue, d.LastSeverity, d.LastSeen,
                d.IsConnected, d.ReadingCount,
                activeErrors.Contains($"{d.DeviceMac}:CRITICAL")))
            .Where(s => !request.ActiveErrorsOnly || s.HasActiveError)
            .OrderBy(s => s.DeviceMac)
            .ToList();
    }
}