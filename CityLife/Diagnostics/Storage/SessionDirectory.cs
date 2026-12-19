using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CityLife.Diagnostics
{
    internal sealed class SessionDirectory
    {
        internal string City, Instance, Map, Mode, GameBuild, GameStart, LoadedAt;
        internal readonly string Id = Guid.NewGuid().ToString("N");
        internal readonly DateTime Started = DateTime.Now;
        internal string Folder;
        internal bool PossibleRollback;
        internal static readonly Encoding Utf8 = new UTF8Encoding(false);
        private static readonly object DirectoryGate = new object();

        internal static string Safe(string city)
        {
            var name = new StringBuilder();
            foreach (char c in city ?? "")
            {
                if (name.Length >= 48) break;
                name.Append(c < 32 || "<>:\"/\\|?*".IndexOf(c) >= 0 ? '_' : c);
            }
            if (name.Length > 0 && char.IsHighSurrogate(name[name.Length-1])) name.Length--;
            string result = name.ToString().Trim().TrimEnd('.', ' ');
            if (result.Length == 0) result = "Без названия";
            if (Regex.IsMatch(result, @"^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])\s*(\.|$)", RegexOptions.IgnoreCase))
                result = "_" + result;
            return result;
        }

        internal static string Quote(string s)
        {
            if (s == null) return "null";
            var b = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c < 32) b.Append("\\u").Append(((int)c).ToString("x4"));
                else { if (c == '"' || c == '\\') b.Append('\\'); b.Append(c); }
            }
            return b.Append('"').ToString();
        }

        internal void Open(string root)
        {
            lock (DirectoryGate)
            {
                root = Directory.CreateDirectory(root).FullName;
                using (var gate = new FileStream(Path.Combine(root, ".session.lock"), FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None))
                {
                    string city = null;
                    if (!string.IsNullOrEmpty(Instance))
                    {
                        foreach (string dir in Directory.GetDirectories(root))
                        {
                            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) continue;
                            string marker = Path.Combine(dir, ".city");
                            if (File.Exists(marker) && File.ReadAllText(marker) == Instance) { city = dir; break; }
                        }
                    }
                    if (city == null)
                    {
                        string stem = Safe(City) + (string.IsNullOrEmpty(Instance) ? " (без ID)" : "");
                        city = Path.Combine(root, stem);
                        for (int i = 2; Directory.Exists(city) || File.Exists(city); i++)
                            city = Path.Combine(root, stem + " (" + i + ")");
                        Directory.CreateDirectory(city);
                        if (!string.IsNullOrEmpty(Instance)) File.WriteAllText(Path.Combine(city, ".city"), Instance, Utf8);
                    }
                    int last = 0;
                    string previous = null;
                    foreach (string dir in Directory.GetDirectories(city))
                    {
                        int number;
                        if (int.TryParse(Path.GetFileName(dir).Split(' ')[0], out number) && number > last)
                        {
                            last = number;
                            previous = dir;
                        }
                    }
                    Folder = Path.GetFullPath(Path.Combine(city, checked(last + 1).ToString("D3", CultureInfo.InvariantCulture)
                        + " - " + Started.ToString("dd.MM.yyyy HH.mm", CultureInfo.InvariantCulture)));
                    if (!Folder.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                        || Directory.Exists(Folder)) throw new IOException("Invalid session directory");
                    Directory.CreateDirectory(Folder);
                    if (previous != null && (File.GetAttributes(previous) & FileAttributes.ReparsePoint) == 0)
                    {
                        string file = Path.Combine(previous, "session.json");
                        if (File.Exists(file))
                        {
                            var match = Regex.Match(File.ReadAllText(file), "\"game_to\": \"([0-9:T-]+)\"");
                            PossibleRollback = match.Success && string.CompareOrdinal(match.Groups[1].Value, LoadedAt) > 0;
                        }
                    }
                }
            }
        }

        internal void Replace(string name, string content)
        {
            string path = Path.Combine(Folder, name);
            string temp = path + ".tmp";
            File.WriteAllText(temp, content, Utf8);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
