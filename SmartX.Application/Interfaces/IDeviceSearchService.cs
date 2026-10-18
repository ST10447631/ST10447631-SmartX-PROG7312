using SmartX.Application.DTOs;

namespace SmartX.Application.Interfaces;

public interface IDeviceSearchService
{
    // Filters live devices and records the search term as a prediction event.
    IReadOnlyList<DeviceSummaryDto> Search(DeviceSearchRequestDto request);
}