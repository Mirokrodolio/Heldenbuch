using System;
using System.Net;
using System.Text;

namespace Ancaria.Kern.Netz
{
    internal struct Adr : IEquatable<Adr>
    {
        internal uint Ip;
        internal ushort Port;

        internal Adr(uint ip, int port)
        {
            Ip = ip;
            Port = (ushort)port;
        }

        internal Adr(IPEndPoint e)
            : this(Zahl(e.Address), e.Port) { }

        internal static uint Zahl(IPAddress a)
        {
            var b = a.GetAddressBytes();
            return b.Length == 4 ? (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]) : 0;
        }

        internal static IPAddress Adresse(uint ip) =>
            new IPAddress(new[] { (byte)(ip >> 24), (byte)(ip >> 16), (byte)(ip >> 8), (byte)ip });

        internal IPEndPoint Punkt => new IPEndPoint(Adresse(Ip), Port);
        internal bool Da => Port != 0;
        internal bool DieserPc => Ip >> 24 == 127;
        internal bool Zuhause => IstZuhause(Ip);

        internal static bool IstZuhause(uint ip) =>
            ip >> 24 == 10 || ip >> 24 == 127 || ip >> 16 == 0xC0A8 || ip >> 20 == 0xAC1 || ip >> 16 == 0xA9FE;

        public bool Equals(Adr o) => Ip == o.Ip && Port == o.Port;

        public override bool Equals(object o) => o is Adr a && Equals(a);

        public override int GetHashCode() => (int)Ip * 31 + Port;

        public override string ToString() => "(Adresse)";
    }

    internal struct Code
    {
        internal const int Fassung = 1;
        internal bool Antwort;
        internal Adr Wo;
        internal ulong Geheimnis;
        const string abc = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        sealed class Bits
        {
            internal readonly byte[] B = new byte[125];
            internal int N;

            internal void Rein(ulong v, int n)
            {
                while (n-- > 0)
                    B[N++] = (byte)(v >> n & 1);
            }

            internal ulong Raus(int n)
            {
                ulong v = 0;
                while (n-- > 0)
                    v = v << 1 | B[N++];
                return v;
            }
        }

        static int Crc(byte[] bit, int n)
        {
            int c = 0xFFF;
            for (int i = 0; i < n; i++)
            {
                int f = (c >> 11 ^ bit[i]) & 1;
                c = c << 1 & 0xFFF;
                if (f != 0)
                    c ^= 0x80F;
            }
            return c;
        }

        internal string Text()
        {
            var b = new Bits();
            b.Rein(Antwort ? 1u : 0u, 1);
            b.Rein(Fassung, 3);
            b.Rein(Wo.Ip, 32);
            b.Rein(Wo.Port, 16);
            b.Rein(Geheimnis, Antwort ? 16 : 56);
            b.Rein((ulong)Crc(b.B, b.N), 12);
            int n = b.N;
            b.N = 0;
            var t = new StringBuilder();
            while (b.N < n)
            {
                if (b.N > 0 && b.N % 20 == 0)
                    t.Append('-');
                t.Append(abc[(int)b.Raus(5)]);
            }
            return t.ToString();
        }

        internal static Ergebnis Finden(string text, out Code c)
        {
            foreach (
                System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                    (text ?? "").ToUpperInvariant(),
                    "(?<![0-9A-Z-])[0-9A-Z]{4}(?:-[0-9A-Z]{4}){3}(?:(?:-[0-9A-Z]{4}){2})?(?![0-9A-Z-])"
                )
            )
                if (Lesen(m.Value, out c) == Ergebnis.Gut)
                    return Ergebnis.Gut;
            return Lesen(text, out c);
        }

        internal enum Ergebnis
        {
            Gut,
            Leer,
            Unvollstaendig,
            Falsch,
            AndereFassung,
        }

        internal static Ergebnis Lesen(string text, out Code c)
        {
            c = default(Code);
            var b = new Bits();
            foreach (char z in text ?? "")
            {
                char ch = char.ToUpperInvariant(z);
                if (
                    ch <= ' '
                    || ch == '\u00A0'
                    || ch == '\u00AD'
                    || ch == '\uFEFF'
                    || ch >= '\u2000' && ch < '\u2070'
                    || ch == '\u2212'
                    || "-_*`\"'.,:;()[]<>|".IndexOf(ch) >= 0
                )
                    continue;
                ch =
                    ch == 'O' ? '0'
                    : ch == 'I' || ch == 'L' ? '1'
                    : ch == 'U' ? 'V'
                    : ch;
                int k = abc.IndexOf(ch);
                if (k < 0 || b.N + 5 > b.B.Length)
                    return Ergebnis.Falsch;
                b.Rein((ulong)k, 5);
            }
            int n = b.N;
            if (n == 0)
                return Ergebnis.Leer;
            if (n != 80 && n != 120)
                return n < 120 ? Ergebnis.Unvollstaendig : Ergebnis.Falsch;
            b.N = n - 12;
            if ((int)b.Raus(12) != Crc(b.B, n - 12))
                return Ergebnis.Falsch;
            b.N = 0;
            c.Antwort = b.Raus(1) == 1;
            int fassung = (int)b.Raus(3);
            if (c.Antwort != (n == 80))
                return Ergebnis.Falsch;
            if (fassung != Fassung)
                return Ergebnis.AndereFassung;
            c.Wo.Ip = (uint)b.Raus(32);
            c.Wo.Port = (ushort)b.Raus(16);
            c.Geheimnis = b.Raus(c.Antwort ? 16 : 56);
            return c.Wo.Port != 0 && c.Wo.Ip >> 24 != 0 && c.Wo.Ip >> 24 < 224 ? Ergebnis.Gut : Ergebnis.Falsch;
        }
    }
}
