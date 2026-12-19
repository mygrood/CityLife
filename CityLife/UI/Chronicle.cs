using CityLife.Core;
using System;
using System.IO;
using System.Collections.Generic;

namespace CityLife.UI
{
    internal sealed class Chronicle
    {
        internal sealed class Entry
        {
            internal readonly DateTime Date;
            internal readonly int Kind;
            internal readonly string Text;

            internal Entry(DateTime date, int kind, string text)
            {
                Date = date;
                Kind = kind;
                Text = text;
            }
        }

        private readonly List<Entry> log = new List<Entry>();
        private Entry[] published = new Entry[0];
        internal bool NewCity;
        private readonly PopulationHistory history = new PopulationHistory();
        private DateTime settled;
        private DateTime start, founded, last;
        private int peak, monthStart, population, deficits;
        private readonly DateTime[] shortageSince = new DateTime[3];
        private bool startBalanceUnknown, positiveSeen, homes, jobs, village, lowMood;

        private readonly List<CityEvent> changes = new List<CityEvent>();
        private void Record(CityEventType type, DateTime date, int kind, string text, int value = 0, int network = -1)
        {
            changes.Add(new CityEvent(type, date, text, value, network));
            Add(date, kind, text);
        }

        private void Add(DateTime date, int kind, string text)
        {
            log.Add(new Entry(date, kind, text));
        }

        internal void Observe(Overview.Sample s)
        {
            lock (log)
            {
                changes.Clear();
                DateTime now = s.Date.Date;
                int people = s.Values[0];
                bool first = start == DateTime.MinValue;
                if (first)
                {
                    start = now;
                    monthStart = population = peak = people;
                    village = !s.BeforeVillage;
                    homes = s.Homes > 0;
                    jobs = s.Values[5] > 0;
                    if (NewCity)
                    {
                        founded = now;
                        Record(CityEventType.Founded, now, 4, "Основано поселение");
                        peak = 0;
                    }
                    else Add(now, 4, "Начало наблюдений · жителей " + people);
                }
                else if (now.Month != last.Month || now.Year != last.Year)
                {
                    var firstDay = new DateTime(last.Year, last.Month, 1);
                    if (start <= firstDay && firstDay.AddMonths(1) == now)
                        Record(CityEventType.MonthlySummary, now.AddDays(-1), 1, "Итоги месяца · жителей " + population +
                            " (" + (population - monthStart).ToString("+0;-0;0") + ")");
                    monthStart = population;
                }

                if (s.Balance > 0 && !positiveSeen)
                {
                    positiveSeen = true;
                    if (!first && !startBalanceUnknown) Record(CityEventType.PositiveBalance, now, 0, "Недельный баланс вышел в плюс" +
                        "\n+" + (s.Balance / 100m).ToString("N2", new System.Globalization.CultureInfo("ru-RU")) + " ₡ за неделю");
                }
                startBalanceUnknown = false;
                if (peak == 0 && people > 0)
                {
                    settled = now;
                    Record(CityEventType.Settled, now, 1, "Появились первые жители");
                }
                if (!jobs && s.Values[5] > 0) Record(CityEventType.FirstJobs, now, 0, "Появились рабочие места");
                homes |= s.Homes > 0;
                jobs |= s.Values[5] > 0;
                int step = people < 1000 ? 100 : 1000;
                if (people / step > peak / step) Record(CityEventType.PopulationReached, now, 1, "Население достигло " + (people / step * step), people / step * step);
                peak = Math.Max(peak, people);
                if (people >= 50 && !lowMood && s.Values[1] < 45)
                {
                    lowMood = true;
                    Record(CityEventType.LowHappiness, now, 2, "Счастье ниже 45% · " + s.Values[1] + "%", s.Values[1]);
                }
                if (s.Values[1] >= 50) lowMood = false;
                for (int i = 0; i < 3; i++)
                {
                    bool shortfall = s.Used[i] > s.Capacity[i];
                    bool outage = shortfall && s.Capacity[i] == 0;
                    int state = outage ? 2 : shortfall ? 1 : 0;
                    int old = (deficits >> (2 * i)) & 3;
                    if (!shortfall) shortageSince[i] = DateTime.MinValue;
                    else if (shortageSince[i] == DateTime.MinValue) shortageSince[i] = now;
                    if (old == state) continue;
                    deficits = (deficits & ~(3 << (2 * i))) | (state << (2 * i));
                    Record(outage ? CityEventType.Outage : shortfall ? CityEventType.Shortage : CityEventType.Restored,
                        now, outage ? 3 : shortfall ? 2 : 0, Overview.Networks[i] +
                        (outage ? " · нулевая мощность" : shortfall ? " · дефицит" : " · дефицита нет"), Math.Max(0, s.Used[i] - s.Capacity[i]), i);
                }

                if (!village && !s.BeforeVillage)
                {
                    village = true;
                    Record(CityEventType.Village, now, 4, "Становление поселения · Деревушка\n" +
                        (founded == DateTime.MinValue ? "Наблюдения с " + start.ToString("dd.MM.yyyy") :
                        "Основано " + founded.ToString("dd.MM.yyyy")) +
                        "\nЖителей " + people + " · рабочих мест " + s.Values[5] +
                        "\nБезработица " + s.Values[3] + "% · счастье " + s.Values[1] + "%", people);
                }
                last = now;
                population = people;
                s.Start = start;
                s.Settled = settled;
                s.Society = peak > 0;
                if (s.Society) history.Update(s);
                s.Founded = founded;
                s.Jobs = s.Values[5] > 0;
                s.ShortageSince = (DateTime[])shortageSince.Clone();
                if (published.Length != log.Count) published = log.ToArray();
                s.Events = published;
                if ((!first || NewCity) && changes.Count > 0) s.Changes = changes.ToArray();
            }
        }

