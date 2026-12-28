using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Ancaria.Kern.Packer
{
    public static class Bodenschichten
    {
        sealed class Boden
        {
            public uint[] Art,
                Weiter;
            public int Anzahl;

            public static Boden Lies(Quelle q)
            {
                using (var s = q.Strom("World\\Floor.PAK"))
                {
                    var v = Verzeichnispak.Verzeichnis(s, "OBJ", "Floor.PAK", out _);
                    var b = new Boden
                    {
                        Anzahl = v.Length,
                        Art = new uint[v.Length],
                        Weiter = new uint[v.Length],
                    };
                    long anfang = 0x100 + (long)v.Length * 12;
                    bool dicht = v.Length > 0 && v[0].Ort == anfang;
                    var p = new byte[16 << 16];
                    s.Position = anfang;
                    for (int i = 0; i < v.Length; )
                    {
                        int n = Math.Min(1 << 16, v.Length - i);
                        for (int k = 0; dicht && k < n; k++)
                            if (v[i + k].Ort != anfang + 16L * (i + k))
                                dicht = false;
                        if (dicht)
                        {
                            Bin.GenauLesen(s, p, 0, n * 16);
                            for (int k = 0; k < n; k++)
                            {
                                b.Art[i + k] = Bin.U32(p, k * 16 + 4);
                                b.Weiter[i + k] = Bin.U32(p, k * 16 + 12);
                            }
                            i += n;
                        }
                        else
                        {
                            if (v[i].Groesse == 16)
                            {
                                s.Position = v[i].Ort;
                                Bin.GenauLesen(s, p, 0, 16);
                                b.Art[i] = Bin.U32(p, 4);
                                b.Weiter[i] = Bin.U32(p, 12);
                            }
                            i++;
                        }
                    }
                    return b;
                }
            }

            public List<uint> Kette(uint kopf)
            {
                var l = new List<uint>();
                while (kopf != 0 && kopf < Anzahl && l.Count < 64)
                {
                    l.Add(Art[kopf]);
                    kopf = Weiter[kopf];
                }
                return l;
            }

            public ulong[] Kennzahlen(Func<uint, uint> f)
            {
                var h = new ulong[Anzahl];
                var weg = new int[64];
                for (int i = 1; i < Anzahl; i++)
                {
                    if (h[i] != 0)
                        continue;
                    int n = 0;
                    uint k = (uint)i;
                    while (k != 0 && k < Anzahl && h[k] == 0 && n < 64)
                    {
                        weg[n++] = (int)k;
                        k = Weiter[k];
                    }
                    ulong r = k != 0 && k < Anzahl ? h[k] : 0;
                    while (n > 0)
                    {
                        n--;
                        r = Kennzahl(f(Art[weg[n]]), r);
                        h[weg[n]] = r;
                    }
                }
                return h;
            }
        }

        static ulong Kennzahl(uint art, ulong rest)
        {
            unchecked
            {
                ulong x = (rest ^ art) * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL;
                x ^= x >> 29;
                x *= 0xBF58476D1CE4E5B9UL;
                x ^= x >> 32;
                return x == 0 ? 1 : x;
            }
        }

        static ulong Kennzahl(IList<uint> kette)
        {
            ulong r = 0;
            for (int i = kette.Count - 1; i >= 0; i--)
                r = Kennzahl(kette[i], r);
            return r;
        }

        static IEnumerable<int> Kacheln(byte[] satz, byte[] d)
        {
            int o = Bin.I32(satz, 0xD4);
            for (int i = 0; i < 4096 && o + 32 * (i + 1) <= d.Length; i++)
                yield return o + 32 * i;
            int n = Bin.I32(satz, 0x6C),
                t = Bin.I32(satz, 0xE0);
            for (int i = 0; i < n && t >= 0 && t + 36 * (i + 1) <= d.Length; i++)
            {
                int e = t + 36 * i,
                    b = Bin.I16(d, e + 8),
                    h = Bin.I16(d, e + 10),
                    da = Bin.I32(d, e + 16);
                if (b <= 0 || h <= 0 || b > 64 || h > 64)
                    continue;
                for (int k = 0; k < b * h && da + 32 * (k + 1) <= d.Length; k++)
                    yield return da + 32 * k;
            }
        }

        public static void Anpassen(Quelle alt, Quelle neu, Aenderung z, Action<string> stand)
        {
            uint anzahl;
            using (var s = alt.Strom("World\\Floor.PAK"))
            {
                var b = new byte[8];
                Bin.GenauLesen(s, b, 0, 8);
                anzahl = Bin.U32(b, 4);
            }
            var felder = new List<KeyValuePair<Sektor, byte[]>>();
            int noetig = 0;
            foreach (var s in z.Sektoren.Values)
            {
                var d = Bin.ZlibAuf(s.Strom);
                if (d == null)
                    continue;
                int n = Kacheln(s.Satz, d).Count(o => Bin.U32(d, o + 0x0C) >= anzahl);
                if (n > 0)
                {
                    noetig += n;
                    felder.Add(new KeyValuePair<Sektor, byte[]>(s, d));
                }
            }
            if (noetig == 0)
            {
                z.Melde(
                    Stufe.Hinweis,
                    "Floor.PAK (Wege und Übergänge auf dem Boden) unterscheidet sich, aber kein geändertes Kartenfeld benutzt neue Schichten. Es fehlt nichts Sichtbares.",
                    "Floor.PAK (paths and transitions on the ground) differs, but no changed map sector uses new layers. Nothing visible is missing."
                );
                return;
            }
            stand("World\\Floor.PAK");
            var bn = Boden.Lies(neu);
            var ketten = new Dictionary<uint, List<uint>>();
            foreach (var f in felder)
            foreach (int o in Kacheln(f.Key.Satz, f.Value))
            {
                uint k = Bin.U32(f.Value, o + 0x0C);
                if (k >= anzahl && !ketten.ContainsKey(k))
                    ketten[k] = bn.Kette(k);
            }

            var ba = Boden.Lies(alt);
            var blatt = Bodenblaetter(alt);
            Func<uint, uint> grob = a =>
            {
                uint t = a & 0x1FFFF;
                return (t < blatt.Length ? blatt[t] : 0x10000 | t & 0xFFFF) << 15 ^ a >> 17;
            };
            var genau = Suche(ba, ketten.Values, x => x);
            var ungefaehr = Suche(ba, ketten.Values, grob);
            int gleich = 0,
                fast = 0,
                wieder = 0,
                fehlt = 0;
            var wo = Sektor.LiesSaetze(alt.Lies("World\\sectors.keyx"));
            using (var strom = alt.Strom("World\\sectors.wldx"))
                foreach (var f in felder)
                {
                    byte[] d0 = null;
                    var alteKacheln = new Dictionary<int, int>();
                    if (wo.TryGetValue(f.Key.Nr, out var satz0))
                    {
                        d0 = Bin.ZlibAuf(Sektor.LiesStrom(strom, satz0));
                        if (d0 != null)
                        {
                            var x = Kacheln(satz0, d0).ToList();
                            var y = Kacheln(f.Key.Satz, f.Value).ToList();
                            if (x.Count == y.Count)
                                for (int i = 0; i < x.Count; i++)
                                    alteKacheln[y[i]] = x[i];
                        }
                    }
                    foreach (int o in Kacheln(f.Key.Satz, f.Value).ToList())
                    {
                        uint k = Bin.U32(f.Value, o + 0x0C);
                        if (k < anzahl)
                            continue;
                        var kette = ketten[k];
                        uint ziel;
                        if (genau.TryGetValue(Kennzahl(kette), out ziel))
                            gleich++;
                        else if (ungefaehr.TryGetValue(Kennzahl(kette.Select(grob).ToList()), out ziel))
                            fast++;
                        else if (alteKacheln.TryGetValue(o, out var o0) && Bin.U32(d0, o0) == Bin.U32(f.Value, o))
                        {
                            ziel = Bin.U32(d0, o0 + 0x0C);
                            wieder++;
                        }
                        else
                        {
                            ziel = 0;
                            fehlt++;
                        }
                        Bin.Setze32(f.Value, o + 0x0C, ziel);
                    }
                    f.Key.Strom = Packe(f.Value);
                }
            int alle = gleich + fast + wieder + fehlt;
            if (gleich == alle)
            {
                z.Melde(
                    Stufe.Gut,
                    "Floor.PAK kann Gear nicht mischen. Alle "
                        + alle
                        + " neuen Bodenschichten gibt es aber schon im Original, die Kartenfelder benutzen jetzt diese.",
                    "Gear cannot merge Floor.PAK. All "
                        + alle
                        + " new ground layers already exist in the original, though, and the map sectors now use those."
                );
                return;
            }
            z.Melde(
                wieder + fehlt > 0 ? Stufe.Fehler : Stufe.Warnung,
                "Floor.PAK (gemalter Boden) kann Gear nicht mischen. Von "
                    + alle
                    + " neu gemalten Stellen sind "
                    + gleich
                    + " genau und "
                    + fast
                    + " fast gleich zu haben, "
                    + wieder
                    + " bleiben wie im Original und bei "
                    + fehlt
                    + " ist nur der Grundboden zu sehen.",
                "Gear cannot merge Floor.PAK (painted ground). Of "
                    + alle
                    + " newly painted spots "
                    + gleich
                    + " can be had exactly and "
                    + fast
                    + " almost, "
                    + wieder
                    + " stay as in the original and "
                    + fehlt
                    + " only show the base ground."
            );
        }

        static Dictionary<ulong, uint> Suche(Boden b, IEnumerable<List<uint>> ketten, Func<uint, uint> f)
        {
            var g = new Dictionary<ulong, List<uint>>();
            foreach (var k in ketten)
            {
                var l = k.Select(f).ToList();
                g[Kennzahl(l)] = l;
            }
            var r = new Dictionary<ulong, uint>();
            var h = b.Kennzahlen(f);
            for (int i = 1; i < h.Length; i++)
                if (g.TryGetValue(h[i], out var l) && !r.ContainsKey(h[i]) && b.Kette((uint)i).Select(f).SequenceEqual(l))
                    r[h[i]] = (uint)i;
            return r;
        }

        static uint[] Bodenblaetter(Quelle q)
        {
            if (!q.Hat("PAK\\tiles.pak"))
                return new uint[0];
            var d = q.Lies("PAK\\tiles.pak");
            int n = Bin.I32(d, 4);
            var r = new uint[n];
            for (int i = 0; i < n && 0x100 + (i + 1) * 12 <= d.Length; i++)
            {
                long o = Bin.U32(d, 0x104 + i * 12);
                if (o + 64 <= d.Length)
                    r[i] = Bin.U32(d, (int)o + 0x20) & 0xFFFF;
            }
            return r;
        }

        public static byte[] Packe(byte[] d)
        {
            using (var m = new MemoryStream())
            {
                m.WriteByte(0x78);
                m.WriteByte(0x9C);
                using (var z = new DeflateStream(m, CompressionLevel.Optimal, true))
                    z.Write(d, 0, d.Length);
                uint a = 1,
                    b = 0;
                foreach (var x in d)
                {
                    a = (a + x) % 65521;
                    b = (b + a) % 65521;
                }
                uint p = b << 16 | a;
                m.WriteByte((byte)(p >> 24));
                m.WriteByte((byte)(p >> 16));
                m.WriteByte((byte)(p >> 8));
                m.WriteByte((byte)p);
                return m.ToArray();
            }
        }
    }
}
