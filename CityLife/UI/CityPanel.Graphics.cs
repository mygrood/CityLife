using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CityLife.UI
{
    public sealed partial class CityPanel
    {
        private readonly Dictionary<Color32, Texture2D> solids = new Dictionary<Color32, Texture2D>();
        private UITextureSprite chart;
        private Texture2D plot;
        private Color32[] pixels;
        private Overview.Sample plotted;
        private int plottedTab, plottedOffset;

        // Цвет поверхности хранится в самой текстуре, без тонирования белого спрайта.
        private Texture2D Solid(Color32 tint)
        {
            Texture2D texture;
            if (solids.TryGetValue(tint, out texture)) return texture;
            texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, tint);
            texture.Apply(false, true);
            solids.Add(tint, texture);
            return texture;
        }

        private void ReleaseGraphics()
        {
            foreach (var item in solids.Values) Destroy(item);
            if (plot != null) Destroy(plot);
        }

        private void Plot(Overview.Sample sample, int x, int y, int w, int h, Func<int,int,Color32> pixel)
        {
            int top = Math.Max(Top, y - scroll);
            int bottom = Math.Min((int)height - 20, y - scroll + h);
            if (bottom <= top) return;
            int offset = y - scroll + h - bottom;
            int visible = bottom - top;
            if (plot == null || plot.width != w || plot.height != visible)
            {
                if (plot != null) Destroy(plot);
                plot = new Texture2D(w, visible, TextureFormat.RGBA32, false);
                plot.wrapMode = TextureWrapMode.Clamp;
                pixels = new Color32[w * visible];
                plotted = null;
            }
            if (sample != plotted || tab != plottedTab || offset != plottedOffset)
            {
                for (int row = 0; row < visible; row++)
                    for (int col = 0; col < w; col++)
                        pixels[row * w + col] = pixel(col, row + offset);
                plot.SetPixels32(pixels);
                plot.Apply(false);
                plotted = sample;
                plottedTab = tab;
                plottedOffset = offset;
            }
            chart.texture = plot;
            chart.size = new Vector2(w, visible);
            chart.relativePosition = new Vector3(x, top);
            chart.isVisible = true;
        }

        private void DrawAges(Overview.Sample s, int y, long total)
        {
            const int size = 140;
            int left = (Column(18) + Column(164) - size) / 2;
            Plot(s, left, y + 11, size, size, delegate(int x, int v) {
                double dx = x - 69.5, dy = v - 69.5;
                double radius = Math.Sqrt(dx * dx + dy * dy);
                if (radius > 69 || radius < 46) return new Color32();
                double turn = Math.Atan2(dx, dy) / (2 * Math.PI);
                if (turn < 0) turn++;
                double position = turn * total;
                int group = 0;
                while (group < s.Ages.Length - 1 && position >= s.Ages[group])
                    position -= s.Ages[group++];
                Color32 tint = Style.AgeColors[group];
                tint.a = (byte)(255 * Math.Min(1, Math.Min(69 - radius, radius - 46)));
                return tint;
            });
            int labelY = y + 72 - scroll;
            if (labelY >= Top && labelY <= height - 40)
            {
                Text(total.ToString("N0", ru), left + 24, labelY, 92, Style.Text);
                lines[line - 1].textAlignment = UIHorizontalAlignment.Center;
            }
        }

        private const int TrendHeight = 50;

        private void DrawTrend(Overview.Sample s, int y)
        {
            int w = Column(422) - Column(18);
            int low = s.Trend[0], high = low;
            foreach (int n in s.Trend)
            {
                low = Math.Min(low, n);
                high = Math.Max(high, n);
            }
            // Небольшие колебания не должны занимать всю высоту графика.
            float span = Math.Max(10f, high - low);
            float middle = (high + low) * 0.5f;
            var levels = new float[w];
            for (int x = 0; x < w; x++)
            {
                float t = x * (s.Trend.Length - 1f) / (w - 1);
                int i = Math.Min((int)t, s.Trend.Length - 2);
                float value = Mathf.Lerp(s.Trend[i], s.Trend[i + 1], t - i);
                levels[x] = (TrendHeight - 1) * 0.5f + (TrendHeight - 9) * (value - middle) / span;
            }
            Plot(s, Column(18), y, w, TrendHeight, delegate(int x, int v) {
                float a = levels[x], b = levels[Math.Max(0, x - 1)];
                if (v >= Math.Min(a,b) - 1 && v <= Math.Max(a,b) + 1) return Style.Growth;
                return v < a ? Style.Fill : Style.Surface;
            });
        }
    }
}
