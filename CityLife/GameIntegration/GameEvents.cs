using CityLife.Core;
using ColossalFramework;

namespace CityLife.GameIntegration
{
    // Подписки игрового процесса живут независимо от записи диагностических CSV.
    internal sealed class GameEvents
    {
        private readonly UnlockManager unlocks = Singleton<UnlockManager>.instance;
        private readonly CityEventService events;

        internal GameEvents(CityEventService events)
        {
            this.events = events;
            unlocks.EventMilestoneUnlocked += OnMilestone;
        }

        private void OnMilestone(MilestoneInfo info)
        {
            if (info == null) return;
            events.Publish(new CityEvent(CityEventType.MilestoneUnlocked,
                Singleton<SimulationManager>.instance.m_currentGameTime, info.m_name));
        }

        internal void Detach()
        {
            if (unlocks != null) unlocks.EventMilestoneUnlocked -= OnMilestone;
        }
    }
}
