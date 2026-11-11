namespace SmartX.Domain.Entities;

// Tree key: time first, then the pipeline sequence number. Two readings can share a
// timestamp (one batch is stamped with the same instant), and the tree needs unique keys.
public readonly record struct HistoryKey(DateTime Timestamp, long Sequence) : IComparable<HistoryKey>
{
    public int CompareTo(HistoryKey other)
    {
        int byTime = Timestamp.CompareTo(other.Timestamp);
        return byTime != 0 ? byTime : Sequence.CompareTo(other.Sequence);
    }

    // Operator overloads so keys read naturally in range checks (key >= from && key <= to).
    public static bool operator <(HistoryKey left, HistoryKey right) => left.CompareTo(right) < 0;
    public static bool operator >(HistoryKey left, HistoryKey right) => left.CompareTo(right) > 0;
    public static bool operator <=(HistoryKey left, HistoryKey right) => left.CompareTo(right) <= 0;
    public static bool operator >=(HistoryKey left, HistoryKey right) => left.CompareTo(right) >= 0;
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//