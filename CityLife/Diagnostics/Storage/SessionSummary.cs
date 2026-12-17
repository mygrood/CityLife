using System;
using System.Text;
using System.Globalization;

namespace CityLife.Diagnostics
{
    internal sealed class SessionSummary
    {
        private readonly SessionDirectory session;
        private CsvBatch first, last;
        private long? happiness, jobless;
        private string goal;
        private long? population, initialPopulation, cash, initialCash, minimum, delta, peakUnemployment;
        private int snapshots, milestones;
        private readonly StringBuilder history = new StringBuilder();
        private readonly string[] shortage = new string[3], lastSeen = new string[3];
        private readonly string[] labels = { "Электричество", "Вода", "Канализация" };
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        internal SessionSummary(SessionDirectory info) { session = info; }

        internal void Accept(CsvBatch b)
        {
            if (first == null) first = b;
            last = b;
            string date = b.GameTime.ToString("dd.MM.yyyy HH:mm", Invariant);
            foreach (var row in b.Rows)
            {
                object[] v = row.Values;
                switch (row.Table)
                {
                    case "population":
                        if ((int)v[0] != 0) break;
                        snapshots++;
                        population = Convert.ToInt64(v[1]);
                        if (!initialPopulation.HasValue) initialPopulation = population;
                        break;
                    case "economy":
                    case "balance_changes":
                        cash = Convert.ToInt64(v[row.Table == "economy" ? 0 : 1]);
                        if (!initialCash.HasValue) initialCash = cash;
                        if (!minimum.HasValue || cash < minimum) minimum = cash;
                        if (row.Table == "economy") delta = Convert.ToInt64(v[1]);
                        break;
                    case "quality":
                        if ((int)v[0] == 0) happiness = Convert.ToInt64(v[6]);
                        break;
                    case "employment":
                        if ((int)v[0] == 0) jobless = Convert.ToInt64(v[3]);
                        if ((int)v[0] == 0)
                            peakUnemployment = Math.Max(peakUnemployment ?? 0, Convert.ToInt64(v[3]));
                        break;
                    case "services":
                        if ((int)v[0] != 0) break;
                        Check(0, date, v[1], v[2]);
                        Check(1, date, v[5], v[6]);
                        Check(2, date, v[7], v[8]);
                        break;
                    case "milestones":
                        if ((string)v[0] == "next_goal") goal = Convert.ToString(v[1]);
                        if (b.Type == "Event")
                        {
                            milestones++;
                            history.AppendLine("- " + date + " · Открытие " + v[1]);
                        }
                        break;
                    case "gaps": history.AppendLine("- " + date + " · Пропуск " + v[0] + " — " + v[1]); break;
                    case "events":
                        string name = (string)v[0];
                        if (name.StartsWith("first."))
                            history.AppendLine("- " + date + " · " + (name == "first.home" ? "Первый жилой дом" :
                                name == "first.jobs" ? "Первые рабочие места" : "Первые жители"));
                        break;
                }
            }
        }

        private void Check(int i, string date, object capacity, object usage)
        {
            if (Convert.ToInt64(usage) > Convert.ToInt64(capacity))
            {
                if (shortage[i] == null) shortage[i] = date;
                lastSeen[i] = date;
            }
            else if (shortage[i] != null)
            {
                history.AppendLine("- " + labels[i] + " · дефицит в замерах " + shortage[i] + " — " + lastSeen[i]);
                shortage[i] = null;
            }
        }

        private static string Money(long? value)
        {
            return value.HasValue ? (value.Value / 100m).ToString("0.00", Invariant) : "—";
        }

        private static string Date(CsvBatch b)
        {
            return b == null ? null : b.GameTime.ToString("s", Invariant);
        }

        internal void Save(string status, int dropped, int errors)
        {
            var md = new StringBuilder();
            md.AppendLine("# " + SessionDirectory.Safe(session.City)).AppendLine();
            if (first == null) md.AppendLine("Жду первый замер.");
            else md.AppendLine(first.GameTime.ToString("dd.MM.yyyy HH:mm", Invariant) + " — " +
                last.GameTime.ToString("dd.MM.yyyy HH:mm", Invariant) + " · " +
                (status == "closed" ? "завершено" : status == "partial" ? "есть пропуски" : "идёт сбор")).AppendLine();
            if (!string.IsNullOrEmpty(goal)) md.AppendLine("Следующая цель на момент загрузки — " + goal).AppendLine();
            if (session.PossibleRollback) md.AppendLine("Возможно, загружен более ранний сейв.").AppendLine();
            md.AppendLine("| Показатель | Значение |\n|---|---:|");
            md.AppendLine("| Население | " + initialPopulation + " → " + population + " |");
            md.AppendLine("| Изменение | " + (snapshots > 1 ? (population - initialPopulation).ToString() : "—") + " |");
            md.AppendLine("| Казна | " + Money(initialCash) + " → " + Money(cash) + " |");
            md.AppendLine("| Минимум в замерах | " + Money(minimum) + " |");
            md.AppendLine("| Недельный баланс | " + Money(delta) + " |");
            md.AppendLine("| Счастье города | " + happiness + " |");
            md.AppendLine("| Безработица, % | " + jobless + " |");
            md.AppendLine("| Пик безработицы, % | " + peakUnemployment + " |");
            md.AppendLine("| Замеров населения | " + snapshots + " |");
            md.AppendLine("| Уведомлений об открытиях | " + milestones + " |");
            md.AppendLine("| Потерянных пачек / ошибок | " + dropped + " / " + errors + " |").AppendLine();
            md.Append(history);
            for (int i = 0; i < 3; i++)
                if (shortage[i] != null) md.AppendLine("- " + labels[i] + " · дефицит с " + shortage[i] + " по последний замер " + lastSeen[i]);
            session.Replace("summary.md", md.ToString());
            Func<string,string> q = SessionDirectory.Quote;
            string[] json = {
                "\"schema_version\": 3", "\"session_id\": " + q(session.Id),
                "\"game_instance_id\": " + q(session.Instance), "\"city_name\": " + q(session.City),
                "\"map_name\": " + q(session.Map), "\"mode\": " + q(session.Mode),
                "\"starting_date\": " + q(session.GameStart),
                "\"started_at\": " + q(session.Started.ToString("o", Invariant)),
                "\"ended_at\": " + (status == "open" ? "null" : q(DateTime.Now.ToString("o", Invariant))),
                "\"first_frame\": " + (first == null ? "null" : first.Frame.ToString(Invariant)),
                "\"last_frame\": " + (last == null ? "null" : last.Frame.ToString(Invariant)),
                "\"game_from\": " + q(Date(first)), "\"game_to\": " + q(Date(last)),
                "\"mod_build\": " + q(typeof(SessionSummary).Assembly.ManifestModule.ModuleVersionId.ToString()),
                "\"game_build\": " + q(session.GameBuild), "\"profile\": \"research\"",
                "\"status\": " + q(status), "\"possible_rollback\": " + (session.PossibleRollback ? "true" : "false"),
                "\"dropped_batches\": " + dropped, "\"errors\": " + errors,
                "\"last_written_sequence\": " + (last == null ? 0 : last.Sequence)
            };
            session.Replace("session.json", "{\n  " + string.Join(",\n  ", json) + "\n}\n");
        }
    }
}
