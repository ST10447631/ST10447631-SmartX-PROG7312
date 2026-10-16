using SmartX.Domain.Enums;

namespace SmartX.Domain.Entities;

// One reading waiting to be processed. A record so the pipeline can stamp
// the Sequence with a "with" expression without mutating the caller's copy.
public sealed record PipelineItem(
    string DeviceMac,
    SensorCategory Category,
    double Value,
    DateTime Timestamp,
    AlertSeverity Severity,
    long Sequence = 0); // assigned by the pipeline, not the caller