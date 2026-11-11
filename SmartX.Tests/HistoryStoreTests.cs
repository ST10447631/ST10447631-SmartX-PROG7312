using SmartX.Application.Services;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;
using Xunit;

namespace SmartX.Tests;

public class HistoryStoreTests
{
    private static readonly DateTime T0 = new(2026, 11, 11, 12, 0, 0, DateTimeKind.Utc);

    // Three readings, one minute apart: T0, T0+1, T0+2 minutes.
    private static HistoryStore BuildStore()
    {
        var store = new HistoryStore();
        for (int i = 0; i < 3; i++)
            store.Add(new PipelineItem("ESP32-009", SensorCategory.Environmental,
                50 + i, T0.AddMinutes(i), AlertSeverity.Info, i + 1));
        return store;
    }

    [Fact]
    public void QueryRange_IncludesBothEnds()
    {
        var result = BuildStore().QueryRange("ESP32-009", T0, T0.AddMinutes(1), 100, false);

        Assert.NotNull(result);
        Assert.Equal(2, result!.Items.Count);
        Assert.Equal(2, result.TotalInRange);
    }

    [Fact]
    public void QueryRange_NewestFirst_ReversesOrder()
    {
        var result = BuildStore().QueryRange("ESP32-009", T0, T0.AddMinutes(2), 100, true);

        Assert.Equal(new[] { 52.0, 51.0, 50.0 }, result!.Items.Select(i => i.Value).ToArray());
    }

    [Fact]
    public void QueryRange_UnknownMac_ReturnsNull()
    {
        Assert.Null(BuildStore().QueryRange("ESP32-999", T0, T0.AddMinutes(2), 100, false));
    }

    [Fact]
    public void QueryRange_EmptyRange_HasNullSummary()
    {
        var result = BuildStore().QueryRange("ESP32-009", T0.AddDays(1), T0.AddDays(2), 100, false);

        Assert.Empty(result!.Items);
        Assert.Equal(0, result.Summary.Count);
        Assert.Null(result.Summary.Min);
    }

    [Fact]
    public void QueryRange_Limit_TruncatesButTotalsStayFull()
    {
        var result = BuildStore().QueryRange("ESP32-009", T0, T0.AddMinutes(2), 1, false);

        Assert.Single(result!.Items);
        Assert.Equal(3, result.TotalInRange);
        Assert.True(result.Truncated);
        Assert.Equal(51.0, result.Summary.Average);
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//