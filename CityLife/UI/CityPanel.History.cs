using System;
using UnityEngine;

namespace CityLife.UI
{
    public sealed partial class CityPanel
    {
        private static readonly string[] Filters = { "Все события", "Развитие", "Демография", "Проблемы", "Кризисы", "История" };

        private static int Month(DateTime date) { return date.Year * 12 + date.Month - 1; }

        private void ChangeMonth(int direction)
        {
            var s = overview.Latest;
            if (s == null || s.Events.Length == 0) return;
            int first = Month(s.Events[0].Date), currentMonth = Month(s.Date);
            if (month == -1) month = direction < 0 ? currentMonth : first;
            else month += direction;
            if (month < first || month > currentMonth) month = -1;
            RefreshPage();
        }

        private int Timeline(Overview.Sample s)
        {
            filter.text = Filters[kind] + "  ›";
            filter.tooltip = "Сменить категорию событий";
            Text(month < 0 ? "Все месяцы" : new DateTime(month / 12, month % 12 + 1, 1).ToString("MMM yyyy", ru),
                Rail + 48, 101, 138, Style.Muted, true, 0.88f);
            int y = Top, group = -1;
            for (int i = s.Events.Length - 1; i >= 0; i--)
            {
                var e = s.Events[i];
                int m = Month(e.Date);
                if ((month >= 0 && m != month) || (kind != 0 && e.Kind + 1 != kind)) continue;
                if (group != m)
                {
                    group = m;
                    Header(e.Date.ToString("MMMM yyyy", ru).ToUpper(ru), ref y);
                }
                Color32 tint = Style.Events[e.Kind];
                if (e.Text.StartsWith("Итоги месяца", StringComparison.Ordinal)) tint = Style.Muted;
                Rect(18, y + 5, 8, 8, tint);
                Row(e.Date.ToString("dd.MM"), 33, y, 52, tint, false, 0.84f);
                foreach (string part in e.Text.Split('\n'))
                {
                    Row(part, 90, y, 332, Style.Text, false, 0.85f);
                    y += 21;
                }
                y += 7;
            }
            if (group < 0) Row("За этот период событий нет", 18, y, 404, Style.Muted);
            return y;
        }
    }
}
