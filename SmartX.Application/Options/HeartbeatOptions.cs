namespace SmartX.Application.Options;

public sealed class HeartbeatOptions
{
    public const string SectionName = "Heartbeat";

    // A device silent for longer than this is treated as disconnected.
    public int TimeoutSeconds { get; set; } = 20;

    // How often the worker checks. Keep it well below the timeout.
    public int ScanIntervalSeconds { get; set; } = 5;
}