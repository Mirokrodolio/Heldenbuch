using System;
using System.IO;
using System.Threading;

namespace Ancaria.Kern.Armalion
{
    sealed unsafe class Lzma
    {
        const int Oben = 1 << 24;

        static InvalidDataException Kaputt() => new InvalidDataException("LZMA: beschaedigt");

        readonly byte[] buch;
        int ort;
        long gesamt;
        int geschrieben;
        readonly Action<byte[], int, int> ziel;
        int lc,
            lp,
            pb,
            zustand;
        uint r0,
            r1,
            r2,
            r3;
        uint spanne,
            wert;

        const int Passt = 0,
            Rep = Passt + 192,
            Rep0 = Rep + 12,
            Rep1 = Rep0 + 12,
            Rep2 = Rep1 + 12,
            Rep0Lang = Rep2 + 12,
            Fach = Rep0Lang + 192,
            Fern = Fach + 256,
            Naeh = Fern + 128,
            Laenge = Naeh + 16,
            LaengeRep = Laenge + 514,
            Zeichen = LaengeRep + 514;
        ushort[] wk = new ushort[Zeichen];

        Lzma(long groesse, Action<byte[], int, int> z)
        {
            buch = new byte[groesse];
            ziel = z;
        }

        void Werte(int d)
        {
            if (d >= 225)
                throw Kaputt();
            lc = d % 9;
            d /= 9;
            lp = d % 5;
            pb = d / 5;
            int n = Zeichen + (0x300 << lc + lp);
            if (wk.Length != n)
                wk = new ushort[n];
        }

        void Frisch()
        {
            for (int i = 0; i < wk.Length; i++)
                wk[i] = 1024;
            zustand = 0;
            r0 = r1 = r2 = r3 = 0;
        }

        void Weg()
        {
            if (ort > geschrieben)
                ziel(buch, geschrieben, ort - geschrieben);
            geschrieben = ort;
            if (ort == buch.Length)
                ort = geschrieben = 0;
        }

        public static void Roh(byte[] d, byte[] werte, long groesse, Action<byte[], int, int> ziel)
        {
            var l = new Lzma(Math.Max(1 << 12, Math.Min(BitConverter.ToUInt32(werte, 1), Math.Max(1 << 12, groesse))), ziel);
            l.Werte(werte[0]);
            l.Frisch();
            l.Los(d, 0, d.Length, groesse);
            l.Weg();
        }

        public static void Lzma2(Stream s, long gepackt, byte wb, long groesse, Action<byte[], int, int> ziel, CancellationToken ct)
        {
            if (wb > 36)
                throw Kaputt();
            long gr = (2L | wb & 1) << wb / 2 + 11;
            if (gr > 1L << 28)
                throw Kaputt();
            var l = new Lzma(gr, ziel);
            var d = new byte[1 << 16];
            var k = new byte[6];
            bool werte = false,
                buchda = false;
            long aus = 0;
            void Lies(byte[] b, int ab, int n)
            {
                gepackt -= n;
                if (gepackt < 0)
                    throw Kaputt();
                for (int x; n > 0; ab += x, n -= x)
                    if ((x = s.Read(b, ab, n)) <= 0)
                        throw new EndOfStreamException();
            }
            for (; ; )
            {
                ct.ThrowIfCancellationRequested();
                Lies(k, 0, 1);
                int c = k[0];
                if (c == 0)
                    break;
                if (c < 0x80)
                {
                    if (c > 2)
                        throw Kaputt();
                    if (c == 1)
                    {
                        buchda = true;
                        l.gesamt = 0;
                    }
                    else if (!buchda)
                        throw Kaputt();
                    Lies(k, 1, 2);
                    int n = (k[1] << 8 | k[2]) + 1;
                    aus += n;
                    Lies(d, 0, n);
                    for (int p = 0; p < n; )
                    {
                        int m = Math.Min(n - p, l.buch.Length - l.ort);
                        Buffer.BlockCopy(d, p, l.buch, l.ort, m);
                        p += m;
                        l.ort += m;
                        l.gesamt += m;
                        if (l.ort == l.buch.Length)
                            l.Weg();
                    }
                }
                else
                {
                    Lies(k, 1, 4);
                    int art = c >> 5 & 3;
                    long n = ((c & 31) << 16 | k[1] << 8 | k[2]) + 1;
                    int ein = (k[3] << 8 | k[4]) + 1;
                    aus += n;
                    if (art == 3)
                    {
                        buchda = true;
                        l.gesamt = 0;
                    }
                    else if (!buchda)
                        throw Kaputt();
                    if (art >= 2)
                    {
                        Lies(k, 5, 1);
                        l.Werte(k[5]);
                        if (l.lc + l.lp > 4)
                            throw Kaputt();
                        werte = true;
                    }
                    else if (!werte)
                        throw Kaputt();
                    if (art >= 1)
                        l.Frisch();
                    Lies(d, 0, ein);
                    l.Los(d, 0, ein, n);
                }
                if (aus > groesse)
                    throw Kaputt();
            }
            l.Weg();
            if (aus != groesse)
                throw Kaputt();
        }

