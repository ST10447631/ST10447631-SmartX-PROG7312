using SmartX.Domain.Enums;

namespace SmartX.Domain.Entities;

// Immutable record of one manual override. Immutable because it sits on the
// undo Stack: history must never change after the fact.
// The service stamps Id and IssuedAt, same pattern as PipelineItem.Sequence.
public sealed record CommandRecord(
    long Id,
    string DeviceMac,
    ActuatorState NewState,
    ActuatorState PreviousState,
    DateTime IssuedAt)
{
    // The inverse of this command is "set the device back to what it was".
    // Storing PreviousState at issue time means Undo never has to look anything up,
    // so it still works if the live state has been changed by other commands since.
    public ActuatorState InverseState => PreviousState;
}