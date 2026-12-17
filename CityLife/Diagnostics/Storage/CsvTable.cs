using System;
using System.IO;
using System.Text;
using System.Globalization;

namespace CityLife.Diagnostics
{
    internal sealed class CsvTable : IDisposable
    {
        private readonly StreamWriter output;
        private readonly string columns;
        private readonly int width;
        private static readonly char[] Escapes = { '"', ',', '\n', '\r' };

        internal static string Group(string name)
        {
            switch (name)
            {
                case "milestones": return "";
                case "population": case "demographics": case "employment": case "education":
                case "quality": case "subcultures": case "policies": case "policy_effects": return "City";
                case "economy": case "budget": case "budget_settings": case "debt":
                case "taxes": case "balance_changes": case "demand": return "Economy";
                case "services": case "buildings": case "production": case "trade":
                case "traffic": case "resources": case "local": return "Services";
                case "vital_stats": case "tourism": case "goods": return "Weekly";
                case "coverage": case "citizens_summary": case "residents_sample": case "households": return "Residents";
                case "statistics": case "breakdown": return "Statistics";
                default: return "Diagnostics";
            }
        }

        internal CsvTable(string root, string table, string fields)
        {
            string dir = Path.Combine(root, Group(table));
            Directory.CreateDirectory(dir);
            columns = fields;
            width = fields.Split(',').Length;
            output = new StreamWriter(Path.Combine(dir, table + ".csv"), false, SessionDirectory.Utf8, 8192);
            output.WriteLine("sequence,frame,game_time,captured_at,capture_type,cycle_id,week_id," + fields);
        }

        internal void Write(string prefix, string fields, object[] values)
        {
            if (columns != fields || width != values.Length) throw new InvalidDataException(fields);
            var line = new StringBuilder(prefix);
            foreach (object v in values)
            {
                string s = Convert.ToString(v, CultureInfo.InvariantCulture);
                line.Append(',');
                if (s.IndexOfAny(Escapes) >= 0) line.Append('"').Append(s.Replace("\"", "\"\"")).Append('"');
                else line.Append(s);
            }
            output.WriteLine(line.ToString());
        }

        public void Dispose() { output.Dispose(); }
        internal void Flush() { output.Flush(); }
    }
}
