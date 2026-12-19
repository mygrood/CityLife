using System;
using UnityEngine;

namespace CityLife.UI
{
    public sealed partial class CityPanel
    {
        private static readonly string[] Ages = { "Дети", "Подростки", "Молодёжь", "Взрослые", "Пожилые" };
        private static readonly string[] Levels = { "Без образования", "Начальное", "Среднее", "Высшее" };

        private int Residents(Overview.Sample s)
        {
            int y = Top;
            if (s.Settled != DateTime.MinValue) Pair("Первое заселение", s.Settled.ToString("dd.MM.yyyy"), ref y, Style.Accent);
            if (s.Values[0] == 0)
            {
                Row("В городе пока никто не живёт", 18, y, 404, Style.Muted);
                return y + 25;
            }
            Pair("Население", s.Values[0].ToString("N0", ru), ref y, Style.Text);
            if (s.Values[0] == 1) return y;
            Pair("Домохозяйства", s.Families.ToString("N0", ru), ref y, Style.Text);
            long total = 0;
            foreach (uint n in s.Ages) total += n;
            Header("ВОЗРАСТ", ref y);
            if (total > 0)
            {
                if (total != s.Values[0])
                {
                    Row("Доли по жителям с учтённым возрастом", 18, y, 404, Style.Muted, false, 0.82f);
                    y += 23;
                }
                DrawAges(s, y, total);
                for (int i = 0; i < Ages.Length; i++)
                {
                    float share = (float)s.Ages[i] / total;
                    Color32 tint = Style.AgeColors[i];
                    Row(Ages[i], 170, y, 117, tint, false, 0.86f);
                    Row(s.Ages[i].ToString("N0", ru), 286, y, 71, Style.Text, true, 0.86f);
                    Row(share.ToString("P1", ru), 357, y, 65, tint, true, 0.8f);
                    Rect(170, y + 20, 252, 5, Style.Line);
                    Rect(170, y + 20, Mathf.RoundToInt(252 * share), 5, tint);
                    y += 34;
                }
            }
            else
            {
                Row("Нет данных по возрасту", 18, y, 404, Style.Muted);
                y += 26;
            }
            Header("ЗАНЯТОСТЬ", ref y);
            Pair("Рабочие места", s.Values[5].ToString("N0", ru), ref y, s.Jobs ? Style.Text : Style.Accent);
            if (s.Jobs)
            {
                Pair("Занятые места", s.Values[4].ToString("N0", ru), ref y, Style.Text);
                Pair("Свободные места", Math.Max(0, s.Values[5] - s.Values[4]).ToString("N0", ru), ref y, Style.Text);
            }
            Pair("Безработные", s.Unemployed.ToString("N0", ru), ref y, Style.Text);
            Row("Всего", 182, y + 16, 100, Style.Muted, true, 0.8f);
            Row("Без работы", 290, y + 16, 132, Style.Muted, true, 0.8f);
            Header("ОБРАЗОВАНИЕ", ref y);
            for (int i = 0; i < Levels.Length; i++)
            {
                Row(Levels[i], 18, y, 160, Style.Text);
                Row(s.Education[i].ToString("N0", ru), 182, y, 100, Style.Text, true);
                Row(s.Jobless[i].ToString("N0", ru), 290, y, 132, Style.Muted, true);
                y += 23;
            }
            Header("БЛАГОПОЛУЧИЕ", ref y);
            Pair("Счастье", s.Values[1] + " %", ref y, Style.Text);
            Pair("Здоровье", s.Values[2] + " %", ref y, Style.Text);
            return y;
        }

    }
}
