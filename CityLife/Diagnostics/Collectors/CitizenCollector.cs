using System;
using ColossalFramework;

namespace CityLife.Diagnostics
{
    internal sealed class CitizenCollector
    {
        // Свой генератор, чтобы не трогать рандом игры.
        private readonly Random random = new Random();
        private readonly Citizen[] sample = new Citizen[256];
        private readonly int[] ids = new int[256];
        private readonly int[,,,] groups = new int[5, 4, 3, 2];
        private readonly int[,,] families = new int[6, 6, 6];
        private int count, homes, slots, units, frames;
        private uint start;
        private bool broken;

        private static bool Resident(Citizen c)
        {
            return (c.m_flags & (Citizen.Flags.Created | Citizen.Flags.Dead | Citizen.Flags.Tourist |
                Citizen.Flags.DummyTraffic)) == Citizen.Flags.Created;
        }

        private static bool Jobless(Citizen c)
        {
            var group = Citizen.GetAgeGroup(c.m_age);
            return (group == Citizen.AgeGroup.Young || group == Citizen.AgeGroup.Adult) && c.Unemployed != 0;
        }

        internal void Step(uint frame)
        {
            if (frames++ == 0) start = frame;
            if (broken) return;
            var manager = Singleton<CitizenManager>.instance;
            var people = manager.m_citizens.m_buffer;
            var households = manager.m_units.m_buffer;
            int phase = (int)(frame & 4095);
            for (int i = phase * 256; i < (phase + 1) * 256 && i < people.Length; i++)
            {
                slots++;
                Citizen c = people[i];
                if (!Resident(c)) continue;
                groups[(int)Citizen.GetAgeGroup(c.m_age), (int)c.EducationLevel, (int)c.WealthLevel, Jobless(c) ? 1 : 0]++;
                int pick = count < sample.Length ? count : random.Next(count + 1);
                count++;
                if (pick < sample.Length) { sample[pick] = c; ids[pick] = i; }
            }
            const CitizenUnit.Flags home = CitizenUnit.Flags.Created | CitizenUnit.Flags.Home;
            for (int i = phase * 128; i < (phase + 1) * 128 && i < households.Length; i++)
            {
                units++;
                var unit = households[i];
                if ((unit.m_flags & home) != home || unit.m_building == 0) continue;
                int size = 0, children = 0, jobless = 0;
                for (int j = 0; j < 5; j++)
                {
                    uint id = unit.GetCitizen(j);
                    if (id == 0 || id >= people.Length) continue;
                    Citizen c = people[id];
                    if (!Resident(c) || c.m_homeBuilding != unit.m_building) continue;
                    size++;
                    if (Citizen.GetAgeGroup(c.m_age) == Citizen.AgeGroup.Child) children++;
                    if (Jobless(c)) jobless++;
                }
                if (size == 0) continue;
                families[size, children, jobless]++;
                homes++;
            }
        }

        internal void Fail() { broken = true; }

        internal void Finish(CsvBatch b)
        {
            if (frames == 0) return;
            bool partial = broken || frames != 4096 || (start & 4095) != 0;
            b.Row("coverage", "first_frame,frames,citizen_slots,unit_slots,residents,households,partial",
                start, frames, slots, units, count, homes, partial);
            for (int a = 0; a < 5; a++)
            for (int e = 0; e < 4; e++)
            for (int w = 0; w < 3; w++)
            for (int u = 0; u < 2; u++)
                if (groups[a,e,w,u] != 0)
                    b.Row("citizens_summary", "age_group,education,wealth,unemployed,count,partial",
                        (Citizen.AgeGroup)a, (Citizen.Education)e, (Citizen.Wealth)w, u, groups[a,e,w,u], partial);
            for (int s = 1; s <= 5; s++)
            for (int c = 0; c <= s; c++)
            for (int u = 0; u <= s; u++)
                if (families[s,c,u] != 0)
                    b.Row("households", "size,children,unemployed,count,partial", s, c, u, families[s,c,u], partial);
            for (int i = 0; i < Math.Min(count, sample.Length); i++)
            {
                var c = sample[i];
                b.Row("residents_sample", "citizen_id,age_raw,health,wellbeing,happiness,education,wealth,unemployed_raw,home,work_or_school,partial",
                    ids[i], c.m_age, c.m_health, c.m_wellbeing, Citizen.GetHappiness(c.m_health, c.m_wellbeing),
                    c.EducationLevel, c.WealthLevel, c.Unemployed, c.m_homeBuilding, c.m_workBuilding, partial);
            }
            Array.Clear(groups, 0, groups.Length);
            Array.Clear(families, 0, families.Length);
            frames = count = homes = slots = units = 0;
            broken = false;
        }
    }
}
