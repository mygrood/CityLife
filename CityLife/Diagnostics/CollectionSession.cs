using System;
using System.Threading;
using ColossalFramework;
using CityLife.GameIntegration;
using UnityEngine;

namespace CityLife.Diagnostics
{
    internal sealed class CollectionSession
    {
        internal static volatile CollectionSession Current;
        private readonly object gate = new object();
        private readonly SimulationManager sim = Singleton<SimulationManager>.instance;
        private readonly DistrictCollector districts = new DistrictCollector();
        private readonly EconomyCollector economy = new EconomyCollector();
        private readonly CitizenCollector citizens = new CitizenCollector();
        private readonly BatchWriter writer;
        private MilestoneListener milestones;
        private bool ready, closed;
        private uint last;
        private long citizenTicks;
        private int citizenFrames;
        private static long Clock() { return System.Diagnostics.Stopwatch.GetTimestamp(); }
        private DateTime lastDate;
        private int speed, pending;
        private bool paused, forced;
        private float nextPoll;

        internal CollectionSession(string mode)
        {
            writer = new BatchWriter(CityIdentity.Read(sim, mode), LogPath.Directory);
        }

        internal void Start()
        {
            milestones = new MilestoneListener(this);
            Current = this;
            sim.AddAction(Initialize);
        }

        private CsvBatch Batch(string type)
        {
            return new CsvBatch(sim.m_currentFrameIndex, sim.m_currentGameTime, type);
        }

        private void State(CsvBatch b)
        {
            speed = sim.FinalSimulationSpeed;
            paused = sim.SimulationPaused;
            forced = sim.ForcedSimulationPaused;
            b.Row("simulation", "tick,paused,forced_pause,selected_speed,actual_speed,night",
                sim.m_currentTickIndex, paused, forced, sim.SelectedSimulationSpeed, speed, sim.m_isNightTime);
        }

        private void Initialize()
        {
            lock (gate)
            {
                if (closed || ready) return;
                var b = Batch("Initial");
                last = b.Frame;
                lastDate = b.GameTime;
                State(b);
                b.Try("milestones", delegate { milestones.Initial(b); });
                for (int id = 0; id < 128; id++)
                    if (districts.Due(id)) District(b, id, true);
                b.Try("economy", delegate { economy.Capture(b, false); });
                b.Try("demand", delegate { EconomyCollector.Demand(b); });
                b.Try("resources", delegate { ResourceCollector.Resources(b); });
                b.Try("statistics", delegate { StatisticsCollector.Capture(b, true); });
                writer.Send(b);
                ready = true;
            }
        }

        private void District(CsvBatch b, int id, bool weekly)
        {
            try { districts.Capture(b, id, weekly, false); }
            catch (Exception ex) { b.Error("district." + id, ex); }
        }

        internal void Notify(Action<CsvBatch> capture)
        {
            lock (gate)
            {
                if (closed) return;
                var b = Batch("Event");
                capture(b);
                writer.Send(b);
            }
        }

        internal void Frame()
        {
            lock (gate)
            {
                if (closed || !ready) return;
                uint frame = sim.m_currentFrameIndex;
                if (frame == last) return;
                uint prior = last;
                last = frame;
                lastDate = sim.m_currentGameTime;
                try { Process(frame, prior); }
                catch (Exception ex)
                {
                    var error = Batch("Event");
                    error.Error("frame", ex);
                    writer.Send(error);
                }
            }
        }

