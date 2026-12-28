using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Startzentrale
{
    public static class Questsatz
    {
        const string Mod = "ancaria-bugfix";
        const int Satz = 0x54;

        sealed class Eingriff
        {
            public string Fn,
                Alt,
                Neu;
            public int Op,
                Ins,
                Bei;
        }

        static readonly Regex Zeile = new Regex(@"^\s*(bin\\[^=]+)\\FunkCode\.bin\s*=\s*patch:(\S+)\s*$", RegexOptions.IgnoreCase);
        static readonly Regex Stelle = new Regex(@"\{fn='([^']+)', op=(\d+), ins=(\d+), at=(\d+), old='([0-9a-f]*)', new='([0-9a-f]*)'\}");

        static byte[] Hex(string s)
        {
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++)
                b[i] = byte.Parse(s.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return b;
        }

        static bool HatSatz(string mod)
        {
            var b = Path.Combine(mod, "bin");
            return Directory.Exists(b) && Directory.EnumerateFiles(b, "StartCode.bin", SearchOption.AllDirectories).Any();
        }

        public static bool Bauen(string spiel, IEnumerable<ModInfo> an)
        {
            var l = an.ToList();
            var ich = l.FirstOrDefault(m => m.Id == Mod);
            if (ich == null || !l.Any(m => m.Id != Mod && HatSatz(m.Pfad)))
                return false;
            var karte = Path.Combine(ich.Pfad, "overlay.txt");
            if (!File.Exists(karte))
                return false;
            var alt = Dateien.TextLesen(karte);
            var rest = new StringBuilder();
            var fertig = new List<string>();
            foreach (var z in alt.Replace("\r\n", "\n").Split('\n'))
            {
                var m = Zeile.Match(z);
                if (
                    m.Success
                    && Bauen(
                        Path.Combine(spiel, m.Groups[1].Value),
                        Path.Combine(ich.Pfad, m.Groups[2].Value),
                        Path.Combine(ich.Pfad, m.Groups[1].Value)
                    )
                )
                    fertig.Add(m.Groups[1].Value);
                else
                    rest.Append(z).Append("\r\n");
            }
            if (fertig.Count == 0)
                return false;
            Dateien.Schreiben(Path.Combine(ich.Pfad, "overlay.vorher.txt"), alt);
            Dateien.Schreiben(
                Path.Combine(ich.Pfad, "satz.json"),
                Js.Schreiben(new Dictionary<string, object> { ["ordner"] = fertig.Select(x => x.ToLowerInvariant()).ToArray() })
            );
            Dateien.Schreiben(karte, rest.ToString().TrimEnd() + "\r\n");
            return true;
        }

        static bool Bauen(string quelle, string flicken, string ziel)
        {
            var fc = Path.Combine(quelle, "FunkCode.bin");
            var ve = Path.Combine(quelle, "Vectoren.bin");
            if (!File.Exists(fc) || !File.Exists(ve) || !File.Exists(flicken))
                return false;
            var text = Dateien.TextLesen(flicken);
            var e = Stelle
                .Matches(text)
                .Cast<Match>()
                .Select(m => new Eingriff
                {
                    Fn = m.Groups[1].Value,
                    Op = int.Parse(m.Groups[2].Value),
                    Ins = int.Parse(m.Groups[3].Value),
                    Bei = int.Parse(m.Groups[4].Value),
                    Alt = m.Groups[5].Value,
                    Neu = m.Groups[6].Value,
                })
                .ToList();
            if (e.Count == 0 || e.Count != Regex.Matches(text, @"\{fn=").Count || !Regex.IsMatch(text, @"kind = 'script', file = 'funk'"))
                return false;
            var code = Dateien.Lesen(fc);
            var tafel = Dateien.Lesen(ve);
            int n = tafel.Length < 4 ? 0 : BitConverter.ToInt32(tafel, 0);
            if (n < 1 || 4 + (long)n * Satz > tafel.Length)
                return false;
            var ort = new Dictionary<string, int>();
            var doppelt = new HashSet<string>();
            for (int i = 1; i < n; i++)
            {
                int a = 4 + i * Satz,
                    len = 0;
                while (len < 64 && tafel[a + len] != 0)
                    len++;
                var s = Encoding.GetEncoding(1252).GetString(tafel, a, len);
                if (ort.ContainsKey(s))
                    doppelt.Add(s);
                ort[s] = a;
            }
            var neu = new List<KeyValuePair<int, byte[]>>();
            foreach (var g in e.GroupBy(x => x.Fn))
            {
                if (!ort.TryGetValue(g.Key, out int a) || doppelt.Contains(g.Key))
                    return false;
                int von = BitConverter.ToInt32(tafel, a + 0x40),
                    len = BitConverter.ToInt32(tafel, a + 0x44);
                if (von < 0 || len < 0 || (long)von + len > code.Length)
                    return false;
                var c = new byte[len];
                Buffer.BlockCopy(code, von, c, 0, len);
                var stellen = new List<int>();
                for (int p = 0; p + 4 <= len; )
                {
                    stellen.Add(p);
                    int gr = BitConverter.ToUInt16(c, p + 2);
                    if (gr < 4 || p + gr > len)
                        return false;
                    p += gr;
                }
                var ur = (byte[])c.Clone();
                foreach (var x in g)
                {
                    byte[] w = Hex(x.Alt),
                        h = Hex(x.Neu);
                    if (w.Length != h.Length)
                        return false;
                    if (x.Ins < 1 || x.Ins > stellen.Count)
                        return false;
                    int s = stellen[x.Ins - 1];
                    if (
                        BitConverter.ToUInt16(ur, s) != x.Op
                        || s + x.Bei + w.Length > len
                        || w.Where((b, i) => ur[s + x.Bei + i] != b).Any()
                    )
                        return false;
                    Buffer.BlockCopy(h, 0, c, s + x.Bei, h.Length);
                }
                neu.Add(new KeyValuePair<int, byte[]>(a, c));
            }
            var fk = new MemoryStream();
            var tb = new MemoryStream();
            void W(Stream s, byte[] b) => s.Write(b, 0, b.Length);
            W(tb, BitConverter.GetBytes(neu.Count + 1));
            W(tb, new byte[Satz]);
            foreach (var f in neu)
            {
                var k = new byte[Satz];
                Buffer.BlockCopy(tafel, f.Key, k, 0, Satz);
                BitConverter.GetBytes((int)fk.Length).CopyTo(k, 0x40);
                BitConverter.GetBytes(f.Value.Length).CopyTo(k, 0x44);
                W(tb, k);
                W(fk, f.Value);
            }
            Directory.CreateDirectory(ziel);
            Dateien.Schreiben(Path.Combine(ziel, "FunkCode.bin"), fk.ToArray());
            Dateien.Schreiben(Path.Combine(ziel, "Vectoren.bin"), tb.ToArray());
            Dateien.Schreiben(Path.Combine(ziel, "startcode.bin"), new byte[0]);
            return true;
        }
    }
}

namespace Ancaria.Kern.Startzentrale
{
    public sealed class QuestsatzBefehl : IBefehl
    {
        public string Name => "questsatz";
        public string Hilfe =>
            T.X(
                "questsatz --spiel ORDNER [--mods a,b]  Bugfix-Paket und Quest-Mods zusammenführen",
                "questsatz --spiel FOLDER [--mods a,b]  combine the bugfix package with quest mods"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            int i = Array.IndexOf(a, "--spiel");
            if (i < 0 || i + 1 >= a.Length)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            var alle = ModListe.VomSpiel(a[i + 1]);
            int j = Array.IndexOf(a, "--mods");
            var an =
                j > 0 && j + 1 < a.Length
                    ? new HashSet<string>(a[j + 1].Split(','))
                    : new HashSet<string>(GearZustand.Lesen(a[i + 1]).Angeschaltet(alle));
            bool ja = Questsatz.Bauen(a[i + 1], alle.Where(m => an.Contains(m.Id)));
            aus.WriteLine(ja ? "gebaut" : "nichts zu tun");
            return 0;
        }
    }
}
