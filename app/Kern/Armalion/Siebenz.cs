using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Ancaria.Kern.Armalion
{
    public static class Siebenz
    {
        public sealed class Eintrag
        {
            public string Name;
            public long Groesse;
            public uint? Crc;
            public bool Ordner,
                Leer;
            public DateTime? Zeit;
        }

        sealed class Teil
        {
            public ulong Verfahren;
            public byte[] Werte = new byte[0];
        }

        sealed class Block
        {
            public readonly List<Teil> Teile = new List<Teil>();
            public int Zuerst;
            public long[] Groessen;
            public uint? Crc;
            public long Ab,
                Gepackt;
            public readonly List<long> Dateien = new List<long>();
            public readonly List<uint?> Summen = new List<uint?>();
            public long Ganz => Groessen[Groessen.Length - 1 - Zuerst];
        }

        static InvalidDataException Kaputt(string was) => new InvalidDataException("7z: " + was);

        sealed class Leser
        {
            readonly byte[] d;
            int p;
            readonly int ende;

            public Leser(byte[] daten, int ab = 0, int bis = -1)
            {
                d = daten;
                p = ab;
                ende = bis < 0 ? daten.Length : bis;
            }

            public int Ort => p;

            public byte Byte() => p < ende ? d[p++] : throw Kaputt("Kopf zu kurz");

            public byte[] Bytes(long n)
            {
                if (n < 0 || n > ende - p)
                    throw Kaputt("Kopf zu kurz");
                var b = new byte[n];
                Array.Copy(d, p, b, 0, (int)n);
                p += (int)n;
                return b;
            }

            public Leser Stueck(long n)
            {
                if (n < 0 || n > ende - p)
                    throw Kaputt("Kopf zu kurz");
                var l = new Leser(d, p, p + (int)n);
                p += (int)n;
                return l;
            }

            public uint U32() => BitConverter.ToUInt32(Bytes(4), 0);

            public ulong U64() => BitConverter.ToUInt64(Bytes(8), 0);

            public long Zahl()
            {
                int erst = Byte(),
                    maske = 0x80;
                ulong w = 0;
                for (int i = 0; i < 8; i++)
                {
                    if ((erst & maske) == 0)
                    {
                        w |= (ulong)(erst & maske - 1) << 8 * i;
                        break;
                    }
                    w |= (ulong)Byte() << 8 * i;
                    maske >>= 1;
                }
                return w > long.MaxValue ? throw Kaputt("Zahl") : (long)w;
            }

            public int Anzahl(int hoechstens = 1 << 20)
            {
                var n = Zahl();
                return n > hoechstens ? throw Kaputt("Anzahl") : (int)n;
            }

            public bool[] Bits(int n)
            {
                var b = new bool[n];
                int w = 0,
                    m = 0;
                for (int i = 0; i < n; i++)
                {
                    if (m == 0)
                    {
                        w = Byte();
                        m = 0x80;
                    }
                    b[i] = (w & m) != 0;
                    m >>= 1;
                }
                return b;
            }

            public bool[] BitsOderAlle(int n) => Byte() != 0 ? Enumerable.Repeat(true, n).ToArray() : Bits(n);

            public uint?[] Summen(int n) => BitsOderAlle(n).Select(b => b ? U32() : (uint?)null).ToArray();
        }

        static List<Block> Bloecke(Leser l)
        {
            var bl = new List<Block>();
            var gepackt = new List<long>();
            long ab = 32;
            int t = l.Byte();
            if (t == 6)
            {
                ab += l.Zahl();
                int n = l.Anzahl();
                while ((t = l.Byte()) != 0)
                    if (t == 9)
                        for (int i = 0; i < n; i++)
                            gepackt.Add(l.Zahl());
                    else if (t == 10)
                        l.Summen(n);
                    else
                        throw Kaputt("PackInfo");
                t = l.Byte();
            }
            if (t == 7)
            {
                if (l.Byte() != 11)
                    throw Kaputt("Folder");
                int n = l.Anzahl();
                if (l.Byte() != 0)
                    throw Kaputt("extern");
                for (int i = 0; i < n; i++)
                {
                    var b = new Block();
                    int m = l.Anzahl(4);
                    if (m < 1)
                        throw Kaputt("Verfahren");
                    for (int k = 0; k < m; k++)
                    {
                        int w = l.Byte();
                        if ((w & 0x90) != 0)
                            throw Kaputt("mehrere Stroeme");
                        ulong id = 0;
                        foreach (var x in l.Bytes(w & 15))
                            id = id << 8 | x;
                        b.Teile.Add(new Teil { Verfahren = id, Werte = (w & 32) != 0 ? l.Bytes(l.Zahl()) : new byte[0] });
                    }

                    var nach = new Dictionary<int, int>();
                    for (int k = 1; k < m; k++)
                    {
                        int ein = l.Anzahl(8),
                            aus = l.Anzahl(8);
                        if (ein >= m || aus >= m)
                            throw Kaputt("Bindung");
                        nach.Add(aus, ein);
                    }
                    int erst = Enumerable.Range(0, m).Single(x => !nach.ContainsValue(x));
                    var kette = new List<Teil>();
                    var plaetze = new List<int>();
                    for (int x = erst; ; )
                    {
                        kette.Add(b.Teile[x]);
                        plaetze.Add(x);
                        if (kette.Count > m)
                            throw Kaputt("Bindung");
                        if (!nach.TryGetValue(x, out x))
                            break;
                    }
                    if (kette.Count != m)
                        throw Kaputt("Bindung");
                    b.Teile.Clear();
                    b.Teile.AddRange(kette);
                    b.Zuerst = 0;
                    b.Groessen = plaetze.Select(x => (long)x).ToArray();
                    bl.Add(b);
                }
                if (l.Byte() != 12)
                    throw Kaputt("Groessen");
                foreach (var b in bl)
                {
                    var g = b.Teile.Select(x => l.Zahl()).ToArray();
                    b.Groessen = b.Groessen.Select(x => g[x]).ToArray();
                }
                while ((t = l.Byte()) != 0)
                    if (t == 10)
                    {
                        var s = l.Summen(bl.Count);
                        for (int i = 0; i < s.Length; i++)
                            bl[i].Crc = s[i];
                    }
                    else
                        throw Kaputt("UnpackInfo");
                t = l.Byte();
            }
            if (gepackt.Count != bl.Count)
                throw Kaputt("Stroeme");
            for (int i = 0; i < bl.Count; i++)
            {
                bl[i].Ab = ab;
                bl[i].Gepackt = gepackt[i];
                ab += gepackt[i];
            }
            var je = bl.Select(b => 1).ToArray();
            if (t != 8)
            {
                foreach (var b in bl)
                {
                    b.Dateien.Add(b.Ganz);
                    b.Summen.Add(b.Crc);
                }
                if (t != 0)
                    throw Kaputt("StreamsInfo");
                return bl;
            }
            t = l.Byte();
            if (t == 13)
            {
                for (int i = 0; i < je.Length; i++)
                    je[i] = l.Anzahl();
                t = l.Byte();
            }
            for (int i = 0; i < je.Length; i++)
            {
                long rest = bl[i].Ganz;
                for (int k = 1; k < je[i]; k++)
                {
                    if (t != 9)
                        throw Kaputt("Groessen");
                    var g = l.Zahl();
                    bl[i].Dateien.Add(g);
                    rest -= g;
                }
                if (rest < 0)
                    throw Kaputt("Groessen");
                if (je[i] > 0)
                    bl[i].Dateien.Add(rest);
            }
            if (t == 9)
                t = l.Byte();
            var offen = Enumerable.Range(0, je.Length).Where(i => !(je[i] == 1 && bl[i].Crc != null)).Sum(i => je[i]);
            uint?[] su = new uint?[offen];
            for (; t != 0; t = l.Byte())
                if (t == 10)
                    su = l.Summen(offen);
                else
                    throw Kaputt("SubStreams");
            int q = 0;
            for (int i = 0; i < je.Length; i++)
                if (je[i] == 1 && bl[i].Crc != null)
                    bl[i].Summen.Add(bl[i].Crc);
                else
                    for (int k = 0; k < je[i]; k++)
                        bl[i].Summen.Add(su[q++]);
            if (l.Byte() != 0)
                throw Kaputt("StreamsInfo");
            return bl;
        }

        static List<Eintrag> Kopf(FileStream f, out List<Block> bloecke)
        {
            var a = Voll(f, 0, 32);
            if (a[0] != '7' || a[1] != 'z' || a[2] != 0xBC || a[3] != 0xAF || a[4] != 0x27 || a[5] != 0x1C)
                throw Kaputt("kein 7z");
            long ort = BitConverter.ToInt64(a, 12),
                n = BitConverter.ToInt64(a, 20);
            if (ort < 0 || n <= 0 || n > 16 << 20 || ort > f.Length - 32 - n)
                throw Kaputt("Kopf fehlt");
            var k = Voll(f, 32 + ort, (int)n);
            if (Crc.Von(k) != BitConverter.ToUInt32(a, 28))
                throw Kaputt("Kopf beschaedigt");
            var l = new Leser(k);
            int t = l.Byte();
            for (int i = 0; t == 23; i++)
            {
                if (i > 3)
                    throw Kaputt("Kopf");
                var b = Bloecke(l).Single();
                if (b.Ganz > 64 << 20)
                    throw Kaputt("Kopf zu gross");
                var m = new MemoryStream();
                Strom(f, b, (d, p, z) => m.Write(d, p, z), CancellationToken.None);
                k = m.ToArray();
                if (b.Crc != null && Crc.Von(k) != b.Crc)
                    throw Kaputt("Kopf beschaedigt");
                l = new Leser(k);
                t = l.Byte();
            }
            if (t != 1)
                throw Kaputt("Kopf");
            bloecke = new List<Block>();
            t = l.Byte();
            if (t == 4)
            {
                bloecke = Bloecke(l);
                t = l.Byte();
            }
            if (t != 5)
                throw Kaputt("Dateiliste");
            int zahl = l.Anzahl();
            var e = Enumerable.Range(0, zahl).Select(i => new Eintrag()).ToList();
            var leer = new bool[zahl];
            bool[] leerdatei = null;
            while ((t = l.Byte()) != 0)
            {
                var s = l.Stueck(l.Zahl());
                if (t == 14)
                    leer = s.Bits(zahl);
                else if (t == 15)
                    leerdatei = s.Bits(leer.Count(x => x));
                else if (t == 17)
                {
                    if (s.Byte() != 0)
                        throw Kaputt("extern");
                    foreach (var x in e)
                    {
                        var b = new StringBuilder();
                        for (; ; )
                        {
                            int c = s.Byte() | s.Byte() << 8;
                            if (c == 0)
                                break;
                            b.Append((char)c);
                        }
                        x.Name = b.ToString();
                    }
                }
                else if (t == 20)
                {
                    var da = s.BitsOderAlle(zahl);
                    if (s.Byte() != 0)
                        throw Kaputt("extern");
                    for (int i = 0; i < zahl; i++)
                        if (da[i])
                        {
                            var z = s.U64();
                            if (z < 2650467743999999999)
                                e[i].Zeit = DateTime.FromFileTimeUtc((long)z);
                        }
                }
            }
            int nr = 0;
            for (int i = 0; i < zahl; i++)
                if (e[i].Leer = leer[i])
                    e[i].Ordner = leerdatei == null || !leerdatei[nr++];
            var voll = e.Where((x, i) => !leer[i]).ToList();
            var gr = bloecke.SelectMany(b => b.Dateien.Zip(b.Summen, (g, c) => new { g, c })).ToList();
            if (gr.Count != voll.Count)
                throw Kaputt("Dateiliste");
            for (int i = 0; i < gr.Count; i++)
            {
                voll[i].Groesse = gr[i].g;
                voll[i].Crc = gr[i].c;
            }
            return e;
        }

        static byte[] Voll(FileStream f, long ab, int n)
        {
            f.Position = ab;
            var b = new byte[n];
            for (int k, p = 0; p < n; p += k)
                if ((k = f.Read(b, p, n - p)) <= 0)
                    throw Kaputt("zu kurz");
            return b;
        }

        static void Strom(FileStream f, Block b, Action<byte[], int, int> ziel, CancellationToken ct)
        {
            f.Position = b.Ab;
            var t = b.Teile[0];
            bool bcj = b.Teile.Count == 2 && b.Teile[1].Verfahren == 0x03030103;
            if (b.Teile.Count > (bcj ? 2 : 1))
                throw Kaputt("Verfahren");
            if (!bcj)
            {
                Eins(ziel);
                return;
            }
            if (b.Ganz > 64 << 20)
                throw Kaputt("BCJ zu gross");
            var m = new MemoryStream();
            Eins((d, p, n) => m.Write(d, p, n));
            var a = m.ToArray();
            Bcj(a);
            ziel(a, 0, a.Length);
            void Eins(Action<byte[], int, int> z)
            {
                if (t.Verfahren == 0x21 && t.Werte.Length == 1)
                    Lzma.Lzma2(f, b.Gepackt, t.Werte[0], b.Groessen[0], z, ct);
                else if (t.Verfahren == 0x030101 && t.Werte.Length == 5 && b.Gepackt <= 64 << 20)
                    Lzma.Roh(Voll(f, b.Ab, (int)b.Gepackt), t.Werte, b.Groessen[0], z);
                else
                    throw Kaputt("Verfahren " + t.Verfahren.ToString("x"));
            }
        }

        public static void Auspacken(string archiv, string ziel, Func<string, string> waehlen, Action<long> melden, CancellationToken ct)
        {
            using (var f = new FileStream(archiv, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            {
                var e = Kopf(f, out var bloecke);
                foreach (var x in e.Where(x => x.Ordner))
                {
                    var n = Ziel(x.Name);
                    if (n != null)
                        Directory.CreateDirectory(n);
                }
                var voll = new Queue<Eintrag>(e.Where(x => !x.Leer));
                foreach (var x in e.Where(x => !x.Ordner && x.Groesse == 0))
                {
                    var n = Ziel(x.Name);
                    if (n != null)
                        File.WriteAllBytes(n, new byte[0]);
                }
                long summe = 0;
                foreach (var b in bloecke)
                {
                    var dran = new Queue<Eintrag>(b.Dateien.Select(x => voll.Dequeue()).Where(x => x.Groesse > 0).ToList());
                    Eintrag jetzt = null;
                    FileStream aus = null;
                    long rest = 0;
                    uint crc = 0;
                    try
                    {
                        Strom(
                            f,
                            b,
                            (d, p, n) =>
                            {
                                while (n > 0)
                                {
                                    if (jetzt == null)
                                    {
                                        if (dran.Count == 0)
                                            throw Kaputt("zu viele Daten");
                                        jetzt = dran.Dequeue();
                                        rest = jetzt.Groesse;
                                        crc = 0;
                                        var z = Ziel(jetzt.Name);
                                        if (z != null)
                                            aus = Platz(z, rest);
                                    }
                                    int k = (int)Math.Min(n, rest);
                                    crc = Crc.Weiter(crc, d, p, k);
                                    aus?.Write(d, p, k);
                                    p += k;
                                    n -= k;
                                    rest -= k;
                                    summe += k;
                                    if (rest > 0)
                                        continue;
                                    if (jetzt.Crc != null && crc != jetzt.Crc)
                                        throw Kaputt("Pruefsumme " + jetzt.Name);
                                    if (aus != null)
                                    {
                                        var name = aus.Name;
                                        aus.Dispose();
                                        aus = null;
                                        if (jetzt.Zeit != null)
                                            File.SetLastWriteTimeUtc(name, jetzt.Zeit.Value);
                                    }
                                    jetzt = null;
                                }
                                melden?.Invoke(summe);
                            },
                            ct
                        );
                        if (jetzt != null || dran.Count > 0)
                            throw Kaputt("zu wenig Daten");
                    }
                    finally
                    {
                        aus?.Dispose();
                    }
                }
            }
            string Ziel(string name)
            {
                var n = waehlen == null ? name : waehlen(name);
                if (n == null)
                    return null;
                n = Ancaria.Kern.Quellen.PaketInhalt.Sauber(n);
                return n.Length == 0 ? null : Path.Combine(ziel, n.Replace('/', '\\'));
            }
        }

        internal static FileStream Platz(string pfad, long groesse)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(pfad));
            if (File.Exists(pfad))
            {
                var a = File.GetAttributes(pfad);
                if ((a & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(pfad, a & ~FileAttributes.ReadOnly);
            }
            var f = new FileStream(pfad, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16);
            try
            {
                f.SetLength(groesse);
                return f;
            }
            catch
            {
                f.Dispose();
                throw;
            }
        }

        static void Bcj(byte[] d)
        {
            bool Rand(byte b) => b == 0 || b == 255;
            bool[] erlaubt = { true, true, true, false, true, false, false, false };
            int[] stelle = { 0, 1, 2, 2, 3, 3, 3, 3 };
            if (d.Length < 5)
                return;
            int maske = 0,
                p = 0;
            long vor = -1;
            for (; ; )
            {
                while (p < d.Length - 4 && (d[p] & 0xFE) != 0xE8)
                    p++;
                if (p >= d.Length - 4)
                    return;
                long weg = p - vor;
                if (weg > 3)
                    maske = 0;
                else
                {
                    maske = maske << (int)weg - 1 & 7;
                    if (maske != 0 && (!erlaubt[maske] || Rand(d[p + 4 - stelle[maske]])))
                    {
                        vor = p;
                        maske = maske << 1 & 7 | 1;
                        p++;
                        continue;
                    }
                }
                vor = p;
                if (!Rand(d[p + 4]))
                {
                    maske = maske << 1 & 7 | 1;
                    p++;
                    continue;
                }
                uint q = BitConverter.ToUInt32(d, p + 1),
                    z;
                for (; ; )
                {
                    z = q - (uint)(p + 5);
                    if (maske == 0)
                        break;
                    int i = stelle[maske] * 8;
                    if (!Rand((byte)(z >> 24 - i)))
                        break;
                    q = z ^ (1u << 32 - i) - 1;
                }
                d[p + 4] = (byte)((z >> 24 & 1) != 0 ? 255 : 0);
                d[p + 3] = (byte)(z >> 16);
                d[p + 2] = (byte)(z >> 8);
                d[p + 1] = (byte)z;
                p += 5;
            }
        }
    }

    static class Crc
    {
        static readonly uint[][] t = Tafeln();

        static uint[][] Tafeln()
        {
            var a = new uint[8][];
            for (int k = 0; k < 8; k++)
                a[k] = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1;
                a[0][i] = c;
            }
            for (int i = 0; i < 256; i++)
            for (int k = 1; k < 8; k++)
                a[k][i] = a[k - 1][i] >> 8 ^ a[0][a[k - 1][i] & 255];
            return a;
        }

        public static uint Von(byte[] d) => Weiter(0, d, 0, d.Length);

        public static unsafe uint Weiter(uint c, byte[] d, int p, int n)
        {
            c = ~c;
            uint[] a = t[0],
                b = t[1],
                e = t[2],
                f = t[3],
                g = t[4],
                h = t[5],
                i = t[6],
                j = t[7];
            fixed (byte* q = d)
            {
                byte* s = q + p;
                for (; n >= 8; n -= 8, s += 8)
                {
                    uint x = *(uint*)s ^ c,
                        y = *(uint*)(s + 4);
                    c =
                        j[x & 255]
                        ^ i[x >> 8 & 255]
                        ^ h[x >> 16 & 255]
                        ^ g[x >> 24]
                        ^ f[y & 255]
                        ^ e[y >> 8 & 255]
                        ^ b[y >> 16 & 255]
                        ^ a[y >> 24];
                }
                for (; n > 0; n--, s++)
                    c = a[(c ^ *s) & 255] ^ c >> 8;
            }
            return ~c;
        }
    }
}
