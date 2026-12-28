using System;

namespace Ancaria.Kern.Netz
{
    internal static class ChaPoly
    {
        internal static uint L32(byte[] b, int i) => (uint)(b[i] | b[i + 1] << 8 | b[i + 2] << 16 | b[i + 3] << 24);

        internal static void S32(byte[] b, int i, uint v)
        {
            b[i] = (byte)v;
            b[i + 1] = (byte)(v >> 8);
            b[i + 2] = (byte)(v >> 16);
            b[i + 3] = (byte)(v >> 24);
        }

        static uint Rol(uint v, int n) => v << n | v >> (32 - n);

        static void Runden(uint[] x)
        {
            for (int i = 0; i < 10; i++)
            {
                Viertel(x, 0, 4, 8, 12);
                Viertel(x, 1, 5, 9, 13);
                Viertel(x, 2, 6, 10, 14);
                Viertel(x, 3, 7, 11, 15);
                Viertel(x, 0, 5, 10, 15);
                Viertel(x, 1, 6, 11, 12);
                Viertel(x, 2, 7, 8, 13);
                Viertel(x, 3, 4, 9, 14);
            }
        }

        static void Viertel(uint[] x, int a, int b, int c, int d)
        {
            uint A = x[a],
                B = x[b],
                C = x[c],
                D = x[d];
            A += B;
            D = Rol(D ^ A, 16);
            C += D;
            B = Rol(B ^ C, 12);
            A += B;
            D = Rol(D ^ A, 8);
            C += D;
            B = Rol(B ^ C, 7);
            x[a] = A;
            x[b] = B;
            x[c] = C;
            x[d] = D;
        }

        static void Anfang(uint[] x, byte[] schluessel)
        {
            x[0] = 0x61707865;
            x[1] = 0x3320646e;
            x[2] = 0x79622d32;
            x[3] = 0x6b206574;
            for (int i = 0; i < 8; i++)
                x[4 + i] = L32(schluessel, 4 * i);
        }

        internal static void Verschluesseln(byte[] schluessel, uint zaehler, byte[] nonce, byte[] p, int ab, int n)
        {
            var s = new uint[16];
            var x = new uint[16];
            Anfang(s, schluessel);
            s[12] = zaehler;
            s[13] = L32(nonce, 0);
            s[14] = L32(nonce, 4);
            s[15] = L32(nonce, 8);
            while (n > 0)
            {
                Array.Copy(s, x, 16);
                Runden(x);
                for (int i = 0; i < 16; i++)
                {
                    uint v = x[i] + s[i];
                    for (int k = 0; k < 4 && 4 * i + k < n; k++)
                        p[ab + 4 * i + k] ^= (byte)(v >> 8 * k);
                }
                ab += 64;
                n -= 64;
                s[12]++;
            }
        }

        internal static byte[] HCha(byte[] schluessel, byte[] ein, int ab)
        {
            var x = new uint[16];
            var aus = new byte[32];
            Anfang(x, schluessel);
            for (int i = 0; i < 4; i++)
                x[12 + i] = L32(ein, ab + 4 * i);
            Runden(x);
            for (int i = 0; i < 4; i++)
            {
                S32(aus, 4 * i, x[i]);
                S32(aus, 16 + 4 * i, x[12 + i]);
            }
            return aus;
        }

        internal sealed class Poly
        {
            readonly uint r0,
                r1,
                r2,
                r3,
                r4;
            uint h0,
                h1,
                h2,
                h3,
                h4;
            readonly uint[] zusatz = new uint[4];
            readonly byte[] rest = new byte[16];

            internal Poly(byte[] k)
            {
                r0 = L32(k, 0) & 0x3FFFFFF;
                r1 = L32(k, 3) >> 2 & 0x3FFFF03;
                r2 = L32(k, 6) >> 4 & 0x3FFC0FF;
                r3 = L32(k, 9) >> 6 & 0x3F03FFF;
                r4 = L32(k, 12) >> 8 & 0x00FFFFF;
                for (int i = 0; i < 4; i++)
                    zusatz[i] = L32(k, 16 + 4 * i);
            }

            void Block(byte[] m, int i, uint oben)
            {
                h0 += L32(m, i) & 0x3FFFFFF;
                h1 += L32(m, i + 3) >> 2 & 0x3FFFFFF;
                h2 += L32(m, i + 6) >> 4 & 0x3FFFFFF;
                h3 += L32(m, i + 9) >> 6;
                h4 += L32(m, i + 12) >> 8 | oben;
                uint s1 = r1 * 5,
                    s2 = r2 * 5,
                    s3 = r3 * 5,
                    s4 = r4 * 5;
                ulong d0 = (ulong)h0 * r0 + (ulong)h1 * s4 + (ulong)h2 * s3 + (ulong)h3 * s2 + (ulong)h4 * s1;
                ulong d1 = (ulong)h0 * r1 + (ulong)h1 * r0 + (ulong)h2 * s4 + (ulong)h3 * s3 + (ulong)h4 * s2;
                ulong d2 = (ulong)h0 * r2 + (ulong)h1 * r1 + (ulong)h2 * r0 + (ulong)h3 * s4 + (ulong)h4 * s3;
                ulong d3 = (ulong)h0 * r3 + (ulong)h1 * r2 + (ulong)h2 * r1 + (ulong)h3 * r0 + (ulong)h4 * s4;
                ulong d4 = (ulong)h0 * r4 + (ulong)h1 * r3 + (ulong)h2 * r2 + (ulong)h3 * r1 + (ulong)h4 * r0;
                d1 += d0 >> 26;
                h0 = (uint)d0 & 0x3FFFFFF;
                d2 += d1 >> 26;
                h1 = (uint)d1 & 0x3FFFFFF;
                d3 += d2 >> 26;
                h2 = (uint)d2 & 0x3FFFFFF;
                d4 += d3 >> 26;
                h3 = (uint)d3 & 0x3FFFFFF;
                h0 += (uint)(d4 >> 26) * 5;
                h4 = (uint)d4 & 0x3FFFFFF;
                h1 += h0 >> 26;
                h0 &= 0x3FFFFFF;
            }

