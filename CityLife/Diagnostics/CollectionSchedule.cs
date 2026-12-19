namespace CityLife.Diagnostics
{
    internal static class CollectionSchedule
    {
        internal static int District(uint frame) { return (frame & 1) == 0 ? -1 : (int)(frame & 255) >> 1; }
        internal static bool Weekly(uint frame) { return (frame & 4095) >= 3840; }
        internal static int Tick(int index) { return ((index + 1) * 4096 + 76) / 77 - 1; }

        // В один кадр может попасть сразу несколько разных задач.
        internal static readonly int[][] Statistics = Build();

        private static int[][] Build()
        {
            int[][] slots = new int[4096][];
            for (int i = 0; i < slots.Length; i++) slots[i] = new int[0];
            for (int i = 0; i < 4096; i += 256)
            {
                Append(slots, i + 0, 54);
                Append(slots, i + 1, 1, 2, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 18, 19, 20, 25, 26, 28, 29, 30, 31, 32, 33, 39, 40, 42, 44, 45, 46, 48, 56, 57, 60, 76);
                Append(slots, i + 127, 64, 65, 66, 67, 68, 69, 70);
                Append(slots, i + 255, 3, 22, 21);
            }
            Append(slots, 0, 17);
            Append(slots, 3841, 34, 37, 38, 71, 72, 73, 74, 75);
            foreach (int id in new int[] { 0, 15, 16, 23, 24, 27, 35, 36, 41, 43, 47, 49, 50, 51, 52, 53, 55, 58, 59, 61, 62, 63 })
                Append(slots, Tick(id), id);
            return slots;
        }

        private static void Append(int[][] slots, int phase, params int[] ids)
        {
            int start = slots[phase].Length;
            System.Array.Resize(ref slots[phase], start + ids.Length);
            ids.CopyTo(slots[phase], start);
        }
    }
}
