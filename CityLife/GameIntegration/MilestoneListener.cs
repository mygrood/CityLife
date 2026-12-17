using System;
using ColossalFramework;
using CityLife.Diagnostics;

namespace CityLife.GameIntegration
{
    internal sealed class MilestoneListener
    {
        private readonly UnlockManager manager = Singleton<UnlockManager>.instance;
        private readonly CollectionSession session;

        internal MilestoneListener(CollectionSession owner)
        {
            session = owner;
            manager.EventMilestoneUnlocked += Unlocked;
        }

        internal void Initial(CsvBatch b)
        {
            // Игра возвращает первую ещё закрытую цель.
            MilestoneInfo next = manager.GetCurrentMilestone();
            if (next == null) return;
            Add(b, "next_goal", next);
            if (next.m_prevMilestone != null && manager.Unlocked(next.m_prevMilestone))
                Add(b, "already_unlocked", next.m_prevMilestone);
        }

        private static void Add(CsvBatch b, string source, MilestoneInfo info)
        {
            b.Row("milestones", "source,name,kind,reward_raw", source, info.m_name, info.GetType().Name, info.m_rewardCash);
        }

        private void Unlocked(MilestoneInfo info)
        {
            if (info == null) return;
            try { session.Notify(delegate(CsvBatch b) { Add(b, "game_event", info); }); }
            catch (Exception ex) { UnityEngine.Debug.LogError("[CityLife] " + ex); }
        }

        internal void Detach() { manager.EventMilestoneUnlocked -= Unlocked; }
    }
}
