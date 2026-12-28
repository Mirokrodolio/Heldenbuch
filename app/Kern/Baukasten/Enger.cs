using System;
using System.IO;
using System.Text;

namespace Ancaria.Kern.Baukasten
{
    sealed class Enger
    {
        const int N = 7,
            B = 20,
            Hoch = 40;
        readonly int[][] t = new int[N][];
        readonly int[] ix = new int[N],
            x = new int[N];
        readonly uint[] h = new uint[N];
        readonly int[] w = new int[N * (N + 1)];
        int c0 = 1,
            satz,
            pr = 2048;
        uint c4,
            c8,
            wort;
        static readonly int[] Str = new int[4096],
            Teil = new int[Hoch + 1];

        static Enger()
        {
            int p = 0;
            for (int d = -2047; d <= 2047; d++)
            {
                int v = Squash(d);
                for (int i = p; i <= v; i++)
                    Str[i] = d;
                p = v + 1;
            }
            for (int i = p; i < 4096; i++)
                Str[i] = 2047;
            for (int i = 0; i <= Hoch; i++)
                Teil[i] = 131072 / (2 * i + 3);
        }

        static readonly int[] Kurve =
        {
            1,
            2,
            3,
            6,
            10,
            16,
            27,
            45,
            73,
            120,
            194,
            310,
            488,
            747,
            1101,
            1546,
            2047,
            2549,
            2994,
            3348,
            3607,
            3785,
            3901,
            3975,
            4022,
            4050,
            4068,
            4079,
            4085,
            4089,
            4092,
            4093,
            4094,
        };

        static int Squash(int d)
        {
            if (d > 2047)
                return 4095;
            if (d < -2047)
                return 0;
            int r = d & 127;
            d = (d >> 7) + 16;
            return (Kurve[d] * (128 - r) + Kurve[d + 1] * r + 64) >> 7;
        }

        Enger(bool deutsch)
        {
            for (int i = 0; i < N; i++)
                t[i] = new int[1 << B];
            for (int i = 0; i < w.Length; i++)
                w[i] = 20000;
            Kontexte();
            Sage();
            foreach (var teil in deutsch ? new[] { "en", "de" } : new[] { "de", "en" })
            foreach (var b in Worte(teil))
                for (int i = 7; i >= 0; i--)
                    Lerne(b >> i & 1);
        }

        static byte[] Worte(string s)
        {
            using (var q = typeof(Enger).Assembly.GetManifestResourceStream("baukasten/teilworte.txt"))
            using (var r = new StreamReader(q, Encoding.UTF8))
            {
                var a = r.ReadToEnd().Replace("\r", "").Split(new[] { "\n====\n" }, StringSplitOptions.None);
                return Encoding.UTF8.GetBytes((s == "de" ? a[0] : a[1]).Replace('\n', '\0'));
            }
        }

        void Kontexte()
        {
            unchecked
            {
                h[0] = 0;
                h[1] = (c4 & 0xFF) * 0x2F0B4C47u + 1;
                h[2] = (c4 & 0xFFFF) * 0x9E3779B1u + 2;
                h[3] = (c4 & 0xFFFFFF) * 0x85EBCA6Bu + 3;
                h[4] = c4 * 0xC2B2AE35u + 4;
                h[5] = (c4 * 0x27D4EB2Fu ^ (c8 & 0xFFFF) * 0x165667B1u) + 5;
                h[6] = wort * 0x9E3779B1u + 6;
            }
        }

        void Sage()
        {
            int da = 0;
            for (int i = 0; i < N; i++)
            {
                unchecked
                {
                    uint k = (h[i] ^ (uint)c0 * 0x9E3779B1u) * 0x2545F491u;
                    k ^= k >> 15;
                    k *= 0x85EBCA6Bu;
                    ix[i] = (int)(k >> (32 - B));
                }
                int e = t[i][ix[i]];
                if (e == 0)
                    x[i] = 0;
                else
                {
                    da++;
                    x[i] = Str[(int)((uint)e >> 20)];
                }
            }
            satz = Math.Min(N, da) * N;
            long s = 0;
            for (int i = 0; i < N; i++)
                s += (long)w[satz + i] * x[i];
            pr = Math.Max(1, Math.Min(4095, Squash((int)(s >> 16))));
        }

