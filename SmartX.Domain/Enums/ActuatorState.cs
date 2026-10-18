namespace SmartX.Domain.Enums;

// Pumps and relays are binary, so two states cover every manual override.
// Explicit values keep the JSON and any future persistence stable.
public enum ActuatorState
{
    Off = 0,
    On = 1
}