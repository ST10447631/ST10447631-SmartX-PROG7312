using System.Numerics;

namespace SmartX.Domain.Entities;

/// <summary>
/// A numeric telemetry reading with overloaded arithmetic and comparison operators.
/// Generic maths (INumber&lt;T&gt;) lets one implementation serve float moisture and
/// int wattage. T stays a struct, so there is no boxing.
/// Valve (bool) states are not numeric and stay on TelemetryPacket&lt;bool&gt;.
/// </summary>
public readonly struct SensorReading<T> : IEquatable<SensorReading<T>>, IComparable<SensorReading<T>>
    where T : struct, INumber<T>
{
    public SensorReading(string deviceMac, T value, DateTime timestamp)
    {
        DeviceMac = deviceMac;
        Value = value;
        Timestamp = timestamp;
    }

    public string DeviceMac { get; }
    public T Value { get; }
    public DateTime Timestamp { get; }

    /// <summary>Magnitude of a delta, so rises and drops are judged the same way.</summary>
    public SensorReading<T> Abs() => new(DeviceMac, T.Abs(Value), Timestamp);

    // Aggregation: Meter3 = Meter1 + Meter2 (combined load across meters).
    public static SensorReading<T> operator +(SensorReading<T> a, SensorReading<T> b) =>
        new(CombinedId(a.DeviceMac, b.DeviceMac, "AGGREGATE"), a.Value + b.Value, Latest(a.Timestamp, b.Timestamp));

    // Delta: current - previous gives the change between two readings (spike detection).
    public static SensorReading<T> operator -(SensorReading<T> a, SensorReading<T> b) =>
        new(CombinedId(a.DeviceMac, b.DeviceMac, "DELTA"), a.Value - b.Value, Latest(a.Timestamp, b.Timestamp));

    // Comparison operators compare the measured value (magnitude), not device or time.
    // C# requires these in pairs: > with <, >= with <=, == with !=.
    public static bool operator >(SensorReading<T> a, SensorReading<T> b) => a.Value > b.Value;
    public static bool operator <(SensorReading<T> a, SensorReading<T> b) => a.Value < b.Value;
    public static bool operator >=(SensorReading<T> a, SensorReading<T> b) => a.Value >= b.Value;
    public static bool operator <=(SensorReading<T> a, SensorReading<T> b) => a.Value <= b.Value;
    public static bool operator ==(SensorReading<T> a, SensorReading<T> b) => a.Value == b.Value;
    public static bool operator !=(SensorReading<T> a, SensorReading<T> b) => a.Value != b.Value;

    // Equality is value-based, so Equals/GetHashCode must agree with == (compiler warns otherwise).
    public bool Equals(SensorReading<T> other) => Value == other.Value;
    public override bool Equals(object? obj) => obj is SensorReading<T> other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode();

    // IComparable keeps ordering consistent with the < and > operators (sorting, priority comparers).
    public int CompareTo(SensorReading<T> other) => Value.CompareTo(other.Value);

    public override string ToString() => $"{DeviceMac}: {Value} @ {Timestamp:HH:mm:ss}";

    private static DateTime Latest(DateTime a, DateTime b) => a >= b ? a : b;

    // Same device: keep its MAC, so a delta stays attributable to that sensor.
    // Different devices: use a fixed label, so summing thousands of nodes never builds a huge string.
    private static string CombinedId(string a, string b, string label) => a == b ? a : label;
}