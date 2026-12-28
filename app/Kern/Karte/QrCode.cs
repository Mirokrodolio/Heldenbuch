using System;
using System.Collections.Generic;
using System.Text;

namespace Ancaria.Kern.Karte
{
    public static class QrCode
    {
        static readonly int[] KorrekturJeBlock = { 0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 };
        static readonly int[] Bloecke = { 0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
        static readonly int[][] Ausrichtung =
        {
            null,
            new int[0],
            new[] { 6, 18 },
            new[] { 6, 22 },
            new[] { 6, 26 },
            new[] { 6, 30 },
            new[] { 6, 34 },
            new[] { 6, 22, 38 },
            new[] { 6, 24, 42 },
            new[] { 6, 26, 46 },
            new[] { 6, 28, 50 },
        };

        public static bool[,] Erzeuge(string text)
        {
            byte[] daten = Encoding.UTF8.GetBytes(text);
            for (int v = 1; v <= 10; v++)
            {
                int platz = Codewoerter(v) - KorrekturJeBlock[v] * Bloecke[v],
                    laengenBits = v < 10 ? 8 : 16;
                if (4 + laengenBits + daten.Length * 8 <= platz * 8)
                    return Baue(v, daten, platz, laengenBits);
            }
            throw new ArgumentException(T.X("Der Text ist zu lang für den QR-Code.", "The text is too long for the QR code."));
        }

        static int Codewoerter(int v)
        {
            int n = (16 * v + 128) * v + 64;
            if (v >= 2)
            {
                int a = v / 7 + 2;
                n -= (25 * a - 10) * a - 55;
                if (v >= 7)
                    n -= 36;
            }
            return n / 8;
        }

        static bool[,] Baue(int v, byte[] daten, int platz, int laengenBits)
        {
            var bits = new List<bool>();
            void Haenge(int wert, int n)
            {
                for (int i = n - 1; i >= 0; i--)
                    bits.Add(((wert >> i) & 1) != 0);
            }
            Haenge(4, 4);
            Haenge(daten.Length, laengenBits);
            foreach (byte b in daten)
                Haenge(b, 8);
            Haenge(0, Math.Min(4, platz * 8 - bits.Count));
            while (bits.Count % 8 != 0)
                bits.Add(false);
            for (int f = 0xEC; bits.Count < platz * 8; f ^= 0xEC ^ 0x11)
                Haenge(f, 8);
            var worte = new byte[platz];
            for (int i = 0; i < bits.Count; i++)
                if (bits[i])
                    worte[i / 8] |= (byte)(0x80 >> (i % 8));

            int anzahl = Bloecke[v],
                ecc = KorrekturJeBlock[v],
                kurz = platz / anzahl,
                lange = platz % anzahl;
            var teiler = Teiler(ecc);
            var d = new byte[anzahl][];
            var k = new byte[anzahl][];
            for (int i = 0, p = 0; i < anzahl; i++)
            {
                int n = kurz + (i >= anzahl - lange ? 1 : 0);
                d[i] = new byte[n];
                Array.Copy(worte, p, d[i], 0, n);
                p += n;
                k[i] = Rest(d[i], teiler);
            }
            var alle = new List<byte>();
            for (int i = 0; i <= kurz; i++)
                foreach (var b in d)
                    if (i < b.Length)
                        alle.Add(b[i]);
            for (int i = 0; i < ecc; i++)
                foreach (var b in k)
                    alle.Add(b[i]);

            int g = 17 + 4 * v;
            var feld = new bool[g, g];
            var fest = new bool[g, g];
            void Setze(int x, int y, bool an)
            {
                feld[x, y] = an;
                fest[x, y] = true;
            }
            for (int i = 0; i < g; i++)
            {
                Setze(6, i, i % 2 == 0);
                Setze(i, 6, i % 2 == 0);
            }
            void Ecke(int mx, int my)
            {
                for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = mx + dx,
                        y = my + dy,
                        r = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    if (x >= 0 && x < g && y >= 0 && y < g)
                        Setze(x, y, r != 2 && r != 4);
                }
            }
            Ecke(3, 3);
            Ecke(g - 4, 3);
            Ecke(3, g - 4);
            var a = Ausrichtung[v];
            for (int i = 0; i < a.Length; i++)
            for (int j = 0; j < a.Length; j++)
            {
                if ((i == 0 && j == 0) || (i == 0 && j == a.Length - 1) || (i == a.Length - 1 && j == 0))
                    continue;
                for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    Setze(a[i] + dx, a[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
            }
            Format(feld, fest, g, 0);
            if (v >= 7)
            {
                int rest = v;
                for (int i = 0; i < 12; i++)
                    rest = (rest << 1) ^ ((rest >> 11) * 0x1F25);
                int wert = (v << 12) | rest;
                for (int i = 0; i < 18; i++)
                {
                    bool an = ((wert >> i) & 1) != 0;
                    int x = g - 11 + i % 3,
                        y = i / 3;
                    Setze(x, y, an);
                    Setze(y, x, an);
                }
            }

            int nr = 0;
            for (int rechts = g - 1; rechts >= 1; rechts -= 2)
            {
                if (rechts == 6)
                    rechts = 5;
                for (int s = 0; s < g; s++)
                for (int j = 0; j < 2; j++)
                {
                    int x = rechts - j;
                    bool hoch = ((rechts + 1) & 2) == 0;
                    int y = hoch ? g - 1 - s : s;
                    if (!fest[x, y] && nr < alle.Count * 8)
                    {
                        feld[x, y] = ((alle[nr / 8] >> (7 - nr % 8)) & 1) != 0;
                        nr++;
                    }
                }
            }

            bool[,] beste = null;
            int wenig = int.MaxValue;
            for (int m = 0; m < 8; m++)
            {
                var t = (bool[,])feld.Clone();
                for (int y = 0; y < g; y++)
                for (int x = 0; x < g; x++)
                    if (!fest[x, y] && Maske(m, x, y))
                        t[x, y] = !t[x, y];
                Format(t, fest, g, m);
                int s = Strafe(t, g);
                if (s < wenig)
                {
                    wenig = s;
                    beste = t;
                }
            }
            return beste;
        }

        static bool Maske(int m, int x, int y)
        {
            switch (m)
            {
                case 0:
                    return (x + y) % 2 == 0;
                case 1:
                    return y % 2 == 0;
                case 2:
                    return x % 3 == 0;
                case 3:
                    return (x + y) % 3 == 0;
                case 4:
                    return (x / 3 + y / 2) % 2 == 0;
                case 5:
                    return x * y % 2 + x * y % 3 == 0;
                case 6:
                    return (x * y % 2 + x * y % 3) % 2 == 0;
                default:
                    return ((x + y) % 2 + x * y % 3) % 2 == 0;
            }
        }

        static void Format(bool[,] t, bool[,] fest, int g, int maske)
        {
            int wert = maske,
                rest = wert;
            for (int i = 0; i < 10; i++)
                rest = (rest << 1) ^ ((rest >> 9) * 0x537);
            int b = ((wert << 10) | rest) ^ 0x5412;
            bool Bit(int i) => ((b >> i) & 1) != 0;
            void Setze(int x, int y, bool an)
            {
                t[x, y] = an;
                fest[x, y] = true;
            }
            for (int i = 0; i <= 5; i++)
                Setze(8, i, Bit(i));
            Setze(8, 7, Bit(6));
            Setze(8, 8, Bit(7));
            Setze(7, 8, Bit(8));
            for (int i = 9; i < 15; i++)
                Setze(14 - i, 8, Bit(i));
            for (int i = 0; i < 8; i++)
                Setze(g - 1 - i, 8, Bit(i));
            for (int i = 8; i < 15; i++)
                Setze(8, g - 15 + i, Bit(i));
            Setze(8, g - 8, true);
        }

        static int Strafe(bool[,] t, int g)
        {
            int s = 0,
                dunkel = 0;
            for (int q = 0; q < 2; q++)
            for (int a = 0; a < g; a++)
            {
                int lauf = 0;
                bool farbe = false;
                int muster = 0;
                for (int i = 0; i < g; i++)
                {
                    bool f = q == 0 ? t[i, a] : t[a, i];
                    if (i > 0 && f == farbe)
                    {
                        lauf++;
                        if (lauf == 5)
                            s += 3;
                        else if (lauf > 5)
                            s++;
                    }
                    else
                    {
                        lauf = 1;
                        farbe = f;
                    }
                    muster = ((muster << 1) | (f ? 1 : 0)) & 0x7FF;
                    if (i >= 10 && (muster == 0x5D0 || muster == 0x05D))
                        s += 40;
                }
            }
            for (int y = 0; y < g; y++)
            for (int x = 0; x < g; x++)
            {
                if (t[x, y])
                    dunkel++;
                if (x > 0 && y > 0 && t[x, y] == t[x - 1, y] && t[x, y] == t[x, y - 1] && t[x, y] == t[x - 1, y - 1])
                    s += 3;
            }
            return s + Math.Abs(dunkel * 20 - g * g * 10) / (g * g) * 10;
        }

        static byte Mal(byte x, byte y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return (byte)z;
        }

        static byte[] Teiler(int grad)
        {
            var r = new byte[grad];
            r[grad - 1] = 1;
            byte w = 1;
            for (int i = 0; i < grad; i++)
            {
                for (int j = 0; j < grad; j++)
                {
                    r[j] = Mal(r[j], w);
                    if (j + 1 < grad)
                        r[j] ^= r[j + 1];
                }
                w = Mal(w, 2);
            }
            return r;
        }

        static byte[] Rest(byte[] daten, byte[] teiler)
        {
            var r = new byte[teiler.Length];
            foreach (byte b in daten)
            {
                byte f = (byte)(b ^ r[0]);
                Array.Copy(r, 1, r, 0, r.Length - 1);
                r[r.Length - 1] = 0;
                for (int i = 0; i < r.Length; i++)
                    r[i] ^= Mal(teiler[i], f);
            }
            return r;
        }
    }
}
