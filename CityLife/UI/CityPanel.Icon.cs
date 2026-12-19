using UnityEngine;

namespace CityLife.UI
{
    public sealed partial class CityPanel
    {
        private Texture2D cityIcon;

        // Координаты в пикселях кнопки, начало снизу слева.
        private static bool Skyline(float x, float y)
        {
            if (x < 2 || x >= 26 || y < 4) return false;
            if (y < 6) return true;
            if (x >= 3 && x < 9) return y < 14 + (x - 3) * 0.5f;
            if (x >= 11 && x < 17) return y < 22 + (x - 11) * 0.5f;
            return x >= 19 && x < 25 && y < 13;
        }

        private void CreateCityIcon()
        {
            const int size = 28;
            cityIcon = new Texture2D(size, size, TextureFormat.RGBA32, false);
            cityIcon.wrapMode = TextureWrapMode.Clamp;
            cityIcon.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int coverage = 0;
                for (int j = 0; j < 4; j++)
                for (int i = 0; i < 4; i++)
                {
                    float u = x + (i + 0.5f) / 4;
                    float v = y + (j + 0.5f) / 4;
                    if (Skyline(u, v) || (u - 22) * (u - 22) + (v - 19) * (v - 19) < 9)
                        coverage++;
                }
                Color pixel = x >= 19 && y >= 16 ? Style.Accent : Style.Text;
                pixel.a = coverage / 16f;
                cityIcon.SetPixel(x, y, pixel);
            }
            cityIcon.Apply(false, true);
            var icon = Block(toggle);
            icon.texture = cityIcon;
            Paint(icon, 7, 4, size, size, Color.white);
        }
    }
}
