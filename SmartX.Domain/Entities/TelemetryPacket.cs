using SmartX.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Domain.Entities;

public class TelemetryPacket<T> where T : struct
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string DeviceMac { get; init; }
    public required T Value { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public AlertSeverity Severity { get; set; } = AlertSeverity.Info;

    public override string ToString() =>
        $"[{Timestamp:HH:mm:ss}] {DeviceMac} -> {Value} ({Severity})";
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//