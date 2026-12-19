using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CityLife.UI
{
    public sealed partial class CityPanel
    {
        private static readonly string[] Names = { "Население", "Счастье", "Здоровье жителей",
            "Безработица", "Работники", "Рабочие места" };
        private readonly UILabel[] lines = new UILabel[64];
        private readonly UITextureSprite[] bars = new UITextureSprite[192];
        private readonly UIButton[] tabs = new UIButton[4];
        private UIButton back, forward, filter, close;
        private const int Rail = 196;

        // Сетка исходного окна 440. Шрифт и отступы остаются прежними.
        private int Column(int x)
        {
            return Rail + 18 + Mathf.RoundToInt((x - 18) * (width - Rail - 36) / 404f);
        }

        private void LayoutWindow()
        {
            close.relativePosition = new Vector3(width - 48, 6);
            filter.width = width - Rail - 238;
            for (int i = 0; i < grip.Length; i++)
                Paint(grip[i], (int)width - 19 + 4 * i, (int)height - 7 - 4 * i, 13 - 4 * i, 1, Style.Muted);
        }
        private int line, bar, tab, scroll, limit, kind, month = -1;
        private readonly System.Globalization.CultureInfo ru = new System.Globalization.CultureInfo("ru-RU");

        private UIButton Button(string text, int x, int y, int w, Action click)
        {
            var b = AddUIComponent<UIButton>();
            b.size = new Vector2(w, 30);
            b.relativePosition = new Vector3(x, y);
            b.textScale = 0.9f;
            b.text = text;
            b.textColor = b.focusedTextColor = Style.Text;
            b.hoveredTextColor = Style.Accent;
            b.pressedTextColor = Style.Accent;
            b.eventClicked += (sender, args) => { args.Use(); click(); };
            return b;
        }

        private static UITextureSprite Block(UIComponent parent)
        {
            var sprite = parent.AddUIComponent<UITextureSprite>();
            sprite.autoSize = false;
            sprite.texture = Texture2D.whiteTexture;
            sprite.minimumSize = Vector2.zero;
            sprite.isInteractive = false;
            return sprite;
        }

        private void Paint(UITextureSprite sprite, int x, int y, int w, int h, Color32 color)
        {
            sprite.size = new Vector2(w, h);
            sprite.relativePosition = new Vector3(x, y);
            if (sprite.texture != cityIcon || cityIcon == null)
                sprite.texture = Solid(color);
            sprite.color = Color.white;
            sprite.isVisible = true;
        }

        private void RefreshPage()
        {
            scroll = 0;
            shown = null;
        }

        private void CreateOverview()
        {
            for (int i = 0; i < bars.Length; i++) bars[i] = Block(this);
            foreach (var b in bars) b.isVisible = false;
            chart = Block(this);
            chart.isVisible = false;
            for (int i = 0; i < lines.Length; i++)
            {
                var label = lines[i] = AddUIComponent<UILabel>();
                label.isInteractive = false;
                label.autoSize = false;
                label.wordWrap = false;
                label.isVisible = false;
            }
            for (int i = 0; i < metricHints.Length; i++)
            {
                var hint = metricHints[i] = AddUIComponent<UIPanel>();
                hint.isInteractive = true;
                hint.isVisible = false;
            }
            close = Button("×", 392, 6, 36, () => isVisible = false);
            string[] titles = { "Обзор", "Общество", "Инфраструктура", "История" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = Button(titles[i], 40, 62, Rail - 44, () => { tab = index; RefreshPage(); });
                tabs[i].textHorizontalAlignment = UIHorizontalAlignment.Left;
                tabs[i].isVisible = false;
            }
            back = Button("<", Rail + 12, 94, 32, () => ChangeMonth(-1));
            forward = Button(">", Rail + 190, 94, 32, () => ChangeMonth(1));
            filter = Button("Все события", Rail + 224, 94, 202, () => { kind = (kind + 1) % 6; RefreshPage(); });
            back.isVisible = forward.isVisible = filter.isVisible = false;
            Text("CityLife", 18, 12, 300, Style.Accent);
        }

        private void Text(string value, int x, int y, int w, Color32 tint, bool right = false, float scale = 0.92f)
        {
            var label = lines[line++];
            label.size = new Vector2(w, 22);
            label.relativePosition = new Vector3(x, y);
            label.textScale = scale;
            label.textColor = tint;
            label.textAlignment = right ? UIHorizontalAlignment.Right : UIHorizontalAlignment.Left;
            label.text = value;
            label.isVisible = true;
        }

        private int Top { get { return tab == 3 ? 133 : 100; } }
        private void Row(string value, int x, int y, int w, Color32 tint, bool right = false, float scale = 0.92f)
        {
            y -= scroll;
            if (y >= Top && y <= height - 40)
                Text(value, Column(x), y, Column(x + w) - Column(x), tint, right, scale);
        }

        private void Rect(int x, int y, int w, int h, Color32 color)
        {
            y -= scroll;
            int bottom = Math.Min(y + h, (int)height - 20);
            y = Math.Max(Top, y);
            if (w > 0 && bottom > y) Paint(bars[bar++], Column(x), y, Column(x + w) - Column(x), bottom - y, color);
        }

        protected override void OnMouseWheel(UIMouseEventParameter args)
        {
            scroll = Mathf.Clamp(scroll - Math.Sign(args.wheelDelta) * 48, 0, limit);
            shown = null;
            args.Use();
        }

        private string DateLabel(DateTime date)
        {
            return date.Day + " " + ru.DateTimeFormat.MonthGenitiveNames[date.Month - 1] + " " + date.Year;
        }

        private void DrawPage(Overview.Sample s)
        {
            line = bar = 0;
            int visibleMetrics = tab != 0 || !s.Society ? 0 : s.Values[0] <= 1 ? 1 : s.Jobs ? 4 : 3;
            for (int i = visibleMetrics; i < metricHints.Length; i++) metricHints[i].isVisible = false;
            chart.isVisible = false;
            Paint(bars[bar++], 0, 0, (int)width, 49, Style.Banner);
            Paint(bars[bar++], 0, 49, Rail, (int)height - 49, Style.Sidebar);
            Paint(bars[bar++], 0, 49, (int)width, 1, Style.Accent);
            Text(s.City, 18, 14, (int)width - 250, Style.Accent, false, 1.1f);
            Text(DateLabel(s.Date), (int)width - 242, 15, 184, Style.Muted, true);
            int y = 66;
            for (int i = 0; i < tabs.Length; i++)
            {
                var button = tabs[i];
                button.isVisible = i != 1 || s.Society;
                if (!button.isVisible) continue;
                button.relativePosition = new Vector3(40, y);
                Color32 tint = i == tab ? Style.Accent : Style.Muted;
                button.textColor = button.focusedTextColor = tint;
                button.hoveredTextColor = button.pressedTextColor = Style.Text;
                if (i == tab)
                {
                    Paint(bars[bar++], 0, y - 3, Rail, 36, Style.Selection);
                    Paint(bars[bar++], 0, y - 3, 3, 36, Style.Accent);
                }
                DrawSectionIcon(i, y + 8, i == tab ? Style.Accent : Style.Navigation[i]);
                y += 44;
            }
            Text(tabs[tab].text, Rail + 18, 64, 185, Style.Text, false, 1.05f);
            Text(s.Stage, (int)width - 234, 66, 216, Style.Muted, true, 0.85f);
            back.isVisible = forward.isVisible = filter.isVisible = tab == 3;
            int end = tab == 0 ? Summary(s) : tab == 1 ? Residents(s) :
                tab == 2 ? Infrastructure(s) : Timeline(s);
            limit = Math.Max(0, end + 22 - (int)height);
            if (scroll > limit) { scroll = limit; shown = null; }
            if (limit > 0)
            {
                int h = (int)height - Top - 24;
                int thumb = Math.Max(20, h * h / (h + limit));
                Paint(bars[bar++], (int)width - 10, Top + (int)((long)scroll * (h - thumb) / limit), 3, thumb, Style.Muted);
            }
            while (line < lines.Length) lines[line++].isVisible = false;
            while (bar < bars.Length) bars[bar++].isVisible = false;
        }

        private void DrawSectionIcon(int index, int y, Color32 tint)
        {
            // Контуры в локальных координатах 16 × 16.
            var strokes = Style.SectionIcons[index];
            for (int i = 0; i < strokes.Length; i += 4)
                Paint(bars[bar++], 14 + strokes[i], y + strokes[i + 1], strokes[i + 2], strokes[i + 3], tint);
        }

        private void Header(string title, ref int y)
        {
            if (y > Top)
            {
                Rect(18, y + 4, 404, 1, Style.Line);
                y += 16;
            }
            Row(title, 18, y + 2, 300, Style.Accent, false, 0.78f);
            y += 26;
        }

        private void Pair(string name, string value, ref int y, Color32 color)
        {
            Row(name, 18, y, 235, Style.Muted);
            Row(value, 252, y, 170, color, true);
            y += 26;
        }

    }
}
