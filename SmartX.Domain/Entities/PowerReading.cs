using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Domain.Entities;

public class PowerReading
{
    public required string DeviceMac { get; init; }
    public double Wattage { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    public static PowerReading operator +(PowerReading a, PowerReading b) =>
        new()
        {
            DeviceMac = $"{a.DeviceMac}+{b.DeviceMac}",
            Wattage = a.Wattage + b.Wattage
        };

    public static PowerReading operator -(PowerReading a, PowerReading b) =>
        new()
        {
            DeviceMac = $"{a.DeviceMac}-{b.DeviceMac}",
            Wattage = a.Wattage - b.Wattage
        };

    // Delta comparison is used later
    public static bool operator >(PowerReading a, PowerReading b) => a.Wattage > b.Wattage;
    public static bool operator <(PowerReading a, PowerReading b) => a.Wattage < b.Wattage;
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//
