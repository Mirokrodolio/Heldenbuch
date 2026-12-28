using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Karte
{
    public sealed class Kartenpunkt
    {
        public string Name;
        public int X,
            Y;
        public int Bit = -1;
        public int Art;
    }

    public sealed class KartenDaten
    {
        public readonly List<Kartenpunkt> Orte = new List<Kartenpunkt>(),
            Portale = new List<Kartenpunkt>(),
            Haendler = new List<Kartenpunkt>(),
            Eingaenge = new List<Kartenpunkt>();
        readonly string bin;
        readonly Spieltexte texte;
        readonly Dictionary<string, Auftragsbuch> buecher = new Dictionary<string, Auftragsbuch>(StringComparer.OrdinalIgnoreCase);

        sealed class Auftragsbuch
        {
            public readonly Dictionary<int, string> Titel = new Dictionary<int, string>();
            public readonly List<KeyValuePair<string, Kartenpunkt>> Stellen = new List<KeyValuePair<string, Kartenpunkt>>();
            public readonly HashSet<int> Nummern = new HashSet<int>();
        }

        public sealed class Auftrag
        {
            public int Id;
            public string Titel;
            public List<Kartenpunkt> Stellen;
        }

        const string Vorgabe = "TYPE_NPC_SERAPHIM";

        static readonly string[] PortalNamen =
        {
            "SCHOENBLICK",
            "KERNLAND",
            "NGRENZEN",
            "LINDWURM",
            "WWALDER",
            "WKERNLAND",
            "CAPITAL_ORC",
            "CAPITAL_KING",
            "SERAKLOSTER",
            "OKERNLAND",
            "OMOOR",
            "MAGIERENKLAVE",
            "SHADDARNUR",
        };

        static readonly string[] UnterweltNamen = { "UW_01", "UW_02", "UW_03", "UW_04", "UW_05", "UW_06", "UW_07" };

        public const int Tor = 1;

        public KartenDaten(string spielordner)
        {
            bin = Path.Combine(spielordner, "bin");
            texte = new Spieltexte(spielordner);
            string grund = Path.Combine(bin, Vorgabe, "startcode.bin"),
                addon = Path.Combine(bin, "Addon", Vorgabe, "startcode.bin");
            var gesehen = new HashSet<long>();
            int bit = 0,
                unterwelt = 0;
            foreach (var (datei, ist) in new[] { (grund, true), (addon, false) })
            foreach (var s in Saetze(datei, 97))
            {
                if (s.Count < 3 || !(s[0] is int x) || !(s[1] is int y))
                    continue;
                if (s.Count >= 5 && s[4] is string verweis)
                {
                    string n = texte.Hole(verweis);
                    if (n != null && !Orte.Any(o => o.Name == n && Weite(o.X, o.Y, x, y) < 60))
                        Orte.Add(
                            new Kartenpunkt
                            {
                                Name = n,
                                X = x,
                                Y = y,
                            }
                        );
                }
                else if (s[2] is int art && (art == 1 || art == 2))
                {
                    if (!gesehen.Add(((long)x << 20) | (uint)y))
                        continue;
                    if (art == 2)
                    {
                        Eingaenge.Add(new Kartenpunkt { X = x, Y = y });
                        continue;
                    }

                    if (ist && bit >= PortalNamen.Length)
                    {
                        Portale.Add(
                            new Kartenpunkt
                            {
                                X = x,
                                Y = y,
                                Art = Tor,
                            }
                        );
                        continue;
                    }
                    string name =
                        ist ? PortalNamen[bit]
                        : unterwelt < UnterweltNamen.Length ? UnterweltNamen[unterwelt++]
                        : null;
                    Portale.Add(
                        new Kartenpunkt
                        {
                            X = x,
                            Y = y,
                            Bit = ist ? bit++ : -1,
                            Name = name == null ? null : texte.Hole("UI_PORTAL_" + name),
                        }
                    );
                }
            }
            foreach (var p in Portale)
            {
                if (p.Name != null)
                    continue;
                var o = Orte.OrderBy(q => Weite(q.X, q.Y, p.X, p.Y)).FirstOrDefault();
                p.Name = o != null && Weite(o.X, o.Y, p.X, p.Y) < 260 ? o.Name : null;
            }
            LiesHaendler(Path.Combine(bin, "merc.bin"));
        }

        static double Weite(int ax, int ay, int bx, int by) => Math.Sqrt((ax - bx) * (double)(ax - bx) + (ay - by) * (double)(ay - by));

        void LiesHaendler(string datei)
        {
            if (!File.Exists(datei))
                return;
            var d = File.ReadAllBytes(datei);
            for (int p = 0; p + 16 <= d.Length; p += 16)
            {
                int x = BitConverter.ToInt32(d, p + 4),
                    y = BitConverter.ToInt32(d, p + 8),
                    art = BitConverter.ToInt32(d, p + 12);
                if (x > 0 && y > 0 && x < 6400 && y < 6400 && art >= 0 && art <= 3)
                    Haendler.Add(
                        new Kartenpunkt
                        {
                            X = x,
                            Y = y,
                            Art = art,
                        }
                    );
            }
        }

        static string Klassenordner(string modell)
        {
            string m = (modell ?? "").ToUpperInvariant();
            if (m.StartsWith("GLADI"))
                return "TYPE_NPC_GLADIATOR";
            if (m.StartsWith("MAGIC"))
                return "TYPE_NPC_MAGICIAN";
            if (m.StartsWith("DARKEL"))
                return "TYPE_NPC_DARKELVE";
            if (m.StartsWith("ELVE") || m.StartsWith("ELF") || m.StartsWith("WOODEL"))
                return "TYPE_NPC_ELVE";
            if (m.StartsWith("VLADY") || m.StartsWith("VAMP"))
                return "TYPE_NPC_VAMPIRELADY";
            if (m.StartsWith("ZWERG") || m.StartsWith("DWARF"))
                return "TYPE_NPC_ZWERG";
            if (m.StartsWith("DAEMON") || m.StartsWith("DEMON"))
                return "TYPE_NPC_DAEMONIN";
            return Vorgabe;
        }

        Auftragsbuch Buch(string ordner)
        {
            lock (buecher)
            {
                if (buecher.TryGetValue(ordner, out var b))
                    return b;
                b = new Auftragsbuch();
                string o = Path.Combine(bin, ordner);
                foreach (var s in Saetze(Path.Combine(o, "FunkCode.bin"), 53))
                    if (s.Count >= 3 && s[0] is int id && s[1] is int fach && s[2] is string v)
                    {
                        b.Nummern.Add(id);
                        if (fach == 0 && !b.Titel.ContainsKey(id))
                        {
                            var t = texte.Hole(v);
                            if (t != null)
                                b.Titel[id] = t;
                        }
                    }
                foreach (var s in Saetze(Path.Combine(o, "startcode.bin"), 23))
                    if (
                        s.Count >= 3
                        && s[0] is string n
                        && s[1] is int x
                        && s[2] is int y
                        && x > 0
                        && y > 0
                        && x < 6400
                        && y < 6400
                        && n.StartsWith("pos_", StringComparison.OrdinalIgnoreCase)
                    )
                        b.Stellen.Add(new KeyValuePair<string, Kartenpunkt>(n, new Kartenpunkt { X = x, Y = y }));
                return buecher[ordner] = b;
            }
        }

        public List<Auftrag> Auftraege(string modell, IEnumerable<int> laufende, ICollection<int> alle)
        {
            string k = Klassenordner(modell);
            var grund = Buch(k);
            var addon = Buch(Path.Combine("Addon", k));
            int Fremd(Auftragsbuch b) => alle.Count(i => !b.Nummern.Contains(i));
            var buch = alle.Count > 0 && Fremd(addon) < Fremd(grund) ? addon : grund;
            var aus = new List<Auftrag>();
            foreach (int id in laufende)
            {
                if (!buch.Titel.TryGetValue(id, out var titel))
                    continue;
                var a = new Auftrag
                {
                    Id = id,
                    Titel = titel,
                    Stellen = new List<Kartenpunkt>(),
                };
                if (id >= 100)
                {
                    var r = new Regex("(?<!\\d)" + id + "(?!\\d)");
                    foreach (var s in buch.Stellen)
                        if (r.IsMatch(s.Key) && !a.Stellen.Any(p => Weite(p.X, p.Y, s.Value.X, s.Value.Y) < 12) && a.Stellen.Count < 12)
                            a.Stellen.Add(s.Value);
                }
                aus.Add(a);
            }
            return aus;
        }

        static IEnumerable<List<object>> Saetze(string datei, int befehl)
        {
            if (!File.Exists(datei))
                yield break;
            var d = File.ReadAllBytes(datei);
            var cp = Encoding.GetEncoding(1252);
            for (int p = 0; p + 4 <= d.Length; )
            {
                int b = BitConverter.ToUInt16(d, p),
                    l = BitConverter.ToUInt16(d, p + 2);
                if (l < 4)
                    yield break;
                if (b == befehl)
                {
                    var w = new List<object>();
                    int i = p + 4,
                        ende = Math.Min(d.Length, p + l);
                    while (i < ende)
                    {
                        byte t = d[i++];
                        if (t == 0x0B && i + 4 <= ende)
                        {
                            w.Add(BitConverter.ToInt32(d, i));
                            i += 4;
                        }
                        else if (t == 1 || t == 2 || t == 3 || t == 0x1E)
                        {
                            int e = Array.IndexOf(d, (byte)0, i, ende - i);
                            if (e < 0)
                                break;
                            w.Add(cp.GetString(d, i, e - i));
                            i = e + 1;
                        }
                        else
                            break;
                    }
                    yield return w;
                }
                p += l;
            }
        }
    }
}
