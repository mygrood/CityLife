using UnityEngine;

namespace CityLife.UI
{
    internal static class Style
    {
        private static Color32 Rgb(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        internal static readonly Color32 Background = Rgb(0x14293D);
        internal static readonly Color32 Sidebar = Rgb(0x0C2036);
        internal static readonly Color32 Banner = Rgb(0x0B1B30);
        internal static readonly Color32 Selection = Rgb(0x214865);
        internal static readonly Color32 Text = Rgb(0xECE9E2);
        internal static readonly Color32 Muted = Rgb(0xB3C9DC);
        internal static readonly Color32 Accent = Rgb(0xF0C575);
        internal static readonly Color32 Line = Rgb(0x34536B);
        internal static readonly Color32 Warning = Rgb(0xFF7979);
        internal static readonly Color32[] Events = {
            Rgb(0x65D6A0), Rgb(0x75BBFF), Rgb(0xFFB454), Warning, Rgb(0xC4A1FF)
        };
        internal static readonly Color32 Surface = Rgb(0x0E2235);
        internal static readonly Color32 Growth = Rgb(0x60E0CA);
        internal static readonly Color32 Fill = Rgb(0x20515A);
        internal static readonly Color32[] AgeColors = {
            Rgb(0x59E3BA), Rgb(0xFFC865), Rgb(0xBD9BFF), Rgb(0x63B9FF), Rgb(0xFF9189)
        };
        internal static readonly Color32[] Networks = { Accent, Rgb(0x62BEFF), Growth };
        internal static readonly Color32[] Navigation = { Growth, Events[1], Accent, Events[4] };
        internal static readonly int[][] SectionIcons = {
            new[] { 1,1,14,1, 1,14,14,1, 1,2,1,12, 14,2,1,12, 2,6,12,1, 6,7,1,7 },
            new[] { 5,1,6,1, 5,6,6,1, 5,2,1,4, 10,2,1,4, 3,9,10,1, 2,10,1,5, 13,10,1,5 },
            new[] { 6,1,4,4, 7,5,2,3, 2,8,12,1, 2,9,1,3, 13,9,1,3, 1,12,4,3, 11,12,4,3 },
            new[] { 2,1,12,1, 2,14,12,1, 2,2,1,12, 13,2,1,12, 5,5,6,1, 5,8,6,1, 5,11,4,1 }
        };
    }
}
