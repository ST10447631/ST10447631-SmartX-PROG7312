namespace SmartX.Application.DTOs;

// Snapshot for the diagnostics "Structures" panel, so the video can show
// the priority queue and normal queue depths separately.
public sealed record PipelineDepthDto(
    int NormalQueueDepth,
    int PriorityQueueDepth,
    long TotalEnqueued,
    long CriticalBypassCount);