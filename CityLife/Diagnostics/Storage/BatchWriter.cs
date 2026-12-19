using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace CityLife.Diagnostics
{
    internal sealed class BatchWriter
    {
        private readonly SessionDirectory info;
        private readonly SessionSummary summary;
        private readonly Queue<CsvBatch> queue = new Queue<CsvBatch>();
        private readonly Dictionary<string,CsvTable> tables = new Dictionary<string,CsvTable>();
        private readonly Thread worker;
        private readonly string root;
        private StreamWriter events;
        private long sequence;
        private int bytes, dropped, errors, pendingLoss;
        private uint lossStart, lossEnd;
        private DateTime lastObserved;
        private bool closing;
        private string failure;
        private volatile bool stopped;
        private readonly Stopwatch flushTimer = Stopwatch.StartNew();
        private readonly Stopwatch summaryTimer = Stopwatch.StartNew();

        internal BatchWriter(SessionDirectory info, string root)
        {
            this.info = info;
            this.root = root;
            summary = new SessionSummary(info);
            worker = new Thread(Run) { IsBackground = true, Name = "CityLife CSV" };
            worker.Start();
        }

        internal string Failure() { return Interlocked.Exchange(ref failure, null); }

        // Сначала жертвуем выборкой, затем дублирующими рядами.
        private static void Thin(CsvBatch b, bool secondary)
        {
            int removed = b.Rows.RemoveAll(delegate(CsvBatch.Record row)
            {
                return secondary ? row.Table == "statistics" || row.Table == "breakdown" :
                    row.Table == "residents_sample";
            });
            if (removed == 0) return;
            b.Bytes = 192;
            foreach (var row in b.Rows) b.Bytes += row.Size;
            b.Row("gaps", "from_frame,to_frame,reason,count", b.Frame, b.Frame,
                secondary ? "statistics_rows" : "sample_rows", removed);
        }

        internal void Send(CsvBatch b)
        {
            if (b.Rows.Count == 0 || stopped) return;
            b.ReadMs = Elapsed(b.Start);
            lock (queue)
            {
                if (closing || stopped) return;
                b.Sequence = ++sequence;
                if (queue.Count >= 96 || bytes + b.Bytes > 6144 * 1024) Thin(b, false);
                if (queue.Count >= 112 || bytes + b.Bytes > 7168 * 1024) Thin(b, true);
                bool priority = b.Type != "Periodic" || b.Errors != 0 || b.HasEvent;
                if (queue.Count >= (priority ? 128 : 120) || bytes + b.Bytes > (priority ? 8192 : 7680) * 1024)
                {
                    if (pendingLoss++ == 0) lossStart = b.Frame;
                    lossEnd = b.Frame;
                    lastObserved = b.GameTime;
                    Interlocked.Increment(ref dropped);
                    return;
                }
                if (pendingLoss != 0)
                {
                    b.Row("gaps", "from_frame,to_frame,reason,count", lossStart, lossEnd, "queue", pendingLoss);
                    pendingLoss = 0;
                }
                bytes += b.Bytes;
                queue.Enqueue(b);
                Monitor.Pulse(queue);
            }
        }

        internal bool Close()
        {
            lock (queue) { closing = true; Monitor.Pulse(queue); }
            return worker.Join(2000);
        }

        private static double Elapsed(long ticks)
        {
            return (Stopwatch.GetTimestamp() - ticks) * 1000.0 / Stopwatch.Frequency;
        }

        private CsvTable Table(string name, string fields)
        {
            CsvTable table;
            if (!tables.TryGetValue(name, out table))
            {
                table = new CsvTable(info.Folder, name, fields);
                tables.Add(name, table);
            }
            return table;
        }

        private void Write(CsvBatch b)
        {
            var inv = CultureInfo.InvariantCulture;
            long begin = Stopwatch.GetTimestamp();
            string prefix = string.Format(inv, "{0},{1},{2:s},{3:yyyy-MM-ddTHH:mm:ss.fffzzz},{4},{5},{6}",
                b.Sequence, b.Frame, b.GameTime, b.Captured, b.Type, b.Frame >> 8, b.Frame >> 12);
            errors += b.Errors;
            foreach (var r in b.Rows)
            {
                if (r.Table == "gaps") errors++;
                if (r.Table == "events" || r.Table == "milestones" || r.Table == "gaps")
                    events.WriteLine("{0:o} {1} frame={2} {3} {4}", b.Captured,
                        b.Errors > 0 ? "[ERROR]" : r.Table == "gaps" ? "[WARN]" : "[INFO]",
                        b.Frame, r.Values[0], Convert.ToString(r.Values[1]).Replace("\r","").Replace("\n","\\n"));
                Table(r.Table, r.Columns).Write(prefix, r.Columns, r.Values);
            }
            summary.Accept(b);
            const string perf = "read_ms,queue_ms,write_ms,rows,errors";
            Table("performance", perf).Write(prefix, perf, new object[] {
                Math.Round(b.ReadMs, 3), Math.Round((begin - b.Start) * 1000.0 / Stopwatch.Frequency - b.ReadMs, 3),
                Math.Round(Elapsed(begin), 3), b.Rows.Count, b.Errors });
        }

        private void Flush()
        {
            foreach (var t in tables.Values) t.Flush();
            events.Flush();
            flushTimer.Reset();
            flushTimer.Start();
        }

        private void Run()
        {
            FileStream active = null;
            try
            {
                info.Open(root);
                active = new FileStream(Path.Combine(info.Folder, ".active"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
                events = new StreamWriter(Path.Combine(info.Folder, "events.log"), false, SessionDirectory.Utf8);
                events.WriteLine("{0:o} [INFO] session.open {1}", info.Started, info.Id);
                summary.Save("open", 0, 0);
                bool dirty = true;
                while (true)
                {
                    CsvBatch b = null;
                    lock (queue)
                    {
                        if (!closing && queue.Count == 0) Monitor.Wait(queue, 500);
                        if (queue.Count > 0)
                        {
                            b = queue.Dequeue();
                            bytes -= b.Bytes;
                        }
                        else if (closing) break;
                    }
                    if (b != null) { Write(b); dirty = true; }
                    bool immediate = b != null && (b.Type == "Event" || b.Type == "Initial" || b.Errors > 0);
                    if (immediate || flushTimer.ElapsedMilliseconds >= 1000) Flush();
                    if (dirty && (immediate || summaryTimer.ElapsedMilliseconds >= 5000))
                    {
                        Flush();
                        summary.Save("open", dropped, errors);
                        summaryTimer.Reset();
                        summaryTimer.Start();
                        dirty = false;
                    }
                }
                if (pendingLoss > 0)
                {
                    var gap = new CsvBatch(lossEnd, lastObserved, "Final");
                    gap.Sequence = ++sequence;
                    gap.Row("gaps", "from_frame,to_frame,reason,count", lossStart, lossEnd, "queue", pendingLoss);
                    Write(gap);
                }
                events.WriteLine("{0:o} [INFO] session.end dropped={1} errors={2}", DateTime.Now, dropped, errors);
                Flush();
                summary.Save(errors == 0 && dropped == 0 ? "closed" : "partial", dropped, errors);
            }
            catch (Exception ex)
            {
                failure = ex.ToString();
                if (events != null)
                {
                    try { events.WriteLine("[ERROR] " + ex); summary.Save("partial", dropped, ++errors); }
                    catch (Exception) { /* Диск может быть уже недоступен. */ }
                }
            }
            finally
            {
                stopped = true;
                foreach (var t in tables.Values) Dispose(t);
                Dispose(events);
                Dispose(active);
            }
        }

        private void Dispose(IDisposable file)
        {
            if (file == null) return;
            try { file.Dispose(); }
            catch (Exception ex) { failure = ex.ToString(); }
        }
    }
}
