using SmartX.Application.DTOs;
using SmartX.Domain.Entities;

namespace SmartX.Application.Interfaces;

public interface IHistoryStore
{
    // Adds one reading to that device's tree. Creates the device's tree on first use.
    void Add(PipelineItem item);

    // Both ends inclusive. Returns null for a MAC with no history, which the API turns into a 404.
    HistoryQueryResultDto? QueryRange(string deviceMac, DateTime fromUtc, DateTime toUtc, int limit, bool newestFirst);

    HistoryStoreStatsDto GetStats();
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//