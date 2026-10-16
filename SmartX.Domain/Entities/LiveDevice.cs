using SmartX.Domain.Enums;

namespace SmartX.Domain.Entities;

// Latest known state of one device. Immutable: the registry swaps in a new
// instance on every reading, so anything handed to a caller is a safe snapshot.
public sealed record LiveDevice(
    string DeviceMac,
    SensorCategory Category,
    double LastValue,
    AlertSeverity LastSeverity,
    DateTime LastSeen,
    bool IsConnected,
    long ReadingCount);