            internal void Dazu(byte[] m, int ab, int n)
            {
                for (; n >= 16; ab += 16, n -= 16)
                    Block(m, ab, 1u << 24);
                if (n > 0)
                {
                    Array.Clear(rest, 0, 16);
                    Array.Copy(m, ab, rest, 0, n);
                    Block(rest, 0, 1u << 24);
                }
            }

            internal void Schluss(byte[] m, int ab, int n)
            {
                for (; n >= 16; ab += 16, n -= 16)
                    Block(m, ab, 1u << 24);
                if (n > 0)
                {
                    Array.Clear(rest, 0, 16);
                    Array.Copy(m, ab, rest, 0, n);
                    rest[n] = 1;
                    Block(rest, 0, 0);
                }
            }

            internal void Ende(byte[] aus, int ab)
            {
                uint c = 0;
                for (int k = 0; k < 2; k++)
                {
                    h1 += h0 >> 26;
                    h0 &= 0x3FFFFFF;
                    h2 += h1 >> 26;
                    h1 &= 0x3FFFFFF;
                    h3 += h2 >> 26;
                    h2 &= 0x3FFFFFF;
                    h4 += h3 >> 26;
                    h3 &= 0x3FFFFFF;
                    h0 += (h4 >> 26) * 5;
                    h4 &= 0x3FFFFFF;
                }
                uint g0 = h0 + 5;
                c = g0 >> 26;
                g0 &= 0x3FFFFFF;
                uint g1 = h1 + c;
                c = g1 >> 26;
                g1 &= 0x3FFFFFF;
                uint g2 = h2 + c;
                c = g2 >> 26;
                g2 &= 0x3FFFFFF;
                uint g3 = h3 + c;
                c = g3 >> 26;
                g3 &= 0x3FFFFFF;
                uint g4 = h4 + c;
                c = g4 >> 26;
                g4 &= 0x3FFFFFF;
                uint m = 0 - c;
                h0 = h0 & ~m | g0 & m;
                h1 = h1 & ~m | g1 & m;
                h2 = h2 & ~m | g2 & m;
                h3 = h3 & ~m | g3 & m;
                h4 = h4 & ~m | g4 & m;
                ulong f = (ulong)(h0 | h1 << 26) + zusatz[0];
                S32(aus, ab, (uint)f);
                f = (ulong)(h1 >> 6 | h2 << 20) + zusatz[1] + (f >> 32);
                S32(aus, ab + 4, (uint)f);
                f = (ulong)(h2 >> 12 | h3 << 14) + zusatz[2] + (f >> 32);
                S32(aus, ab + 8, (uint)f);
                f = (ulong)(h3 >> 18 | h4 << 8) + zusatz[3] + (f >> 32);
                S32(aus, ab + 12, (uint)f);
            }
        }

        static void Siegel(byte[] schluessel, byte[] nonce, byte[] b, int ab, int kopf, int n, byte[] aus, int nach)
        {
            var k = new byte[32];
            Verschluesseln(schluessel, 0, nonce, k, 0, 32);
            var p = new Poly(k);
            p.Dazu(b, ab, kopf);
            p.Dazu(b, ab + kopf, n);
            var l = new byte[16];
            S32(l, 0, (uint)kopf);
            S32(l, 8, (uint)n);
            p.Dazu(l, 0, 16);
            p.Ende(aus, nach);
        }

        internal static void Versiegeln(byte[] schluessel, byte[] nonce, byte[] b, int ab, int kopf, int n)
        {
            Verschluesseln(schluessel, 1, nonce, b, ab + kopf, n);
            Siegel(schluessel, nonce, b, ab, kopf, n, b, ab + kopf + n);
        }

        internal static bool Oeffnen(byte[] schluessel, byte[] nonce, byte[] b, int ab, int kopf, int n)
        {
            if (n < 0)
                return false;
            var s = new byte[16];
            Siegel(schluessel, nonce, b, ab, kopf, n, s, 0);
            int falsch = 0;
            for (int i = 0; i < 16; i++)
                falsch |= s[i] ^ b[ab + kopf + n + i];
            if (falsch != 0)
                return false;
            Verschluesseln(schluessel, 1, nonce, b, ab + kopf, n);
            return true;
        }
    }
}
