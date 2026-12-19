using System;
using System.Collections.Generic;

namespace CityLife.Core
{
    internal enum CityEventType
    {
        Founded, Settled, FirstJobs, PopulationReached, PositiveBalance,
        LowHappiness, Shortage, Outage, Restored, Village, MonthlySummary,
        MilestoneUnlocked
    }

    internal sealed class CityEvent
    {
        internal readonly CityEventType Type;
        internal readonly DateTime Date;
        internal readonly string Text;
        internal readonly int Value;
        internal readonly int Network;

        internal CityEvent(CityEventType type, DateTime date, string text, int value = 0, int network = -1)
        {
            Type = type;
            Date = date;
            Text = text;
            Value = value;
            Network = network;
        }
    }

    // Одна очередь на город. Подписчики работают в OnUpdate вне блокировки симуляции.
    internal sealed class CityEventService
    {
        private readonly Queue<CityEvent> pending = new Queue<CityEvent>();
        internal event Action<CityEvent> Received;

        internal void Publish(CityEvent item)
        {
            lock (pending) pending.Enqueue(item);
        }

        internal void Dispatch()
        {
            for (int i = 0; i < 32; i++)
            {
                CityEvent item;
                lock (pending)
                {
                    if (pending.Count == 0) return;
                    item = pending.Dequeue();
                }
                var handlers = Received;
                if (handlers == null) continue;
                foreach (Action<CityEvent> handler in handlers.GetInvocationList())
                {
                    try { handler(item); }
                    catch (Exception ex) { UnityEngine.Debug.LogError("[CityLife events] " + ex); }
                }
            }
        }
    }
}
