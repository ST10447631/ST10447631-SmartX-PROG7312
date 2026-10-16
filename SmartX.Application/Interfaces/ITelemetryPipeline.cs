using System.Diagnostics.CodeAnalysis;
using SmartX.Application.DTOs;
using SmartX.Domain.Entities;

namespace SmartX.Application.Interfaces;

public interface ITelemetryPipeline
{
    void Enqueue(PipelineItem item);

    // Critical items are always returned before any normal item.
    bool TryDequeue([NotNullWhen(true)] out PipelineItem? item);

    PipelineDepthDto GetDepth();
}