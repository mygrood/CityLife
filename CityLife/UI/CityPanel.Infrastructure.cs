using System;
using UnityEngine;

namespace CityLife.UI
{
    public sealed partial class CityPanel
    {
        private string Amount(int index, int value)
        {
            return index == 0 ? (value / 1000m).ToString("0.###", ru) + " МВт" :
                value.ToString("N0", ru) + " м³/нед.";
        }

        private void NetworkRow(string name, string value, ref int y, Color32 tint)
        {
            Row(name, 29, y, 195, Style.Muted, false, 0.86f);
            Row(value, 224, y, 187, tint, true, 0.86f);
            y += 24;
        }

        private int Infrastructure(Overview.Sample s)
        {
            int y = Top;
            for (int i = 0; i < 3; i++)
            {
                int cap = s.Capacity[i], used = s.Used[i];
                int block = 114 + (cap > 0 ? 14 : 0) + (used > cap ? 26 : 0);
                Rect(18, y, 404, block, Style.Surface);
                Rect(18, y, 3, block, used > cap ? Style.Warning : Style.Networks[i]);
                y += 9;
                Row(Overview.Networks[i], 29, y, 155, Style.Networks[i]);
                int affected = s.AffectedBuildings[i];
                Row("Зданий с проблемой " + affected.ToString("N0", ru), 184, y, 227,
                    affected > 0 ? Style.Warning : Style.Muted, true, 0.82f);
                y += 26;
                NetworkRow(i == 2 ? "Стоки" : "Потребление", Amount(i, used), ref y, Style.Text);
                NetworkRow("Мощность", Amount(i, cap), ref y, Style.Text);
                if (cap > 0)
                {
                    float ratio = (float)used / cap;
                    Color32 tint = used >= cap ? Style.Warning : Style.Networks[i];
                    Rect(29, y, 382, 6, Style.Line);
                    Rect(29, y, (int)(382 * Mathf.Clamp01(ratio)), 6, tint);
                    y += 14;
                    NetworkRow(used == 0 ? "Нет потребления" : used < cap ? "Есть резерв" :
                        used == cap ? "Резерв исчерпан" : "Перегрузка",
                        ratio.ToString("P1", ru), ref y, tint);
                }
                else NetworkRow("Состояние", "Нет мощности", ref y, used > 0 ? Style.Warning : Style.Muted);
                if (used > cap)
                    NetworkRow("Дефицит с " + s.ShortageSince[i].ToString("dd.MM.yy"),
                        Amount(i, used - cap), ref y, Style.Warning);
                y += 12;
            }
            return y;
        }
    }
}
