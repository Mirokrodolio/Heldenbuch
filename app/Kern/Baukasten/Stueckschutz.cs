using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Held;
using Ancaria.Kern.Spielstand;

namespace Ancaria.Kern.Baukasten
{
    public static class Stueckschutz
    {
        public sealed class Fundstueck
        {
            public string Datei,
                Pfad;
            public int Typ,
                Basis,
                Zahl;
            public byte Kennzahl;
            public bool Verwandelt;
        }

        const uint Marke1 = 0xBAADBEEF,
            Marke2 = 0xFEEDF00D,
            Ende = 0xBAADC0DE,
            Anfang = 0xDEADC0DE;
        const int Satz = Eigenstueck.Satz,
            Behaelter = 4444,
            Zellen = 1036;

        static int U16(byte[] b, int o) => BitConverter.ToUInt16(b, o);

        static IEnumerable<(int Nr, int Typ, int Satz)> Dinge(byte[] a, bool held)
        {
            if (!held)
            {
                var m = new byte[8];
                BitConverter.GetBytes(Marke1).CopyTo(m, 0);
                BitConverter.GetBytes(Marke2).CopyTo(m, 4);
                for (int q = Lies.Suche(a, m, 8); q >= 0; q = Lies.Suche(a, m, q + 8))
                {
                    int r = q - 4;
                    if (r + 260 > a.Length)
                        yield break;
                    int n = Lies.U32(a, r + 0xFF) == Ende ? a[r + 259] : -1,
                        s = r + 260 + Satz * n;
                    if (n >= 0 && n <= 8 && s + Satz <= a.Length)
                        yield return (Lies.I32(a, r + 0x12), r + 0x16, s);
                }
                yield break;
            }
            int zahl = Lies.I32(a, 0),
                p = 4;
            for (int i = 0; i < zahl && p + 4 <= a.Length; )
            {
                uint t = Lies.U32(a, p);
                if (t == 0)
                {
                    p += 4;
                    i++;
                    continue;
                }
                if (t == 0xBAADF00D)
                {
                    p += 20;
                    continue;
                }
                if (p + 256 > a.Length || Lies.U32(a, p + 4) != Marke2)
                    throw SacredDatei.Kaputt();
                int art = U16(a, p + 8),
                    n = a[p + 255],
                    q = p + 256,
                    letzter = q,
                    gr = Satz;
                for (int s = 0; s <= n; s++)
                {
                    gr =
                        art == 257 ? 0x379
                        : art == 385 && q + 16 <= a.Length && Lies.U32(a, q) == 33554432 ? Math.Max(Lies.I32(a, q + 12), 0x379)
                        : Satz;
                    letzter = q;
                    if (q + (long)gr > a.Length)
                        throw SacredDatei.Kaputt();
                    q += gr;
                }
                if (gr == Satz)
                    yield return (Lies.I32(a, p + 0xE), p, letzter);
                p = q + 12;
                i++;
            }
        }

        static bool Verwandelt(byte[] a, int typ) => !Eigenstueck.Eigen(Lies.I32(a, typ));

        public static List<Fundstueck> Suchen(string datei)
        {
            var f = new Schreibdatei(SacredDatei.Roh(datei));
            var a = f.Lesen(f.IstHeld ? 0xC8u : 0xA0u);
            if (a == null)
                throw SacredDatei.Kaputt();
            return Dinge(a, f.IstHeld)
                .Where(d => Eigenstueck.HatMarke(a, d.Satz))
                .Select(d =>
                    (
                        Typ: U16(a, d.Satz + Eigenstueck.Marke + 1),
                        Basis: U16(a, d.Satz + Eigenstueck.Marke + 3),
                        K: a[d.Satz + Eigenstueck.Marke + 5],
                        V: Verwandelt(a, d.Typ)
                    )
                )
                .GroupBy(x => x)
                .Select(g => new Fundstueck
                {
                    Datei = Path.GetFileName(datei),
                    Pfad = datei,
                    Typ = g.Key.Typ,
                    Basis = g.Key.Basis,
                    Kennzahl = g.Key.K,
                    Verwandelt = g.Key.V,
                    Zahl = g.Count(),
                })
                .ToList();
        }

        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, KeyValuePair<string, List<Fundstueck>>> gelesen =
            new System.Collections.Concurrent.ConcurrentDictionary<string, KeyValuePair<string, List<Fundstueck>>>(
                StringComparer.OrdinalIgnoreCase
            );

