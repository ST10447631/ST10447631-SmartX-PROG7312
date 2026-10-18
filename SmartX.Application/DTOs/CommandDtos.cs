using SmartX.Domain.Enums;

namespace SmartX.Application.DTOs;

// What the client sends to flip a pump or relay.
public sealed record IssueCommandRequestDto(string DeviceMac, ActuatorState State);

// DTO copy of CommandRecord so the API contract is not tied to the domain type.
public sealed record CommandRecordDto(
    long Id,
    string DeviceMac,
    ActuatorState NewState,
    ActuatorState PreviousState,
    DateTime IssuedAt);

// One result shape for issue and undo. Success = false carries the reason
// (no-op command, nothing to undo) so the UI can show it without guessing.
public sealed record CommandResultDto(bool Success, string Message, CommandRecordDto? Command);

// Feeds the Structures panel: proves the Stack and the actuator Dictionary are live.
public sealed record CommandStatsDto(int UndoStackDepth, int ActuatorCount, long TotalIssued);