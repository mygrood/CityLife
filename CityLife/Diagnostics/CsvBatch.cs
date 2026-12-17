using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace CityLife.Diagnostics
{
    internal sealed class CsvBatch
    {
        internal sealed class Record
        {
            internal string Table, Columns;
            internal object[] Values;
            internal int Size;
        }

        internal readonly List<Record> Rows = new List<Record>();
        internal readonly uint Frame;
        internal readonly DateTime GameTime, Captured = DateTime.Now;
        internal readonly string Type;
        internal readonly long Start = Stopwatch.GetTimestamp();
        internal int Bytes = 192, Errors;
        internal long Sequence;
        internal bool HasEvent;
        internal double ReadMs;

        internal CsvBatch(uint frame, DateTime time, string type)
        {
            Frame = frame;
            GameTime = time;
            Type = type;
        }

        internal void Row(string table, string columns, params object[] values)
        {
            int size = 96 + values.Length * 40;
            foreach (var v in values) if (v is string) size += ((string)v).Length * 2;
            Rows.Add(new Record { Table = table, Columns = columns, Values = values, Size = size });
            Bytes += size;
            if (table == "events" || table == "milestones") HasEvent = true;
        }

        internal void Changed(object[][] cache, int index, string table, string columns, params object[] values)
        {
            object[] old = cache[index];
            int i = 0;
            if (old != null) while (i < values.Length && Equals(old[i], values[i])) i++;
            if (i == values.Length) return;
            cache[index] = values;
            Row(table, columns, values);
            if (old != null) Event(table + ".changed", values[0].ToString());
        }

        internal void Event(string name, string detail) { Row("events", "event,detail", name, detail); }

        internal void Try(string source, Action action)
        {
            long start = Stopwatch.GetTimestamp();
            try { action(); }
            catch (Exception ex) { Error(source, ex); }
            if (Type != "Changed" && !source.StartsWith("Budget.", StringComparison.Ordinal))
                Timing(source, Stopwatch.GetTimestamp() - start, 1);
        }

        internal void Timing(string source, long ticks, int calls)
        {
            Row("collectors", "source,elapsed_ms,calls", source, Math.Round(ticks * 1000.0 / Stopwatch.Frequency, 4), calls);
        }

        internal void Error(string source, Exception ex)
        {
            if (++Errors <= 5) Event("error." + source, ex.ToString());
        }
    }
}
