using CityLife.Core;
using System;
using ColossalFramework;

namespace CityLife.UI
{
    // Один срез на пересчёт города. 16 интервалов — игровая неделя.
    internal sealed class Overview
    {
        internal static volatile Overview Active;
        internal volatile Sample Latest;
        internal volatile bool Unavailable;
        internal readonly CityEventService Events = new CityEventService();
        internal readonly Chronicle Journal = new Chronicle();

        internal sealed class Sample
        {
            internal uint Frame;
            internal string City, Stage, Goal;
            internal DateTime Date, Founded, Settled, Start, TrendStart;
            internal float Progress;
            internal bool Society, BeforeVillage, Jobs;
            internal int Homes, Families, Unemployed;
            internal uint[] Ages, Education, Jobless;
            internal long Balance;
            internal DateTime[] ShortageSince;
            internal Chronicle.Entry[] Events;
            internal CityEvent[] Changes;
            internal int[] Values, Used, Capacity, Trend, AffectedBuildings;
            internal int[] Previous;

        }

        internal void Capture(bool initial)
        {
            if ((initial && Latest != null)) return;
            try
            {
                var sim = Singleton<SimulationManager>.instance;
                uint frame = sim.m_currentFrameIndex;
                if (!initial && (frame & 255) != 1) return;
                var d = Singleton<DistrictManager>.instance.m_districts.m_buffer[0];
                var goal = Singleton<UnlockManager>.instance.GetCurrentMilestone();
                var stage = goal == null ? null : goal.m_prevMilestone;
                var economy = Singleton<EconomyManager>.instance;
                var s = new Sample {
                    Date = sim.m_currentGameTime, Balance = economy.LastCashDelta,
                    Goal = goal == null ? null : goal.GetLocalizedName(),
                    Progress = goal == null ? 1 : goal.GetProgress(),
                    BeforeVillage = goal != null && goal.m_name == "Milestone1",
                    Homes = (int)d.m_residentialData.m_finalBuildingCount,
                    Families = (int)d.m_residentialData.m_finalAliveCount,
                    Ages = new uint[] { d.m_childData.m_finalCount, d.m_teenData.m_finalCount,
                        d.m_youngData.m_finalCount, d.m_adultData.m_finalCount, d.m_seniorData.m_finalCount },
                    Education = new uint[] { d.m_educated0Data.m_finalCount, d.m_educated1Data.m_finalCount,
                        d.m_educated2Data.m_finalCount, d.m_educated3Data.m_finalCount },
                    Jobless = new uint[] { d.m_educated0Data.m_finalUnemployed, d.m_educated1Data.m_finalUnemployed,
                        d.m_educated2Data.m_finalUnemployed, d.m_educated3Data.m_finalUnemployed },
                    City = sim.m_metaData.m_CityName, Frame = frame,
                    Stage = stage == null ? "Поселение" : stage.GetLocalizedName(),
                    Values = new int[] { (int)d.m_populationData.m_finalCount, d.m_finalHappiness,
                        d.m_residentialData.m_finalHealth, d.GetUnemployment(),
                        d.GetWorkerCount(), d.GetWorkplaceCount() },
                    AffectedBuildings = GameIntegration.BuildingProblems.Count(),
                    Used = new[] { d.GetElectricityConsumption(), d.GetWaterConsumption(), d.GetSewageAccumulation() },
                    Capacity = new[] { d.GetElectricityCapacity(), d.GetWaterCapacity(), d.GetSewageCapacity() }
                };
                foreach (uint n in s.Jobless) s.Unemployed += (int)n;
                Journal.Observe(s);
                Latest = s;
                if (s.Changes != null)
                    foreach (var item in s.Changes) Events.Publish(item);
                Unavailable = false;
            }
            catch (Exception ex)
            {
                if (Unavailable) return;
                Unavailable = true;
                UnityEngine.Debug.LogError("[CityLife UI] " + ex);
            }
        }

        internal static readonly string[] Networks = { "Электричество", "Вода", "Канализация" };

    }
}
