using SmartX.Domain.Entities;
using Xunit;

namespace SmartX.Tests;

public class HistoryKeyTests
{
    private static readonly DateTime T = new(2026, 11, 11, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void SameTimestamp_IsOrderedBySequence()
    {
        var a = new HistoryKey(T, 1);
        var b = new HistoryKey(T, 2);

        Assert.True(a < b);
        Assert.True(b > a);
        Assert.True(a <= b);
        Assert.True(b >= a);
        Assert.False(a > b);
    }

    [Fact]
    public void TimestampWinsOverSequence()
    {
        var earlierHighSequence = new HistoryKey(T, 999);
        var later = new HistoryKey(T.AddTicks(1), 0);

        Assert.True(later > earlierHighSequence);
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//