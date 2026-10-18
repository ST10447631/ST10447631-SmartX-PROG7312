using SmartX.Application.DTOs;
using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;

namespace SmartX.Application.Services;

public class CommandService : ICommandService
{
    // Undo history. Stack<T> is LIFO, which is exactly the undo order.
    private readonly Stack<CommandRecord> _history = new();

    // Current state per actuator, O(1) lookup by MAC.
    private readonly Dictionary<string, ActuatorState> _states = new();

    // Neither collection is thread-safe and requests run concurrently.
    // One lock because Issue and Undo each touch both together.
    private readonly Lock _lock = new();

    private long _nextId;
    private long _totalIssued;

    // Every successful command is also a learning event for the prediction engine.
    private readonly IPredictionEngine _prediction;

    public CommandService(IPredictionEngine prediction) => _prediction = prediction;

    public CommandResultDto Issue(string deviceMac, ActuatorState state)
    {
        lock (_lock)
        {
            // Unknown devices start Off, so the first command always has a defined inverse.
            ActuatorState previous = _states.GetValueOrDefault(deviceMac, ActuatorState.Off);

            // Reject no-ops: pushing "On -> On" would make Undo look like it did nothing.
            if (previous == state)
                return new CommandResultDto(false, $"{deviceMac} is already {state}.", null);

            var record = new CommandRecord(++_nextId, deviceMac, state, previous, DateTime.UtcNow);

            _states[deviceMac] = state;
            _history.Push(record);
            _totalIssued++;

            // Undo is deliberately not recorded: it is a correction, not a user intent signal.
            // Safe to call under our lock: the engine never calls back into this service.
            _prediction.RecordEvent($"command:{deviceMac}:{state}");

            return new CommandResultDto(true, $"{deviceMac} set to {state}.", ToDto(record));
        }
    }

    public CommandResultDto Undo()
    {
        lock (_lock)
        {
            // TryPop, not Pop: an empty stack is a normal case, not an exception.
            if (!_history.TryPop(out var record))
                return new CommandResultDto(false, "Nothing to undo.", null);

            // Restore the stored inverse rather than flipping the current value.
            _states[record.DeviceMac] = record.InverseState;

            return new CommandResultDto(true,
                $"Undid command {record.Id}: {record.DeviceMac} back to {record.InverseState}.",
                ToDto(record));
        }
    }

    public IReadOnlyList<CommandRecordDto> GetHistory()
    {
        lock (_lock)
            return _history.Select(ToDto).ToList();
    }

    public ActuatorState GetState(string deviceMac)
    {
        lock (_lock)
            return _states.GetValueOrDefault(deviceMac, ActuatorState.Off);
    }

    public IReadOnlyDictionary<string, ActuatorState> GetAllStates()
    {
        lock (_lock)
            // Copy so callers never hold a reference to the live dictionary.
            return new Dictionary<string, ActuatorState>(_states);
    }

    public CommandStatsDto GetStats()
    {
        lock (_lock)
            return new CommandStatsDto(_history.Count, _states.Count, _totalIssued);
    }

    private static CommandRecordDto ToDto(CommandRecord r) =>
        new(r.Id, r.DeviceMac, r.NewState, r.PreviousState, r.IssuedAt);
}