        static List<Fundstueck> Gemerkt(string p)
        {
            var i = new FileInfo(p);
            var k = i.LastWriteTimeUtc.Ticks + "|" + i.Length;
            if (gelesen.TryGetValue(p, out var g) && g.Key == k)
                return g.Value;
            var l = Suchen(p);
            gelesen[p] = new KeyValuePair<string, List<Fundstueck>>(k, l);
            return l;
        }

        public static List<Fundstueck> Alle(string spiel)
        {
            var l = new List<Fundstueck>();
            var dateien = Startzentrale
                .Spielart.Vorhandene(spiel)
                .SelectMany(a => Directory.GetFiles(Path.Combine(spiel, Startzentrale.Spielart.Rel(a))))
                .Where(p =>
                {
                    var n = Path.GetFileName(p).ToUpperInvariant();
                    return n.StartsWith("GAME") && n.EndsWith(".PAK") || n.StartsWith("HERO") && n.EndsWith(".PAX");
                })
                .ToArray();
            System.Threading.Tasks.Parallel.ForEach(dateien, p =>
            {
                try
                {
                    var x = Gemerkt(p);
                    lock (l)
                        l.AddRange(x);
                }
                catch (Exception e)
                    when (e is LeseFehler
                        || e is IOException
                        || e is InvalidDataException
                        || e is ArgumentException
                        || e is IndexOutOfRangeException
                    ) { }
            });
            return l.OrderBy(x => x.Datei, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Typ).ToList();
        }

        public static byte[] Umbauen(byte[] roh, Func<int, byte, bool> welche, bool zurueck, out int zahl)
        {
            var f = new Schreibdatei(roh);
            uint ka = f.IstHeld ? 0xC8u : 0xA0u;
            var a = f.Lesen(ka);
            if (a == null)
                throw SacredDatei.Kaputt();
            var neu = new Dictionary<int, int>();
            zahl = 0;
            foreach (var d in Dinge(a, f.IstHeld).ToList())
            {
                if (!Eigenstueck.HatMarke(a, d.Satz) || Verwandelt(a, d.Typ) != zurueck)
                    continue;
                int typ = U16(a, d.Satz + Eigenstueck.Marke + 1),
                    basis = U16(a, d.Satz + Eigenstueck.Marke + 3);
                if (!welche(typ, a[d.Satz + Eigenstueck.Marke + 5]))
                    continue;
                int ziel = zurueck ? typ : basis;
                BitConverter.GetBytes(ziel).CopyTo(a, d.Typ);
                if (f.IstHeld && Lies.I32(a, d.Typ + 0x12) == (zurueck ? basis : typ))
                    BitConverter.GetBytes(ziel).CopyTo(a, d.Typ + 0x12);
                BitConverter.GetBytes(ziel).CopyTo(a, d.Satz);
                neu[d.Nr] = ziel;
                zahl++;
            }
            if (zahl == 0)
                return null;
            f.Setzen(ka, a);

            void Raster(byte[] x, int b)
            {
                int w = U16(x, b + 8),
                    h = U16(x, b + 10);
                if (w == 0 || h == 0 || w > 64 || h > 64 || Zellen + 12 * w * h > Behaelter)
                    return;
                for (int k = 0; k < w * h; k++)
                {
                    int z = b + Zellen + 12 * k;
                    if (z + 12 > x.Length)
                        return;
                    if (neu.TryGetValue(Lies.I32(x, z), out int t))
                        BitConverter.GetBytes((ushort)t).CopyTo(x, z + 8);
                }
            }
            if (f.IstHeld)
            {
                foreach (var s in new[] { 0xCAu, 0xCBu })
                {
                    var x = f.Lesen(s);
                    if (x != null)
                    {
                        Raster(x, 0);
                        f.Setzen(s, x);
                    }
                }
                return f.Bauen();
            }
            var t8 = f.Lesen(0x8D);
            if (t8 != null)
            {
                int n = Lies.I32(t8, 0),
                    p = 4;
                for (int c = 0; c < n && p + 4 + Behaelter <= t8.Length && Lies.U32(t8, p) == Anfang; c++)
                {
                    Raster(t8, p + 4);
                    p += 4 + Behaelter;
                    while (p + 4 <= t8.Length && Lies.U32(t8, p) != Anfang)
                        p++;
                }
                f.Setzen(0x8D, t8);
            }
            return f.Bauen();
        }

