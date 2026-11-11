using SmartX.Application.Interfaces;
using SmartX.Application.Services;
using SmartX.Domain.Entities;
using SmartX.Domain.Enums;

namespace SmartX.Infrastructure.Seeding;

// Fills the long-term history store with a week of past readings at startup. It writes ONLY to
// the history store: the API stamps live readings on arrival, so past data cannot come through
// the pipeline, and bypassing the pipeline and registry keeps the Part 2 numbers untouched.
public static class HistoryBackfill
{
    private const int DeviceCount = 15;
    private const int MoistureIncidentDevice = 9;   // ESP32-009 dips below 20 %
    private const int PowerIncidentDevice = 7;      // ESP32-007 spikes above 2000 W

    public static int Run(IHistoryStore history, IAlarmEvaluationService alarms,
        DateTime nowUtc, int days, int intervalMinutes)
    {
        days = Math.Max(1, days);
        intervalMinutes = Math.Max(1, intervalMinutes);

        // Snap to the whole minute so every backfilled timestamp is a clean boundary.
        var end = new DateTime(nowUtc.Ticks - nowUtc.Ticks % TimeSpan.TicksPerMinute, DateTimeKind.Utc);
        int pointsPerDevice = days * 24 * 60 / intervalMinutes;

        // Planned incidents, the day before startup (UTC): 13:00 and 12:30 UTC are 15:00 and 14:30 SAST.
        var yesterday = end.Date.AddDays(-1);
        var dipStart = yesterday.AddHours(13);
        var dipEnd = dipStart.AddMinutes(20);
        var spikeStart = yesterday.AddHours(12).AddMinutes(30);
        var spikeEnd = spikeStart.AddMinutes(5);

        var rng = new Random(42);   // fixed seed: the same history on every start
        int written = 0;

        for (int i = 1; i <= DeviceCount; i++)
        {
            string mac = $"ESP32-{i:D3}";
            var category = (SensorCategory)(i % 3);

            // Oldest first. Sorted input is the worst case for a plain BST, which is what the AVL rotations are for.
            for (int k = pointsPerDevice - 1; k >= 0; k--)
            {
                var t = end.AddMinutes(-(k * intervalMinutes));
                double hour = (t.TimeOfDay.TotalHours + 2) % 24;   // SAST wall clock for the daily curves
                double noise = rng.NextDouble();                    // always drawn, so the data stays deterministic

                double value;
                AlertSeverity severity;
                switch (category)
                {
                    case SensorCategory.Environmental:
                        bool inDip = i == MoistureIncidentDevice && t >= dipStart && t < dipEnd;
                        value = Moisture(i, hour, inDip, noise);
                        // Pure threshold check only. RegisterAndCheckFlood is never called here.
                        severity = alarms.EvaluateMoisture((float)value);
                        break;
                    case SensorCategory.PowerConsumption:
                        bool inSpike = i == PowerIncidentDevice && t >= spikeStart && t < spikeEnd;
                        int watts = Power(i, hour, inSpike, noise);
                        value = watts;
                        severity = alarms.EvaluateWattage(watts);
                        break;
                    default: // Actuator: valve open or closed, switching through the day
                        value = (t.Hour + i) % 6 < 2 ? 1 : 0;
                        severity = AlertSeverity.Info;
                        break;
                }

                // Sequence 0: backfilled readings never went through the pipeline.
                history.Add(new PipelineItem(mac, category, value, t, severity));
                written++;
            }
        }
        return written;
    }

    // Same 52..65 base as the live seeder, plus a gentle daily swing and a little noise.
    // Stays above the 35 % warning level, so only the planned dip raises alerts.
    private static double Moisture(int i, double hour, bool inDip, double noise)
    {
        if (inDip) return Math.Round(10 + noise * 6, 1);   // 10..16, critical
        double basis = 52 + (i * 3 % 14);
        return Math.Round(basis + 4 * Math.Sin(2 * Math.PI * (hour - 6) / 24) + (noise * 3 - 1.5), 1);
    }

    // Same 700..1190 base as the live seeder, plus a daytime load curve (peak about 200 W at midday).
    // Tops out near 1440 W, under the 1500 W warning level, so only the planned spike raises alerts.
    private static int Power(int i, double hour, bool inSpike, double noise)
    {
        if (inSpike) return 2300 + (int)(noise * 100);   // 2300..2399, critical
        int basis = 700 + (i * 70 % 500);
        double load = 200 * Math.Max(0, Math.Sin(Math.PI * (hour - 6) / 12));
        return basis + (int)Math.Round(load + (noise * 100 - 50));
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//