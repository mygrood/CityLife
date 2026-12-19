using System;
using System.IO;
using System.Collections.Generic;

namespace CityLife.UI
{
    internal sealed class PopulationHistory
    {
        private const int Limit = 128;
        private readonly List<Overview.Sample> points = new List<Overview.Sample>();

        internal void Update(Overview.Sample s)
        {
            if ((s.Frame & 255) == 1 && (points.Count == 0 || points[points.Count - 1].Frame != s.Frame))
            {
                if (points.Count == Limit) points.RemoveAt(0);
                points.Add(new Overview.Sample { Frame = s.Frame, Date = s.Date, Values = s.Values });
            }
            s.Trend = new int[points.Count];
            if (points.Count == 0) return;
            s.TrendStart = points[0].Date;
            uint frame = points[points.Count - 1].Frame;
            for (int i = 0; i < points.Count; i++)
            {
                s.Trend[i] = points[i].Values[0];
                if (unchecked(frame - points[i].Frame) == 4096 && unchecked(s.Frame - frame) < 256)
                    s.Previous = points[i].Values;
            }
        }

        internal void Save(BinaryWriter writer)
        {
            writer.Write(points.Count);
            foreach (var p in points)
            {
                writer.Write(p.Frame);
                writer.Write(p.Date.Ticks);
                foreach (int value in p.Values) writer.Write(value);
            }
        }

        internal void Load(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > Limit) throw new InvalidDataException();
            for (int i = 0; i < count; i++)
            {
                var p = new Overview.Sample { Frame = reader.ReadUInt32(),
                    Date = new DateTime(reader.ReadInt64()), Values = new int[6] };
                for (int j = 0; j < p.Values.Length; j++) p.Values[j] = reader.ReadInt32();
                points.Add(p);
            }
        }
    }
}
