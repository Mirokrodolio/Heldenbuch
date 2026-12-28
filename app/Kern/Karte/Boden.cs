using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace Ancaria.Kern.Karte
{
    public sealed class Boden
    {
        public const byte Frei = 0,
            Voll = 1,
            Wasser = 2,
            Leer = 3;
        const int Felder = 64 * 64,
            Genug = 250;
        readonly string datei;
        readonly byte[] key;
        readonly Dictionary<int, int> satz = new Dictionary<int, int>();
        readonly ConcurrentDictionary<int, byte[]> da = new ConcurrentDictionary<int, byte[]>();

        public Boden(string spiel)
        {
            datei = Path.Combine(spiel, "World", "sectors.wldx");
            key = File.ReadAllBytes(Path.Combine(spiel, "World", "sectors.keyx"));
            if (key.Length < 256 || key[0] != 'W' || key[1] != 'L' || key[2] != 'K')
                throw new InvalidDataException("sectors.keyx");
            int n = BitConverter.ToInt32(key, 4);
            for (int i = 0; i < n && 256 + 768 * (i + 1) <= key.Length; i++)
                satz[BitConverter.ToInt32(key, 256 + 768 * i + 32)] = 256 + 768 * i;
        }

        public byte[] Sektor(int sx, int sy) =>
            sx < 0 || sy < 0 || sx > 99 || sy > 99 || !satz.TryGetValue(sy * 100 + sx, out int r)
                ? null
                : da.GetOrAdd(sy * 100 + sx, k => Lies(r));

        byte[] Lies(int r)
        {
            int anfang = BitConverter.ToInt32(key, r + 0xD4);
            var roh = new byte[anfang + Felder * 32];
            using (var f = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                f.Position = BitConverter.ToUInt32(key, r + 0xEC) + 2;
                using (var d = new DeflateStream(f, CompressionMode.Decompress))
                    for (int da = 0, n; da < roh.Length; da += n)
                        if ((n = d.Read(roh, da, roh.Length - da)) <= 0)
                            throw new InvalidDataException("sectors.wldx");
            }
            var z = new byte[Felder];
            for (int i = 0, o = anfang; i < Felder; i++, o += 32)
            {
                int gang = roh[o + 0x1F] & 15;
                z[i] =
                    (roh[o + 0x1E] & 8) == 0 && gang != 1 && gang != 2 ? Frei
                    : gang == 2 && roh[o + 0x1F] >> 4 == 9 ? Wasser
                    : Voll;
            }
            return z;
        }

        public byte Was(int x, int y)
        {
            var s = x < 0 || y < 0 ? null : Sektor(x >> 6, y >> 6);
            return s == null ? Leer : s[(y & 63) * 64 + (x & 63)];
        }

        public bool Naechstes(int x, int y, int weit, out int nx, out int ny)
        {
            nx = x;
            ny = y;
            if (Was(x, y) == Frei)
                return true;
            var eng = new HashSet<long>();
            long bw = long.MaxValue;
            for (int r = 1; r <= weit && (long)r * r <= bw; r++)
            for (int i = -r; i <= r; i++)
                foreach (var (a, b) in new[] { (i, -r), (i, r), (-r, i), (r, i) })
                {
                    long w = (long)a * a + b * b;
                    if (w >= bw || Was(x + a, y + b) != Frei || !Weitraeumig(x + a, y + b, eng))
                        continue;
                    bw = w;
                    nx = x + a;
                    ny = y + b;
                }
            return bw < long.MaxValue;
        }

        bool Weitraeumig(int x, int y, HashSet<long> eng)
        {
            long K(int a, int b) => (long)a << 32 | (uint)b;
            if (eng.Contains(K(x, y)))
                return false;
            var war = new HashSet<long> { K(x, y) };
            var q = new Queue<(int, int)>();
            q.Enqueue((x, y));
            while (q.Count > 0 && war.Count < Genug)
            {
                var (a, b) = q.Dequeue();
                foreach (var (c, d) in new[] { (a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1) })
                    if (Was(c, d) == Frei && war.Add(K(c, d)))
                        q.Enqueue((c, d));
            }
            if (war.Count >= Genug)
                return true;
            eng.UnionWith(war);
            return false;
        }
    }
}
