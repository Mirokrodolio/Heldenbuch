using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public static class Karten
    {
        const int Kopf = 0x118,
            Satz = 0x50,
            Seite = 256,
            Anzahl = 17866;
        const string Tmp = @"PAK\TEXTURE.TMP",
            Leer = "MINIMAP067091.TGA";
        static readonly int[][] Fehlend = new[] { new[] { 36, 28 } }
            .Concat(from x in new[] { 67, 68, 69, 70 } from y in new[] { 87, 88, 89 } select new[] { x, y })
            .ToArray();

        static uint U(byte[] b, int o) => BitConverter.ToUInt32(b, o);

        static int I(byte[] b, int o) => BitConverter.ToInt32(b, o);

        static int K(byte[] b, int o) => BitConverter.ToUInt16(b, o);

        static int V(byte[] b, int o) => BitConverter.ToInt16(b, o);

        static int T3(int a, int b) => a >= 0 ? a / b : -((b - 1 - a) / b);

        static string Name(int x, int y) => $"MINIMAP{x:000}{y:000}.TGA";

        sealed class Pak : IDisposable
        {
            readonly FileStream f;
            readonly byte[] idx;
            public readonly uint N;
            static readonly byte[] nichts = new byte[0];

            public Pak(string p, uint anzahl = 0)
            {
                f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
                N = anzahl > 0 ? anzahl : U(Hole(0, 8), 4);
                if (0x100 + 12L * N > f.Length)
                    throw new InvalidDataException(Path.GetFileName(p));
                idx = Hole(0x100, 12 * (int)N);
            }

            public byte[] Hole(long ort, int n)
            {
                f.Position = ort;
                var b = new byte[n];
                int da = 0,
                    z;
                while (da < n && (z = f.Read(b, da, n - da)) > 0)
                    da += z;
                if (da < n)
                    Array.Resize(ref b, da);
                return b;
            }

            public byte[] Lies(uint i, int laenge = 0)
            {
                if (i == 0 || i >= N)
                    return nichts;
                uint o = U(idx, 12 * (int)i + 4),
                    z = U(idx, 12 * (int)i + 8);
                if (o == 0 || z == 0)
                    return nichts;
                if (z > f.Length)
                    throw new InvalidDataException(Path.GetFileName(f.Name));
                return Hole(o, laenge > 0 ? laenge : (int)z);
            }

            public void Dispose() => f?.Dispose();
        }

        sealed class Bild
        {
            public int B,
                H;
            public ushort[] P;
        }

        sealed class Ding
        {
            public int Links = int.MaxValue,
                Oben = int.MaxValue,
                Rechts = int.MinValue,
                Unten = int.MinValue;
            public readonly List<KeyValuePair<long, double[]>> Punkte = new List<KeyValuePair<long, double[]>>();
        }

        struct Zelle
        {
            public int U,
                V;
            public uint Boden,
                Kette,
                Ueber;
        }

        sealed class Welt : IDisposable
        {
            readonly List<Pak> alle = new List<Pak>();
            readonly Pak tex,
                kacheln,
                dinge,
                gfx,
                mixed,
                stat,
                floor;
            readonly FileStream wld;
            readonly Dictionary<uint, Bild> bilder = new Dictionary<uint, Bild>();
            readonly Dictionary<uint, int[]> mini = new Dictionary<uint, int[]>();
            readonly Dictionary<uint, Ding> klein = new Dictionary<uint, Ding>();
            readonly Dictionary<long, byte[]> zellen = new Dictionary<long, byte[]>();
            public readonly Dictionary<long, uint> Sektoren = new Dictionary<long, uint>();

            public static long Ort(int x, int y) => (long)x << 32 | (uint)y;

            public Welt(Bau b)
            {
                try
                {
                    Pak P(string d, uint n = 0)
                    {
                        var p = new Pak(b.Pfad(d), n);
                        alle.Add(p);
                        return p;
                    }
                    tex = P(@"PAK\TEXTURE.PAK");
                    kacheln = P(@"PAK\Tiles.pak");
                    dinge = P(@"PAK\Items.pak");
                    gfx = P(@"PAK\GFX.PAK", 65536);
                    mixed = P(@"PAK\MIXED.PAK");
                    stat = P(@"World\Static.PAK");
                    floor = P(@"World\Floor.PAK");
                    wld = new FileStream(b.Pfad(@"World\Sectors.wld"), FileMode.Open, FileAccess.Read, FileShare.Read);
                    var d2 = b.Lesen(@"World\Sectors.key");
                    int n2 = I(d2, 4);
                    for (int i = 0; i < n2; i++)
                    {
                        int o = 256 + 512 * i;
                        Sektoren[
                            Ort(T3((int)((I(d2, o + 0x3C) + 25) / 53.66563034), 64), T3((int)((I(d2, o + 0x40) + 25) / 53.66563034), 64))
                        ] = U(d2, o + 0x5C);
                    }
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            public void Dispose()
            {
                foreach (var p in alle)
                    p.Dispose();
                wld?.Dispose();
            }

            IEnumerable<Zelle> Zellen(int links, int rechts, int oben, int unten)
            {
                for (int v = T3(oben, 2); v <= T3(unten, 2); v++)
                for (int u = T3(links, 4); u <= T3(rechts, 4); u++)
                {
                    if (((u + v) & 1) != 0)
                        continue;
                    int tx = (u + v) / 2,
                        ty = (v - u) / 2;
                    var c = Ort(tx >> 6, ty >> 6);
                    if (!zellen.TryGetValue(c, out var d))
                    {
                        if (Sektoren.TryGetValue(c, out var wo))
                        {
                            d = new byte[131072];
                            wld.Position = wo;
                            int da = 0,
                                z;
                            while (da < d.Length && (z = wld.Read(d, da, d.Length - da)) > 0)
                                da += z;
                            if (da < d.Length)
                                throw new InvalidDataException("Sectors.wld");
                        }
                        zellen[c] = d;
                    }
                    if (d == null)
                        continue;
                    int o = 32 * (64 * (ty & 63) + (tx & 63));
                    yield return new Zelle
                    {
                        U = u,
                        V = v,
                        Boden = U(d, o + 4),
                        Kette = U(d, o + 8),
                        Ueber = U(d, o + 16),
                    };
                }
            }

            Bild Textur(uint nr)
            {
                if (bilder.TryGetValue(nr, out var r))
                    return r;
                var d = tex.Lies(nr, 80);
                int b = K(d, 32),
                    h = K(d, 34),
                    art = d[36],
                    laenge = I(d, 37),
                    n = b * h,
                    i = 80;
                var p = new ushort[n];
                d = tex.Lies(nr, 80 + (art == 3 ? laenge : 2 * n));
                if (art != 3)
                    for (int j = 0; j < n; j++)
                        p[j] = BitConverter.ToUInt16(d, 80 + 2 * j);
                else
                    for (int j = 0; j < n && i < d.Length; )
                    {
                        int c = d[i++],
                            k = c & 0x7F;
                        if (k == 0x7F)
                        {
                            k = K(d, i);
                            i += 2;
                        }
                        if (k == 0)
                            break;
                        bool gleich = (c & 0x80) != 0;
                        for (int q = 0; q < k; q++, j++)
                        {
                            if (j < n)
                                p[j] = BitConverter.ToUInt16(d, i);
                            if (!gleich)
                                i += 2;
                        }
                        if (gleich)
                            i += 2;
                    }
                return bilder[nr] = new Bild
                {
                    B = b,
                    H = h,
                    P = p,
                };
            }

            int[] Kachel(uint nr)
            {
                if (mini.TryGetValue(nr, out var r))
                    return r;
                r = new int[160];
                var d = kacheln.Lies(nr);
                if (d.Length > 0)
                {
                    var t = Textur(U(d, 32));
                    int teil = I(d, 36),
                        reihe = teil / 2,
                        ex = 104 * (teil % 2) + 52 * (reihe % 2) + 2,
                        ey = 25 * reihe + 1;
                    for (int y = 0; y < 48; y++)
                    {
                        int halb = y < 24 ? 2 * (y + 1) : 2 * (48 - y);
                        for (int x = 48 - halb; x < 48 + halb; x++)
                            if (ex + x < t.B && ey + y < t.H)
                            {
                                int v = t.P[(ey + y) * t.B + ex + x],
                                    z = 5 * (y / 12 * 8 + x / 12);
                                r[z]++;
                                r[z + 1] += v >> 8 & 15;
                                r[z + 2] += v >> 4 & 15;
                                r[z + 3] += v & 15;
                                r[z + 4] += v >> 12;
                            }
                    }
                }
                return mini[nr] = r;
            }

            Ding Objekt(uint art)
            {
                if (klein.TryGetValue(art, out var r))
                    return r;
                var d = dinge.Lies(art);
                uint nr = d.Length >= 256 && d[0xB2] != 0 ? U(d, 0x2C) : 0;
                r = new Ding();
                var g = new Dictionary<long, double[]>();
                var liste = r.Punkte;
                void Punkt(int x, int y, double a, double ro, double gr, double bl)
                {
                    x >>= 2;
                    y >>= 2;
                    var c = Ort(x, y);
                    if (!g.TryGetValue(c, out var z))
                    {
                        g[c] = z = new double[4];
                        liste.Add(new KeyValuePair<long, double[]>(c, z));
                        r.Links = Math.Min(r.Links, x);
                        r.Rechts = Math.Max(r.Rechts, x);
                        r.Oben = Math.Min(r.Oben, y);
                        r.Unten = Math.Max(r.Unten, y);
                    }
                    z[0] += a;
                    z[1] += a * ro;
                    z[2] += a * gr;
                    z[3] += a * bl;
                }
                var m = nr != 0 && nr < mixed.N ? mixed.Lies(nr) : new byte[0];
                if (m.Length >= 16 && U(m, 0) != 0)
                    for (int i = 0; i < I(m, 0); i++)
                    {
                        int o = 16 + 64 * i;
                        if (o + 64 > m.Length)
                            break;
                        int re = K(m, o + 36),
                            un = K(m, o + 38),
                            li = V(m, o + 40),
                            ob = V(m, o + 42);
                        double u0 = BitConverter.ToSingle(m, o + 48),
                            v0 = BitConverter.ToSingle(m, o + 52),
                            u1 = BitConverter.ToSingle(m, o + 56),
                            v1 = BitConverter.ToSingle(m, o + 60);
                        var t = Textur(U(m, o + 32));
                        for (int y = ob; y < un; y++)
                        {
                            int qy = (int)((v0 + (v1 - v0) * (y - ob + 0.5) / (un - ob)) * t.H);
                            for (int x = li; x < re; x++)
                            {
                                int v = t.P[qy * t.B + (int)((u0 + (u1 - u0) * (x - li + 0.5) / (re - li)) * t.B)];
                                if (v >> 12 != 0)
                                    Punkt(x, y, (v >> 12) / 15.0, (v >> 8 & 15) / 15.0, (v >> 4 & 15) / 15.0, (v & 15) / 15.0);
                            }
                        }
                    }
                else if (nr != 0 && (d = gfx.Lies(nr)).Length > 26 && Encoding.ASCII.GetString(d, 0, 9) == "GraphiMix")
                {
                    int h = K(d, 20),
                        ax = V(d, 22),
                        ay = V(d, 24),
                        o = 26;
                    for (int y = 0; y < h; y++)
                    {
                        int ende = o + 2 + K(d, o),
                            x = 0;
                        o += 2;
                        while (o < ende)
                        {
                            int c = d[o++];
                            if (c < 128)
                            {
                                x += c;
                                continue;
                            }
                            for (c &= 127; c > 0; c--, o += 2, x++)
                            {
                                int v = K(d, o);
                                Punkt(x - ax, y - ay, 1.0, (v >> 11) / 31.0, (v >> 5 & 63) / 63.0, (v & 31) / 31.0);
                            }
                        }
                        o = ende;
                    }
                }
                return klein[art] = liste.Count > 0 ? r : null;
            }

            public double[] Rechnen(int sx, int sy)
            {
                int x0 = 256 * (sx - sy) - 256,
                    y0 = 128 * (sx + sy),
                    n = Seite * Seite;
                var farbe = new double[3 * n];
                var menge = new int[n];
                var k = new double[128];
                foreach (var c in Zellen(x0 - 4, x0 + Seite + 4, y0 - 4, y0 + Seite))
                {
                    var z = Kachel(c.Boden);
                    for (int i = 0; i < 32; i++)
                    {
                        k[4 * i] = z[5 * i];
                        for (int j = 1; j < 4; j++)
                            k[4 * i + j] = (double)z[5 * i + j] / Math.Max(1, z[5 * i]);
                    }
                    var ueber = c.Ueber;
                    for (int s = 0; s < 20; s++)
                    {
                        var f = floor.Lies(ueber);
                        if (f.Length < 16)
                            break;
                        int maske = K(f, 4),
                            bild = K(f, 6);
                        ueber = U(f, 12);
                        var M = Kachel((uint)maske);
                        var F = Kachel((uint)(bild != 0 ? bild : maske));
                        for (int i = 0; i < 32; i++)
                            if (M[5 * i] != 0)
                            {
                                double a = (double)M[5 * i + 4] / (15 * M[5 * i]);
                                for (int j = 1; j < 4; j++)
                                    k[4 * i + j] += ((double)F[5 * i + j] / Math.Max(1, F[5 * i]) - k[4 * i + j]) * a;
                            }
                    }
                    for (int i = 0; i < 32; i++)
                    {
                        int x = c.U * 4 - 4 + i % 8 - x0,
                            y = c.V * 2 + i / 8 - y0;
                        if (x < 0 || x >= Seite || y < 0 || y >= Seite || k[4 * i] == 0)
                            continue;
                        int o = y * Seite + x;
                        menge[o] += (int)k[4 * i];
                        for (int j = 0; j < 3; j++)
                            farbe[3 * o + j] += k[4 * i] * k[4 * i + j + 1] / 15;
                    }
                }
                for (int o = 0; o < n; o++)
                    if (menge[o] != 0)
                        for (int j = 0; j < 3; j++)
                            farbe[3 * o + j] /= menge[o];
                var g = new Dictionary<int, double[]>();
                foreach (var c in Zellen(x0 - 60, x0 + Seite + 60, y0 - 60, y0 + Seite + 110))
                {
                    var kette = c.Kette;
                    for (int s = 0; s < 64; s++)
                    {
                        var d = stat.Lies(kette);
                        if (d.Length < 64)
                            break;
                        var art = U(d, 4);
                        int px = (I(d, 14) >> 2) - 3 * x0,
                            py = (I(d, 18) >> 2) - 3 * y0;
                        kette = U(d, 0x1F);
                        var b = art != 0 ? Objekt(art) : null;
                        if (b == null || px + b.Rechts < 0 || py + b.Unten < 0 || px + b.Links >= 3 * Seite || py + b.Oben >= 3 * Seite)
                            continue;
                        g.Clear();
                        foreach (var p in b.Punkte)
                        {
                            int x = T3(px + (int)(p.Key >> 32), 3),
                                y = T3(py + (int)p.Key, 3);
                            if (x < 0 || x >= Seite || y < 0 || y >= Seite)
                                continue;
                            if (!g.TryGetValue(y * Seite + x, out var q))
                                g[y * Seite + x] = q = new double[4];
                            for (int j = 0; j < 4; j++)
                                q[j] += p.Value[j];
                        }
                        foreach (var p in g)
                        {
                            double a = 1 - p.Value[0] / 144;
                            for (int j = 0; j < 3; j++)
                                farbe[3 * p.Key + j] = farbe[3 * p.Key + j] * a + p.Value[j + 1] / 144;
                        }
                    }
                }
                return farbe;
            }
        }

        static readonly int[] Raster = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        static byte[] Tga(double[] farbe)
        {
            var z = new byte[18 + 3 * Seite * Seite];
            z[2] = 2;
            z[13] = z[15] = Seite >> 8;
            z[16] = 24;
            int o = 18;
            bool hell = false;
            for (int y = Seite - 1; y >= 0; y--)
            for (int x = 0; x < Seite; x++)
            for (int j = 2; j >= 0; j--)
            {
                double v = Math.Max(0.0, farbe[3 * (y * Seite + x) + j] * 255 - 16);
                int s = Math.Min(15, (int)(v / 17 + (Raster[(y & 3) * 4 + (x & 3)] + 0.5) / 16));
                z[o++] = (byte)(17 * s);
                hell |= s > 0;
            }
            return hell ? z : null;
        }

        public static void Reparieren(Bau b)
        {
            var d = b.Lesen(Tmp);
            Exception Fremd() => new InvalidDataException("TEXTURE.TMP");
            if (
                d.Length != Kopf + (Satz + 4) * Anzahl
                || I(d, 0) != 0x014C5854
                || I(d, 0x10) != Anzahl
                || I(d, 0x14) != Anzahl
                || I(d, 0x110) != Kopf + Satz * Anzahl
                || I(d, 8) != new FileInfo(b.Pfad(@"PAK\TEXTURE.PAK")).Length
            )
                throw Fremd();
            var nr = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Anzahl; i++)
            {
                int o = Kopf + Satz * i,
                    e = Array.IndexOf(d, (byte)0, o, 32);
                nr[Modelle.Latein.GetString(d, o, e < 0 ? 32 : e - o)] = i;
            }
            if (!nr.TryGetValue(Leer, out var leer))
                throw Fremd();
            int neu = Anzahl + Fehlend.Length,
                ende = Kopf + Satz * neu;
            var t = new byte[ende + 4 * neu];
            Buffer.BlockCopy(d, 0, t, 0, Kopf + Satz * Anzahl);
            Buffer.BlockCopy(d, Kopf + Satz * Anzahl, t, ende, 4 * Anzahl);
            foreach (var o in new[] { 0x10, 0x14 })
                BitConverter.GetBytes(neu).CopyTo(t, o);
            BitConverter.GetBytes(ende).CopyTo(t, 0x110);
            using (var w = new Welt(b))
            {
                if (
                    !w
                        .Sektoren.Keys.Where(k => !nr.ContainsKey(Name((int)(k >> 32), (int)k)))
                        .OrderBy(k => k)
                        .SequenceEqual(Fehlend.Select(f => Welt.Ort(f[0], f[1])))
                )
                    throw new InvalidDataException("Sectors.key");
                for (int i = 0; i < Fehlend.Length; i++)
                {
                    b.Halt.ThrowIfCancellationRequested();
                    var name = Name(Fehlend[i][0], Fehlend[i][1]);
                    int o = Kopf + Satz * (Anzahl + i);
                    Buffer.BlockCopy(d, Kopf + Satz * leer, t, o, Satz);
                    Array.Clear(t, o, 32);
                    Modelle.Latein.GetBytes(name).CopyTo(t, o);
                    Buffer.BlockCopy(d, Kopf + Satz * Anzahl + 4 * leer, t, ende + 4 * (Anzahl + i), 4);
                    var bild = Tga(w.Rechnen(Fehlend[i][0], Fehlend[i][1]));
                    if (bild != null)
                        b.Schreiben(@"PAK\" + name, bild);
                }
            }
            b.Schreiben(Tmp, t);
            b.Sagen(T.X("Kleine Karte war in der Skelettgruft weiß", "The small map was white in the skeleton crypt"));
        }
    }
}