        private void Process(uint frame, uint prior)
        {
            int phase = (int)(frame & 255);
            int week = (int)(frame & 4095);
            int id = CollectionSchedule.District(frame);
            bool district = id >= 0 && districts.Due(id);
            bool gap = frame != unchecked(prior + 1);
            bool state = paused != sim.SimulationPaused || forced != sim.ForcedSimulationPaused || sim.FinalSimulationSpeed != speed;
            bool stats = CollectionSchedule.Statistics[week].Length > 0;
            CsvBatch b = gap || district || state || stats ? Batch("Periodic") : null;
            if (gap)
            {
                b.Row("gaps", "from_frame,to_frame,reason,count", prior + 1, frame - 1, "simulation", unchecked(frame - prior - 1));
                citizens.Fail();
                citizens.Finish(b);
            }
            long before = Clock();
            try { citizens.Step(frame); }
            catch (Exception ex)
            {
                citizens.Fail();
                if (b == null) b = Batch("Periodic");
                b.Error("residents", ex);
            }
            citizenTicks += Clock() - before;
            citizenFrames++;
            if (b == null) return;
            if (phase == 255) CitizenTiming(b);
            Collect(b, phase, week, id, district, state, stats);
            writer.Send(b);
        }

        private void CitizenTiming(CsvBatch b)
        {
            if (citizenFrames == 0) return;
            b.Timing("citizens", citizenTicks, citizenFrames);
            citizenTicks = 0;
            citizenFrames = 0;
        }

        private void Collect(CsvBatch b, int phase, int week, int id, bool district, bool state, bool stats)
        {
            // На последнем кадре недели совпадают сразу несколько задач.
            if (phase == 1 || state) State(b);
            if (district)
            {
                long start = Clock();
                District(b, id, CollectionSchedule.Weekly(b.Frame));
                b.Timing("district", Clock() - start, 1);
            }
            if (phase == 0) b.Try("demand", delegate { EconomyCollector.Demand(b); });
            if (phase == 255)
            {
                b.Try("economy", delegate { economy.Capture(b, false); });
                b.Try("resources", delegate { ResourceCollector.Resources(b); });
            }
            if (stats) b.Try("statistics", delegate { StatisticsCollector.Capture(b, false); });
            if (week == 4095) b.Try("residents", delegate { citizens.Finish(b); });
        }

        internal void Poll()
        {
            if (Time.realtimeSinceStartup < nextPoll) return;
            nextPoll = Time.realtimeSinceStartup + 1;
            Report();
            if (!sim.SimulationPaused && !sim.ForcedSimulationPaused) return;
            if (Interlocked.CompareExchange(ref pending, 1, 0) != 0) return;
            try { sim.AddAction(WhilePaused); }
            catch (Exception ex) { Interlocked.Exchange(ref pending, 0); Debug.LogError("[CityLife] " + ex); }
        }

        private void WhilePaused()
        {
            try
            {
                lock (gate)
                {
                    if (!ready || closed || (!sim.SimulationPaused && !sim.ForcedSimulationPaused)) return;
                    var b = Batch("Changed");
                    if (paused != sim.SimulationPaused || forced != sim.ForcedSimulationPaused || speed != sim.FinalSimulationSpeed)
                        State(b);
                    b.Try("economy", delegate { economy.Capture(b, true); });
                    for (int i = 0; i < 128; i++)
                        if (districts.Due(i)) districts.Capture(b, i, false, true);
                    writer.Send(b);
                }
            }
            catch (Exception ex) { Debug.LogError("[CityLife] " + ex); }
            finally { Interlocked.Exchange(ref pending, 0); }
        }

        private void Report()
        {
            string failure = writer.Failure();
            if (failure != null) Debug.LogError("[CityLife] " + failure);
        }

        internal void Close()
        {
            lock (gate)
            {
                if (closed) return;
                closed = true;
                if (Current == this) Current = null;
                if (milestones != null) milestones.Detach();
                if (ready)
                {
                    var b = new CsvBatch(last, lastDate, "Final");
                    b.Try("residents", delegate { citizens.Finish(b); });
                    CitizenTiming(b);
                    b.Event("city.closed", "last observed frame");
                    writer.Send(b);
                }
            }
            if (!writer.Close()) Debug.LogWarning("[CityLife] CSV queue is still draining");
            Report();
        }
    }
}
