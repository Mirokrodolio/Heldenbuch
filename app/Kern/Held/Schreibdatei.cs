using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Ancaria.Kern.Spielstand;

namespace Ancaria.Kern.Held
{
    public sealed class Schreibdatei
    {
        const uint Gepackt = 0xBAADC0DE;
        readonly byte[] d;
        readonly List<Teil> teile = new List<Teil>();

        sealed class Teil
        {
            public uint Typ,
                Ort,
                Groesse;
            public int Laenge;
            public bool Gepackt;
            public byte[] Neu;
        }

        public readonly bool IstHeld;

        public Schreibdatei(byte[] roh)
        {
            d = roh;
            if (d.Length < 0x110 || d[0] != 'A' || d[1] != 'M' || d[2] != 'S' && d[2] != 'H' || d[3] != 0x1B)
                throw SacredDatei.Kaputt();
            IstHeld = d[2] == 'H';
            int n = Lies.I32(d, 4);
            if (n < 1 || n > 1024 || 0x100 + 12 * n > d.Length)
                throw SacredDatei.Kaputt();
            for (int i = 0; i < n; i++)
            {
                var t = new Teil
                {
                    Typ = Lies.U32(d, 0x100 + 12 * i),
                    Ort = Lies.U32(d, 0x104 + 12 * i),
                    Groesse = Lies.U32(d, 0x108 + 12 * i),
                };
                teile.Add(t);
                if (t.Ort == 0)
                    continue;
                t.Gepackt = t.Typ != 0xC4 && t.Ort + 8 <= d.Length && Lies.U32(d, (int)t.Ort) == Gepackt;
                t.Laenge =
                    t.Gepackt ? 0x20 + Lies.I32(d, (int)t.Ort + 4)
                    : t.Typ == 0xC4 ? 0x40
                    : (int)t.Groesse;
                if (t.Laenge < 0 || t.Ort + (long)t.Laenge > d.Length)
                    throw SacredDatei.Kaputt();
            }
        }

        public byte[] Lesen(uint typ)
        {
            var t = teile.FirstOrDefault(x => x.Typ == typ && x.Ort != 0);
            if (t == null)
                return null;
            if (t.Neu != null)
                return t.Neu;
            var r = new byte[t.Gepackt ? t.Groesse : (uint)t.Laenge];
            if (!t.Gepackt)
            {
                Buffer.BlockCopy(d, (int)t.Ort, r, 0, r.Length);
                return r;
            }
            using (var m = new MemoryStream(d, (int)t.Ort + 0x22, t.Laenge - 0x22))
            using (var z = new DeflateStream(m, CompressionMode.Decompress))
            {
                int p = 0,
                    k;
                while (p < r.Length && (k = z.Read(r, p, r.Length - p)) > 0)
                    p += k;
                if (p != r.Length)
                    throw SacredDatei.Kaputt();
            }
            return r;
        }

        public void Setzen(uint typ, byte[] neu)
        {
            (teile.FirstOrDefault(x => x.Typ == typ && x.Ort != 0) ?? throw SacredDatei.Kaputt()).Neu = neu;
        }

        public byte[] Bauen()
        {
            var aus = new MemoryStream();
            int kopf = 0x100 + 12 * teile.Count;
            aus.Write(d, 0, kopf);
            var tafel = new uint[teile.Count * 3];

            uint ende = (uint)kopf;
            foreach (var t in teile.Where(x => x.Ort != 0).OrderBy(x => x.Ort))
            {
                if (t.Ort > ende)
                    aus.Write(d, (int)ende, (int)(t.Ort - ende));
                ende = Math.Max(ende, t.Ort + (uint)t.Laenge);
                int i = teile.IndexOf(t);
                tafel[3 * i + 1] = (uint)aus.Position;
                tafel[3 * i + 2] = t.Groesse;
                if (t.Neu == null)
                {
                    aus.Write(d, (int)t.Ort, t.Laenge);
                    continue;
                }
                tafel[3 * i + 2] = (uint)t.Neu.Length;
                if (!t.Gepackt)
                {
                    aus.Write(t.Neu, 0, t.Neu.Length);
                    continue;
                }
                var p = Packen(t.Neu);
                aus.Write(BitConverter.GetBytes(Gepackt), 0, 4);
                aus.Write(BitConverter.GetBytes(p.Length), 0, 4);
                aus.Write(d, (int)t.Ort + 8, 0x18);
                aus.Write(p, 0, p.Length);
            }
            if (ende < d.Length)
                aus.Write(d, (int)ende, d.Length - (int)ende);
            var r = aus.ToArray();
            for (int i = 0; i < teile.Count; i++)
            {
                if (teile[i].Ort == 0)
                    continue;
                BitConverter.GetBytes(tafel[3 * i + 1]).CopyTo(r, 0x104 + 12 * i);
                BitConverter.GetBytes(tafel[3 * i + 2]).CopyTo(r, 0x108 + 12 * i);
            }
            return r;
        }

        static byte[] Packen(byte[] x)
        {
            var m = new MemoryStream();
            m.WriteByte(0x78);
            m.WriteByte(0xDA);
            using (var z = new DeflateStream(m, CompressionLevel.Optimal, true))
                z.Write(x, 0, x.Length);
            uint a = 1,
                b = 0;
            foreach (var c in x)
            {
                a = (a + c) % 65521;
                b = (b + a) % 65521;
            }
            uint s = b << 16 | a;
            m.Write(new[] { (byte)(s >> 24), (byte)(s >> 16), (byte)(s >> 8), (byte)s }, 0, 4);
            return m.ToArray();
        }
    }
}
