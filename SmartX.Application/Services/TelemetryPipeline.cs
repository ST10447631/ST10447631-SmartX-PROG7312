using System.Diagnostics.CodeAnalysis;
using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;

namespace SmartX.Application.Services;

public class TelemetryPipeline : ITelemetryPipeline
{
    // Normal intake is plain FIFO.
    private readonly Queue<PipelineItem> _normal = new();

    // Criticals bypass the normal queue. PriorityQueue is NOT FIFO among equal
    // priorities, so the priority is (rank, sequence): same rank, oldest first.
    private readonly PriorityQueue<PipelineItem, (int Rank, long Sequence)> _priority = new();

    // Neither collection is thread-safe and the brief wants these exact types,
    // so one lock guards both. They must share a lock because TryDequeue
    // checks one then the other and must see a consistent pair.
    private readonly Lock _lock = new();

    private long _sequence;
    private long _criticalCount;

    public void Enqueue(PipelineItem item)
    {
        lock (_lock)
        {
            var stamped = item with { Sequence = ++_sequence };

            if (stamped.Severity == AlertSeverity.Critical)
            {
                _priority.Enqueue(stamped, (0, stamped.Sequence));
                _criticalCount++;
            }
            else
            {
                _normal.Enqueue(stamped);
            }
        }
    }

    public bool TryDequeue([NotNullWhen(true)] out PipelineItem? item)
    {
        lock (_lock)
        {
            // Priority queue is always drained first: this is the bypass.
            if (_priority.TryDequeue(out item, out _))
                return true;

            return _normal.TryDequeue(out item);
        }
    }

    public PipelineDepthDto GetDepth()
    {
        lock (_lock)
        {
            return new PipelineDepthDto(_normal.Count, _priority.Count, _sequence, _criticalCount);
        }
    }
}