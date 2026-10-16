namespace SmartX.Domain.Entities;

// One point on a device's timeline graph, read out of the SortedDictionary.
public sealed record TimelinePoint(DateTime Timestamp, double Value);