        public static int Datei(string pfad, Func<int, byte, bool> welche, bool zurueck)
        {
            var zeit = File.GetLastWriteTimeUtc(pfad);
            var neu = Umbauen(SacredDatei.Roh(pfad), welche, zurueck, out int n);
            if (neu == null)
                return 0;
            var tmp = pfad + ".neu";
            File.WriteAllBytes(tmp, neu);

            if (Suchen(tmp).Any(x => x.Verwandelt != !zurueck && welche(x.Typ, x.Kennzahl)))
            {
                File.Delete(tmp);
                throw SacredDatei.Kaputt();
            }
            File.Replace(tmp, pfad, null);
            File.SetLastWriteTimeUtc(pfad, zeit);
            gelesen.TryRemove(pfad, out _);
            return n;
        }

        public static byte[] Unterschieben(byte[] roh, IEnumerable<byte[]> werte, out int zahl)
        {
            var f = new Schreibdatei(roh);
            uint ka = f.IstHeld ? 0xC8u : 0xA0u;
            var a = f.Lesen(ka);
            var l = werte.ToDictionary(w => (int)BitConverter.ToUInt16(w, Eigenstueck.Marke + 3));
            zahl = 0;
            foreach (var d in Dinge(a, f.IstHeld).ToList())
                if (l.TryGetValue(Lies.I32(a, d.Typ), out var w))
                {
                    w.CopyTo(a, d.Satz);
                    BitConverter.GetBytes(Lies.I32(a, d.Typ)).CopyTo(a, d.Satz);
                    zahl++;
                }
            if (zahl == 0)
                return roh;
            f.Setzen(ka, a);
            return Umbauen(f.Bauen(), (t, k) => true, true, out zahl);
        }

        public sealed class Modstueck
        {
            public string Mod,
                Modname,
                Name;
            public int Typ;
            public byte Kennzahl;
        }

        public static List<Modstueck> ImSpiel(string spiel)
        {
            var l = new List<Modstueck>();
            foreach (var p in Bauer.Projekte(Path.Combine(spiel, "mods")).Where(p => p.Vorlage == "gegenstand"))
            {
                var id = Startzentrale.ModListe.Einer(p.Ordner).Id;
                foreach (var z in p.Werte.Liste("teile"))
                    if (z.TryGetValue("nr", out var s) && int.TryParse(s, out int n) && Eigenstueck.Eigen(n))
                        l.Add(
                            new Modstueck
                            {
                                Mod = id,
                                Modname = p.Name,
                                Name = Eigenstueck.Name(z, T.Deutsch),
                                Typ = n,
                                Kennzahl = Eigenstueck.Kennzahl(id),
                            }
                        );
            }

            if (Directory.Exists(Path.Combine(spiel, "mods")))
                foreach (
                    var o in Directory
                        .GetDirectories(Path.Combine(spiel, "mods"))
                        .Where(o => File.Exists(Path.Combine(o, Bauer.Merkzettel)) && Bauer.Lies(o) == null)
                )
                {
                    var id = Startzentrale.ModListe.Einer(o).Id;
                    foreach (int n in AusCode(o))
                        l.Add(
                            new Modstueck
                            {
                                Mod = id,
                                Modname = id,
                                Name = "Nr. " + n,
                                Typ = n,
                                Kennzahl = Eigenstueck.Kennzahl(id),
                            }
                        );
                }
            return l;
        }

        static IEnumerable<int> AusCode(string mod)
        {
            string t;
            try
            {
                t = File.ReadAllText(Path.Combine(mod, "main.lua"));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return new int[0];
            }
            return System
                .Text.RegularExpressions.Regex.Matches(t, "values = '([0-9a-f]{260})'")
                .Cast<System.Text.RegularExpressions.Match>()
                .Select(m => Enumerable.Range(0, Satz).Select(i => Convert.ToByte(m.Groups[1].Value.Substring(2 * i, 2), 16)).ToArray())
                .Where(b => Eigenstueck.HatMarke(b, 0))
                .Select(b => U16(b, Eigenstueck.Marke + 1))
                .ToList();
        }