        internal byte[] Save()
        {
            lock (log)
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                w.Write(3);
                w.Write(start.Ticks); w.Write(founded.Ticks); w.Write(last.Ticks);
                w.Write(peak); w.Write(monthStart); w.Write(population); w.Write(deficits);
                w.Write(homes); w.Write(jobs); w.Write(village); w.Write(lowMood);
                w.Write(log.Count);
                foreach (var e in log) { w.Write(e.Date.Ticks); w.Write(e.Kind); w.Write(e.Text); }
                w.Write(positiveSeen);
                foreach (var date in shortageSince) w.Write(date.Ticks);
                w.Write(settled.Ticks);
                history.Save(w);
                return stream.ToArray();
            }
        }

        internal void Load(byte[] bytes)
        {
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                int version = r.ReadInt32();
                if (version < 1 || version > 3) throw new InvalidDataException();
                start = new DateTime(r.ReadInt64()); founded = new DateTime(r.ReadInt64()); last = new DateTime(r.ReadInt64());
                peak = r.ReadInt32(); monthStart = r.ReadInt32(); population = r.ReadInt32(); deficits = r.ReadInt32();
                homes = r.ReadBoolean(); jobs = r.ReadBoolean(); village = r.ReadBoolean(); lowMood = r.ReadBoolean();
                int n = r.ReadInt32();
                if (n < 0 || n > bytes.Length / 13) throw new InvalidDataException();
                for (int i = 0; i < n; i++)
                {
                    DateTime day = new DateTime(r.ReadInt64());
                    int kind = r.ReadInt32();
                    if (kind < 0 || kind > 4) throw new InvalidDataException();
                    Add(day, kind, r.ReadString());
                }
                if (version >= 2)
                {
                    positiveSeen = r.ReadBoolean();
                    for (int i = 0; i < shortageSince.Length; i++)
                        shortageSince[i] = new DateTime(r.ReadInt64());
                }
                else startBalanceUnknown = true;
                if (version == 3)
                {
                    settled = new DateTime(r.ReadInt64());
                    history.Load(r);
                }
                else
                {
                    // До версии 3 датой основания считали заселение.
                    settled = founded;
                    founded = DateTime.MinValue;
                    for (int i = 0; i < log.Count; i++)
                        if (log[i].Text == "Основание · появились первые жители")
                            log[i] = new Entry(log[i].Date, 1, "Появились первые жители");
                }
            }
        }
    }
}
