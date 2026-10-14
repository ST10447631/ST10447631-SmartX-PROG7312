using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.Options
{
    public class AlarmThresholdOptions
    {
        public const string SectionName = "AlarmThresholds";

        public float MoistureCriticalPercent { get; set; } = 20f;
        public float MoistureWarningPercent { get; set; } = 35f;
        public int WattageCriticalCeiling { get; set; } = 2000;
        public int WattageWarningCeiling { get; set; } = 1500;

        // Rate-of-change alarm: a jump larger than this between two consecutive readings
        // from the same device is a spike, even if the absolute value is still in the normal range.
        public float MoistureSpikeDelta { get; set; } = 25f;
        public int WattageSpikeDelta { get; set; } = 500;

        // Following industry standrard, more then 10 alerts in 10 minutes and its considered flooding
        public int AntiFloodWindowMinutes { get; set; } = 10;
        public int AntiFloodMaxAlertsPerWindow { get; set; } = 10;

        // Following industry standard, if more than 5% of alerts are critical, then the system is considered to be in a critical state
        public double MaxCriticalPercentageOfAlerts { get; set; } = 5.0;
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//
