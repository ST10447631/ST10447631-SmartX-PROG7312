using SmartX.Application.DTOs;
using SmartX.Domain.Enums;

namespace SmartX.Application.Interfaces;

public interface ICommandService
{
    // Sets the actuator to the requested state and pushes the command on the undo stack.
    CommandResultDto Issue(string deviceMac, ActuatorState state);

    // Pops the most recent command and restores the state it replaced.
    CommandResultDto Undo();

    // Undo stack contents, newest first (Stack<T> enumerates in pop order).
    IReadOnlyList<CommandRecordDto> GetHistory();

    // Current state of one actuator. Never-commanded devices read as Off.
    ActuatorState GetState(string deviceMac);

    // Every actuator that has been commanded, for the dashboard.
    IReadOnlyDictionary<string, ActuatorState> GetAllStates();

    CommandStatsDto GetStats();
}