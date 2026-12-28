using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Spielstand
{
    public sealed class Spieltexte
    {
        readonly byte[] d;
        readonly Dictionary<uint, KeyValuePair<int, int>> ort = new Dictionary<uint, KeyValuePair<int, int>>();
        public string Pfad { get; }
        public int Anzahl => ort.Count;

        public bool Deutsch { get; }

        public Spieltexte(string spielordner)
        {
            Pfad = Finden(spielordner);
            if (Pfad == null)
                throw new LeseFehler(
                    T.X(
                        "Im Spielordner fehlt die Datei mit den Spieltexten (scripts\\us\\global.res).",
                        "The file with the game's texts is missing in the game folder (scripts\\us\\global.res)."
                    )
                );
            d = SacredDatei.Roh(Pfad);
            long n = Lies.U32(d, 0);
            if (n > 200000 || 4 + 16 * n > d.Length)
                throw SacredDatei.Kaputt();
            for (int i = 0, p = 4; i < n; i++, p += 16)
            {
                long o = Lies.U32(d, p + 4) + 4L,
                    l = p + 16 <= d.Length ? Lies.U32(d, p + 12) : 0;
                if (l > 0 && o + l <= d.Length)
                    ort[Lies.U32(d, p)] = new KeyValuePair<int, int>((int)o, (int)l);
            }
            var ork = Name("297");
            Deutsch = ork != null && ork.IndexOf("Ritter", StringComparison.Ordinal) >= 0;
        }

        static string Finden(string spielordner)
        {
            var l = new List<string>();
            var cfg = Path.Combine(spielordner, "settings.cfg");

            try
            {
                if (File.Exists(cfg))
                    using (var f = new FileStream(cfg, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var r = new StreamReader(f, Lies.Alt))
                    {
                        string z;
                        while ((z = r.ReadLine()) != null)
                        {
                            var m = Regex.Match(z, @"^\s*LANGUAGE\s*:\s*([A-Za-z]{2,8})\s*$", RegexOptions.IgnoreCase);
                            if (m.Success)
                            {
                                l.Add(m.Groups[1].Value);
                                break;
                            }
                        }
                    }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            l.Add("us");
            l.Add("de");
            foreach (var s in l)
            {
                var p = Path.Combine(spielordner, "scripts", s, "global.res");
                if (File.Exists(p))
                    return p;
            }
            try
            {
                var o = Path.Combine(spielordner, "scripts");
                if (Directory.Exists(o))
                    foreach (var s in Directory.GetDirectories(o))
                    {
                        var p = Path.Combine(s, "global.res");
                        if (File.Exists(p))
                            return p;
                    }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return null;
        }

        public static uint Schluessel(string name)
        {
            int h = 0;
            foreach (byte b in Lies.Alt.GetBytes(name))
            {
                int c = b >= 0x61 && b <= 0x7A ? b - 0x20 : b;
                h = unchecked(c + h * 113) % 999999991;
            }
            return (uint)h & 0x7FFFFFFF;
        }

        public string Text(uint schluessel) =>
            ort.TryGetValue(schluessel & 0x7FFFFFFF, out var o) ? Putzen(Encoding.Unicode.GetString(d, o.Key, o.Value)) : null;

        public string Name(string name) => Text(Schluessel(name));

        static string Putzen(string s)
        {
            s = s.Replace("\0", "").Replace("<n>", "\n").Replace("<N>", "\n");
            s = Regex.Replace(s, @"\\[cwg][0-9A-Fa-f]{8}", "");
            return s.Trim();
        }
    }
}
