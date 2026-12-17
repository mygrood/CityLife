using System;
using ColossalFramework;

namespace CityLife.Diagnostics
{
    internal static class StatisticsCollector
    {
        internal static void Capture(CsvBatch b, bool initial)
        {
            var stats = Singleton<StatisticsManager>.instance;
            int[] scheduled = CollectionSchedule.Statistics[b.Frame & 4095];
            int count = initial ? (int)StatisticType.Count : scheduled.Length;
            for (int i = 0; i < count; i++)
            {
                var type = (StatisticType)(initial ? i : scheduled[i]);
                try
                {
                    var entry = stats.Get(type);
                    object value = entry == null ? null : (object)entry.GetLatestInt64();
                    if (type == StatisticType.TrafficFlow) b.Row("traffic", "flow", value);
                    if (type == StatisticType.PlayerDebt) b.Row("debt", "debt_raw", value);
                    b.Row("statistics", "category,storage,latest_raw", type, entry == null ? "missing" : entry.GetType().Name, value);
                    if (entry == null) continue;
                    // Уровни образования и группы туристов известны из District.SimulationStep.
                    int size = type == StatisticType.Unemployed || type == StatisticType.EligibleWorkers ? 4 :
                        type == StatisticType.TouristVisits ? 3 : 0;
                    for (int j = 0; j < size; j++)
                    {
                        var child = entry.Get(j);
                        b.Row("breakdown", "category,index,latest_raw", type, j,
                            child == null ? null : (object)child.GetLatestInt64());
                    }
                }
                catch (Exception ex) { b.Error(type.ToString(), ex); }
            }
        }
    }
}