        void Los(byte[] daten, int ab, int bis, long menge)
        {
            if (bis - ab < 5 || daten[ab] != 0)
                throw Kaputt();
            fixed (byte* q = daten)
            fixed (ushort* w = wk)
            fixed (byte* bu = buch)
            {
                byte* s = q + ab + 5,
                    e = q + bis;
                spanne = uint.MaxValue;
                wert = (uint)(q[ab + 1] << 24 | q[ab + 2] << 16 | q[ab + 3] << 8 | q[ab + 4]);
                int posmaske = (1 << pb) - 1,
                    lpmaske = (1 << lp) - 1,
                    z = zustand,
                    o = ort,
                    gross = buch.Length;
                long g = gesamt,
                    rest = menge;
                uint a0 = r0,
                    a1 = r1,
                    a2 = r2,
                    a3 = r3;
                while (rest > 0)
                {
                    int ps = (int)g & posmaske;
                    if (Bit(w + Passt + (z << 4) + ps, ref s, e) == 0)
                    {
                        int vor = g == 0 ? 0 : bu[o == 0 ? gross - 1 : o - 1];
                        ushort* l = w + Zeichen + 0x300 * ((((int)g & lpmaske) << lc) + (vor >> 8 - lc));
                        uint n = 1;
                        if (z >= 7)
                        {
                            long x = o - (long)a0 - 1;
                            if (x < 0)
                                x += gross;
                            uint m = bu[x];
                            do
                            {
                                uint b = m >> 7 & 1;
                                m <<= 1;
                                uint t = Bit(l + ((1 + b) << 8) + n, ref s, e);
                                n = n << 1 | t;
                                if (b != t)
                                    break;
                            } while (n < 256);
                        }
                        while (n < 256)
                            n = n << 1 | Bit(l + n, ref s, e);
                        bu[o++] = (byte)n;
                        g++;
                        rest--;
                        z =
                            z < 4 ? 0
                            : z < 10 ? z - 3
                            : z - 6;
                        if (o == gross)
                        {
                            ort = o;
                            Weg();
                            o = 0;
                        }
                        continue;
                    }
                    int len;
                    if (Bit(w + Rep + z, ref s, e) != 0)
                    {
                        if (g == 0)
                            throw Kaputt();
                        if (Bit(w + Rep0 + z, ref s, e) == 0)
                        {
                            if (Bit(w + Rep0Lang + (z << 4) + ps, ref s, e) == 0)
                            {
                                if (a0 >= g || a0 >= gross)
                                    throw Kaputt();
                                z = z < 7 ? 9 : 11;
                                long x = o - (long)a0 - 1;
                                if (x < 0)
                                    x += gross;
                                bu[o++] = bu[x];
                                g++;
                                rest--;
                                if (o == gross)
                                {
                                    ort = o;
                                    Weg();
                                    o = 0;
                                }
                                continue;
                            }
                        }
                        else
                        {
                            uint d;
                            if (Bit(w + Rep1 + z, ref s, e) == 0)
                                d = a1;
                            else
                            {
                                if (Bit(w + Rep2 + z, ref s, e) == 0)
                                    d = a2;
                                else
                                {
                                    d = a3;
                                    a3 = a2;
                                }
                                a2 = a1;
                            }
                            a1 = a0;
                            a0 = d;
                        }
                        len = Lang(w + LaengeRep, ps, ref s, e);
                        z = z < 7 ? 8 : 11;
                    }
                    else
                    {
                        a3 = a2;
                        a2 = a1;
                        a1 = a0;
                        len = Lang(w + Laenge, ps, ref s, e);
                        z = z < 7 ? 7 : 10;
                        uint n = 1;
                        ushort* f = w + Fach + ((len < 6 ? len - 2 : 3) << 6);
                        for (int i = 0; i < 6; i++)
                            n = n << 1 | Bit(f + n, ref s, e);
                        n -= 64;
                        if (n < 4)
                            a0 = n;
                        else
                        {
                            int d = (int)(n >> 1) - 1;
                            a0 = (2 | n & 1) << d;
                            if (n < 14)
                            {
                                ushort* p = w + Fern + a0 - n;
                                uint m = 1;
                                for (int i = 0; i < d; i++)
                                {
                                    uint b = Bit(p + m, ref s, e);
                                    m = m << 1 | b;
                                    a0 |= b << i;
                                }
                            }
                            else
                            {
                                uint h = 0;
                                for (int i = 0; i < d - 4; i++)
                                {
                                    spanne >>= 1;
                                    wert -= spanne;
                                    uint t = 0 - (wert >> 31);
                                    wert += spanne & t;
                                    h = (h << 1) + t + 1;
                                    if (spanne < Oben)
                                    {
                                        if (s >= e)
                                            throw Kaputt();
                                        spanne <<= 8;
                                        wert = wert << 8 | *s++;
                                    }
                                }
                                a0 += h << 4;
                                uint m = 1;
                                for (int i = 0; i < 4; i++)
                                {
                                    uint b = Bit(w + Naeh + m, ref s, e);
                                    m = m << 1 | b;
                                    a0 |= b << i;
                                }
                                if (a0 == uint.MaxValue)
                                    throw Kaputt();
                            }
                        }
                    }
                    if (a0 >= g || a0 >= gross || len > rest)
                        throw Kaputt();
                    rest -= len;
                    g += len;
                    long v = o - (long)a0 - 1;
                    if (v < 0)
                        v += gross;
                    if (v + len <= gross && o + len < gross)
                    {
                        byte* von = bu + v,
                            nach = bu + o;
                        o += len;
                        if (a0 >= 8)
                        {
                            for (; len >= 8; len -= 8, von += 8, nach += 8)
                                *(ulong*)nach = *(ulong*)von;
                        }
                        for (; len > 0; len--)
                            *nach++ = *von++;
                    }
                    else
                        for (; len > 0; len--)
                        {
                            bu[o++] = bu[v++];
                            if (v == gross)
                                v = 0;
                            if (o == gross)
                            {
                                ort = o;
                                Weg();
                                o = 0;
                            }
                        }
                }
                zustand = z;
                ort = o;
                gesamt = g;
                r0 = a0;
                r1 = a1;
                r2 = a2;
                r3 = a3;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        uint Bit(ushort* p, ref byte* s, byte* e)
        {
            uint w = *p,
                grenze = (spanne >> 11) * w,
                b;
            if (wert < grenze)
            {
                spanne = grenze;
                *p = (ushort)(w + (2048 - w >> 5));
                b = 0;
            }
            else
            {
                spanne -= grenze;
                wert -= grenze;
                *p = (ushort)(w - (w >> 5));
                b = 1;
            }
            if (spanne < Oben)
            {
                if (s >= e)
                    throw Kaputt();
                spanne <<= 8;
                wert = wert << 8 | *s++;
            }
            return b;
        }

        int Lang(ushort* p, int ps, ref byte* s, byte* e)
        {
            uint n = 1;
            if (Bit(p, ref s, e) == 0)
            {
                p += 2 + (ps << 3);
                do n = n << 1 | Bit(p + n, ref s, e);
                while (n < 8);
                return (int)n - 8 + 2;
            }
            if (Bit(p + 1, ref s, e) == 0)
            {
                p += 130 + (ps << 3);
                do n = n << 1 | Bit(p + n, ref s, e);
                while (n < 8);
                return (int)n - 8 + 10;
            }
            p += 258;
            do n = n << 1 | Bit(p + n, ref s, e);
            while (n < 256);
            return (int)n - 256 + 18;
        }
    }
}