        public static void Lage(
            string spiel,
            Func<string, bool> an,
            out List<Fundstueck> bedroht,
            out List<Fundstueck> heim,
            out List<Modstueck> mods
        )
        {
            var m = mods = ImSpiel(spiel);
            var da = new HashSet<int>(m.Where(x => an(x.Mod)).Select(x => x.Typ << 8 | x.Kennzahl));
            var l = Alle(spiel);
            bedroht = l.Where(x => !x.Verwandelt && !da.Contains(x.Typ << 8 | x.Kennzahl)).ToList();
            heim = l.Where(x => x.Verwandelt && da.Contains(x.Typ << 8 | x.Kennzahl)).ToList();
        }
    }

    public sealed class StueckeBefehl : IBefehl
    {
        public string Name => "stuecke";
        public string Hilfe =>
            T.X(
                "Zeigt eigene Gegenstände in Spielständen und rettet sie, bevor ihr Mod ausgeht",
                "Shows items of your own in saves and saves them before their mod goes off"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string spiel = null,
                datei = null,
                probe = null;
            bool um = false,
                zurueck = false;
            for (int i = 0; i < a.Length; i++)
                switch (a[i])
                {
                    case "--spiel":
                        spiel = a[++i];
                        break;
                    case "--datei":
                        datei = a[++i];
                        break;
                    case "--verwandeln":
                        um = true;
                        break;
                    case "--zurueck":
                        um = zurueck = true;
                        break;
                    case "--probe":
                        probe = a[++i];
                        break;
                    default:
                        aus.WriteLine("ancaria stuecke --spiel ORDNER [--datei GAME05.PAK] [--verwandeln | --zurueck]");
                        return 2;
                }
            if (spiel == null)
            {
                aus.WriteLine("ancaria stuecke --spiel ORDNER [--datei GAME05.PAK] [--verwandeln | --zurueck]");
                return 2;
            }
            if (probe != null && datei != null)
            {
                var p = Path.Combine(Startzentrale.Spielart.Ordner(spiel), datei);
                var m = System.Text.RegularExpressions.Regex.Matches(
                    File.ReadAllText(Path.Combine(probe, "main.lua")),
                    "values = '([0-9a-f]{260})'"
                );
                var w = m.Cast<System.Text.RegularExpressions.Match>()
                    .Select(x => Enumerable.Range(0, 130).Select(i => Convert.ToByte(x.Groups[1].Value.Substring(2 * i, 2), 16)).ToArray());
                File.WriteAllBytes(p, Stueckschutz.Unterschieben(SacredDatei.Roh(p), w, out int n));
                aus.WriteLine("Probe: " + n);
            }
            var l = Alle1(spiel, datei);
            foreach (var x in l)
                aus.WriteLine(
                    x.Datei
                        + "  Nr. "
                        + x.Typ
                        + (
                            x.Verwandelt
                                ? T.X(", verwandelt in Nr. ", ", turned into no. ") + x.Basis
                                : T.X(", Vorbild Nr. ", ", made from no. ") + x.Basis
                        )
                        + "  x"
                        + x.Zahl
                );
            if (l.Count == 0)
                aus.WriteLine(T.X("Keine eigenen Gegenstände gefunden.", "No items of your own found."));
            if (um)
                foreach (var p in l.Where(x => x.Verwandelt == zurueck).Select(x => x.Pfad).Distinct())
                {
                    var d = Path.GetFileName(p);
                    File.Copy(p, p + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak", true);
                    aus.WriteLine(
                        d
                            + ": "
                            + Stueckschutz.Datei(p, (t, k) => true, zurueck)
                            + T.X(" Stück umgebaut, Sicherung liegt daneben.", " pieces converted, a backup lies next to it.")
                    );
                }
            return 0;
        }

        static List<Stueckschutz.Fundstueck> Alle1(string spiel, string datei) =>
            datei == null ? Stueckschutz.Alle(spiel) : Stueckschutz.Suchen(Path.Combine(Startzentrale.Spielart.Ordner(spiel), datei));
    }
}
