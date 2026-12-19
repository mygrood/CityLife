using ColossalFramework.UI;
using System;
using UnityEngine;

namespace CityLife.UI
{
    public sealed partial class CityPanel
    {
        private void MetricCard(Overview.Sample s, int i, int x, int y, Color32 tint)
        {
            Rect(x, y, 198, 60, Style.Surface);
            Rect(x, y, 3, 60, tint);
            Row(Names[i], x + 10, y + 7, 184, Style.Muted, false, 0.83f);
            Row(s.Values[i].ToString("N0", ru) + (i == 0 ? "" : " %"),
                x + 10, y + 30, 105, tint, false, 1.08f);
            var area = metricHints[i];
            if (s.Previous == null || (i != 0 && s.Previous[0] == 0))
            {
                area.isVisible = false;
                return;
            }
            int previous = s.Previous[i], now = s.Values[i];
            int delta = now - previous;
            Color32 color = delta == 0 ? Style.Muted :
                (delta > 0) != (i == 3) ? Style.Growth : Style.Warning;
            string change = Math.Abs(delta).ToString("N0", ru);
            int right = Column(x + 190);
            int top = y + 25 - scroll;
            if (top >= Top && top <= height - 40)
            {
                Text(change, right - 72, top, 72, color, true, 0.82f);
                DrawChangeArrow(right - change.Length * 9 - 15, top + 2, delta, color);
            }
            Row("за неделю", x + 98, y + 41, 92, Style.Muted, true, 0.69f);

            int start = Math.Max(Top, y - scroll);
            int end = Math.Min((int)height - 20, y + 60 - scroll);
            if (end <= start) { area.isVisible = false; return; }
            string unit = i == 0 ? " чел." : "%";
            area.tooltip = Names[i] + " за неделю\nС " + previous.ToString("N0", ru) + unit +
                " до " + now.ToString("N0", ru) + unit;
            area.relativePosition = new Vector3(Column(x), start);
            area.size = new Vector2(Column(x + 198) - Column(x), end - start);
            area.isVisible = true;
        }

        private readonly UIPanel[] metricHints = new UIPanel[4];

        // Рисуем в экранных координатах независимо от набора символов игрового шрифта.
        private void DrawChangeArrow(int x, int y, int delta, Color32 color)
        {
            if (delta == 0)
            {
                Paint(bars[bar++], x, y + 5, 10, 2, color);
                return;
            }
            Paint(bars[bar++], x + 4, y, 2, 12, color);
            for (int step = 1; step <= 4; step++)
            {
                int row = delta > 0 ? y + step : y + 10 - step;
                Paint(bars[bar++], x + 4 - step, row, 2, 2, color);
                Paint(bars[bar++], x + 4 + step, row, 2, 2, color);
            }
        }
        private int Summary(Overview.Sample s)
        {
            int y = Top;
            Pair(s.Founded == DateTime.MinValue ? "Начало наблюдений" : "Дата основания",
                s.Start.ToString("dd.MM.yyyy"), ref y, Style.Accent);
            if (s.Society)
            {
                y += 6;
                MetricCard(s, 0, 18, y, Style.Events[1]);
                if (s.Values[0] > 1)
                {
                    MetricCard(s, 1, 224, y, Style.Accent);
                    y += 68;
                    MetricCard(s, 2, 18, y, Style.Growth);
                    if (s.Jobs) MetricCard(s, 3, 224, y, Style.Events[4]);
                }
                y += 68;
                if (s.Trend.Length >= 2)
                {
                    Header("ДИНАМИКА НАСЕЛЕНИЯ", ref y);
                    int change = s.Trend[s.Trend.Length - 1] - s.Trend[0];
                    Row(change.ToString("+#,0;-#,0;0", ru) + " чел.", 272, y - 24, 150,
                        change > 0 ? Style.Growth : change < 0 ? Style.Warning : Style.Muted, true, 0.82f);
                    DrawTrend(s, y);
                    y += TrendHeight + 8;
                    Pair(s.TrendStart.ToString("dd.MM.yy"), s.Date.ToString("dd.MM.yy"), ref y, Style.Muted);
                }
            }
            for (int i = 0; i < 3; i++)
                if (s.Used[i] > s.Capacity[i])
                    Pair(Overview.Networks[i], "Дефицит мощности", ref y, Style.Warning);
            if (s.Events.Length > 0)
            {
                Header("ПОСЛЕДНЕЕ СОБЫТИЕ", ref y);
                var e = s.Events[s.Events.Length - 1];
                Row(e.Date.ToString("dd.MM"), 18, y, 62, Style.Events[e.Kind]);
                Row(e.Text.Split('\n')[0], 80, y, 342, Style.Text, false, 0.86f);
                y += 24;
            }
            return y;
        }
    }
}
