using Microsoft.Extensions.Options;
using SmartX.Application.DTOs;
using SmartX.Application.Options;
using SmartX.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;


namespace SmartX.Application.Services
{
    public interface IAlarmEvaluationService
    {
        AlertSeverity EvaluateMoisture(float percent);
        AlertSeverity EvaluateWattage(int wattage);
        AlarmFloodStatusDto RegisterAndCheckFlood(AlertSeverity severity);
        AlarmFloodStatusDto GetFloodStatus();
    }

    public class AlarmEvaluationService(IOptions<AlarmThresholdOptions> options) : IAlarmEvaluationService
    {
        private readonly AlarmThresholdOptions _t = options.Value;
        private readonly Queue<(DateTime Timestamp, AlertSeverity Severity)> _recentAlerts = new();
        private readonly Lock _lock = new();

        public AlertSeverity EvaluateMoisture(float percent) =>
            percent <= _t.MoistureCriticalPercent ? AlertSeverity.Critical :
            percent <= _t.MoistureWarningPercent ? AlertSeverity.Warning :
            AlertSeverity.Info;

        public AlertSeverity EvaluateWattage(int wattage) =>
            wattage >= _t.WattageCriticalCeiling ? AlertSeverity.Critical :
            wattage >= _t.WattageWarningCeiling ? AlertSeverity.Warning :
            AlertSeverity.Info;

        public AlarmFloodStatusDto RegisterAndCheckFlood(AlertSeverity severity)
        {
            lock (_lock)
            {
                var now = DateTime.UtcNow;
                _recentAlerts.Enqueue((now, severity));
                Prune(now);

                var window = _recentAlerts.ToList();
                int criticalCount = window.Count(a => a.Severity == AlertSeverity.Critical);
                double criticalPct = window.Count == 0 ? 0 : (double)criticalCount / window.Count * 100;


                bool capExceeded = severity == AlertSeverity.Critical
                    && window.Count >= 5
                    && criticalPct > _t.MaxCriticalPercentageOfAlerts;

                return new AlarmFloodStatusDto(
                    window.Count, criticalCount, Math.Round(criticalPct, 1),
                    IsFlooding: window.Count > _t.AntiFloodMaxAlertsPerWindow,
                    CriticalCapExceeded: capExceeded);
            }
        }

        public AlarmFloodStatusDto GetFloodStatus()
        {
            lock (_lock)
            {
                Prune(DateTime.UtcNow);
                var window = _recentAlerts.ToList();
                int criticalCount = window.Count(a => a.Severity == AlertSeverity.Critical);
                double criticalPct = window.Count == 0 ? 0 : (double)criticalCount / window.Count * 100;

                return new AlarmFloodStatusDto(
                    window.Count, criticalCount, Math.Round(criticalPct, 1),
                    IsFlooding: window.Count > _t.AntiFloodMaxAlertsPerWindow,
                    CriticalCapExceeded: false);
            }
        }

        private void Prune(DateTime now)
        {
            var cutoff = now.AddMinutes(-_t.AntiFloodWindowMinutes);
            while (_recentAlerts.Count > 0 && _recentAlerts.Peek().Timestamp < cutoff)
                _recentAlerts.Dequeue();
        }
    }
}