        void Lerne(int bit)
        {
            int f = ((bit << 12) - pr) * 9;
            for (int i = 0; i < N; i++)
                w[satz + i] += (x[i] * f + 0x8000) >> 16;
            for (int i = 0; i < N; i++)
            {
                uint e = (uint)t[i][ix[i]];
                int n = (int)(e & 1023),
                    p = n == 0 ? 1 << 21 : (int)(e >> 10);
                p += (int)((long)((bit == 1 ? (1 << 22) - 1 : 0) - p) * Teil[n == 0 ? 0 : Math.Min(n, Hoch)] >> 16);
                t[i][ix[i]] = (int)((uint)p << 10 | (uint)Math.Min(n + 1, Hoch));
            }
            c0 = c0 << 1 | bit;
            if (c0 >= 256)
            {
                uint c = (uint)c0 & 0xFF;
                c0 = 1;
                c8 = c8 << 8 | c4 >> 24;
                c4 = c4 << 8 | c;
                unchecked
                {
                    wort =
                        c >= 'a' && c <= 'z' || c >= 128 ? (wort + c) * 0x2F0B4C47u
                        : c >= 'A' && c <= 'Z' ? (wort + c + 32) * 0x2F0B4C47u
                        : 0;
                }
                Kontexte();
            }
            Sage();
        }

        public static byte[] Packe(byte[] d, bool deutsch)
        {
            var m = new Enger(deutsch);
            var a = new MemoryStream();
            uint x1 = 0,
                x2 = 0xFFFFFFFF;
            foreach (var b in d)
                for (int i = 7; i >= 0; i--)
                {
                    int bit = b >> i & 1;
                    uint mitte = x1 + (uint)((ulong)(x2 - x1) * (uint)m.pr >> 12);
                    if (bit == 1)
                        x2 = mitte;
                    else
                        x1 = mitte + 1;
                    m.Lerne(bit);
                    while (((x1 ^ x2) & 0xFF000000) == 0)
                    {
                        a.WriteByte((byte)(x2 >> 24));
                        x1 <<= 8;
                        x2 = x2 << 8 | 255;
                    }
                }

            for (int n = 0; n <= 4; n++)
            {
                uint maske = n == 0 ? 0 : 0xFFFFFFFF << (32 - 8 * n),
                    v = n == 0 ? 0
                    : (x1 & maske) == x1 ? x1
                    : unchecked((x1 & maske) + (1u << (32 - 8 * n)));
                if (v >= x1 && v <= x2)
                {
                    for (int i = 0; i < n; i++)
                        a.WriteByte((byte)(v >> (24 - 8 * i)));
                    break;
                }
            }
            return a.ToArray();
        }

        public static byte[] Entpacke(byte[] d, int von, int laenge, bool deutsch)
        {
            var m = new Enger(deutsch);
            var r = new byte[laenge];
            uint x1 = 0,
                x2 = 0xFFFFFFFF,
                v = 0;
            int p = von;
            int Naechstes() => p < d.Length ? d[p++] : 0;
            for (int i = 0; i < 4; i++)
                v = v << 8 | (uint)Naechstes();
            for (int k = 0; k < laenge; k++)
            {
                int c = 0;
                for (int i = 0; i < 8; i++)
                {
                    uint mitte = x1 + (uint)((ulong)(x2 - x1) * (uint)m.pr >> 12);
                    int bit = v <= mitte ? 1 : 0;
                    if (bit == 1)
                        x2 = mitte;
                    else
                        x1 = mitte + 1;
                    m.Lerne(bit);
                    c = c << 1 | bit;
                    while (((x1 ^ x2) & 0xFF000000) == 0)
                    {
                        x1 <<= 8;
                        x2 = x2 << 8 | 255;
                        v = v << 8 | (uint)Naechstes();
                    }
                }
                r[k] = (byte)c;
            }
            return r;
        }
    }
}
