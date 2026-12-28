using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public struct Stueck
    {
        public readonly byte[] D;
        public readonly int Ab,
            Laenge;

        public Stueck(byte[] d, int ab, int laenge)
        {
            if (ab < 0 || laenge < 0 || ab > d.Length - laenge)
                throw new InvalidDataException("MODELS");
            D = d;
            Ab = ab;
            Laenge = laenge;
        }

        public Stueck(byte[] d)
            : this(d, 0, d.Length) { }

        public byte[] Kopie()
        {
            var b = new byte[Laenge];
            Buffer.BlockCopy(D, Ab, b, 0, Laenge);
            return b;
        }
    }

    public sealed class Eintrag
    {
        public readonly bool Modell;
        public readonly byte[] Satz;
        public Stueck Daten;

        public Eintrag(bool modell, byte[] satz, Stueck daten)
        {
            Modell = modell;
            Satz = satz;
            Daten = daten;
        }

        public string Name
        {
            get
            {
                int n = Array.IndexOf(Satz, (byte)0, 0, 32);
                return Modelle.Latein.GetString(Satz, 0, n < 0 ? 32 : n);
            }
        }

        public int Zahl(int o) => BitConverter.ToInt32(Satz, o);

        public void Zahl(int o, int v) => BitConverter.GetBytes(v).CopyTo(Satz, o);

        public int Platz(int i) => Zahl(112 + 4 * i);

        public void Platz(int i, int v) => Zahl(112 + 4 * i, v);

        public bool Heisst(string n) => string.Equals(Name, n, StringComparison.OrdinalIgnoreCase);
    }

    public sealed class Modelle
    {
        public static readonly Encoding Latein = Encoding.GetEncoding(28591);
        static readonly byte[] Kennung = { 0x2A, 0x30, 0x39, 0x04 };
        public readonly List<Eintrag> Alle = new List<Eintrag>();
        readonly byte[] kopf,
            tmpkopf;

        static int Lang(bool modell) => modell ? 1200 : 256;

        static byte[] Teil(byte[] d, int o, int n) => new Stueck(d, o, n).Kopie();

        static Exception Fremd(string was) => new InvalidDataException(was);

        public Modelle(byte[] pak, byte[] tmp)
        {
            int Z(byte[] d, int o) => BitConverter.ToInt32(d, o);
            if (pak.Length < 0x100 || pak[0] != 'M' || pak[1] != 'D' || pak[2] != 'L' || pak[3] != 3)
                throw Fremd("MODELS.PAK");
            kopf = Teil(pak, 0, 0x100);
            int n = Z(pak, 4);
            for (int i = 0; i < n; i++)
            {
                int q = 0x100 + 12 * i,
                    art = Z(pak, q);
                if (art != 64 && art != 65)
                    throw Fremd("MODELS.PAK");
                var r = Teil(pak, Z(pak, q + 4), Lang(art == 64));
                Alle.Add(new Eintrag(art == 64, r, new Stueck(pak, Z(r, 36), Z(r, 40))));
            }
            if (
                tmp == null
                || tmp.Length < 0x118
                || tmp[0] != 'M'
                || tmp[1] != 'D'
                || tmp[2] != 'T'
                || tmp[3] != 1
                || Z(tmp, 8) != pak.Length
                || Z(tmp, 12) != Z(pak, 0x18)
            )
                return;
            tmpkopf = Teil(tmp, 0, 0x118);
            int o1 = 0x118;
            if (Z(tmp, 16) != Figuren.Count() || Z(tmp, 20) != Bewegungen.Count())
                throw Fremd("MODELS.TMP");
            var neu = new Dictionary<Eintrag, Eintrag>();
            foreach (var e in Figuren.Concat(Bewegungen))
            {
                var r = Teil(tmp, o1, Lang(e.Modell));
                o1 += r.Length;
                neu[e] = new Eintrag(e.Modell, r, new Stueck(pak, Z(r, 36), Z(r, 40)));
            }
            for (int i = 0; i < Alle.Count; i++)
                Alle[i] = neu[Alle[i]];
        }

        public IEnumerable<Eintrag> Figuren => Alle.Where(e => e.Modell);
        public IEnumerable<Eintrag> Bewegungen => Alle.Where(e => !e.Modell);

        public Eintrag Figur(string n) => Figuren.FirstOrDefault(e => e.Heisst(n + ".GRN")) ?? throw Fremd(n);

        int Suchen(string n)
        {
            int i = 0;
            foreach (var e in Bewegungen)
            {
                if (e.Heisst(n))
                    return i;
                i++;
            }
            return -1;
        }

        public int Nummer(string n)
        {
            int i = Suchen(n + ".GRN");
            return i >= 0 ? i : throw Fremd(n);
        }

        public Eintrag Bewegung(string n) => Bewegungen.ElementAt(Nummer(n));

        public List<string> LoseEinbauen(IEnumerable<string> dateien)
        {
            var da = dateien.ToDictionary(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase);
            var r = new List<string>();
            foreach (var e in Alle)
                if (da.TryGetValue(e.Name, out var f))
                {
                    var d = File.ReadAllBytes(f);
                    if (d.Length < 4 || !d.Take(4).SequenceEqual(Kennung))
                        throw Fremd(Path.GetFileName(f));
                    e.Daten = new Stueck(d);
                    da.Remove(e.Name);
                    r.Add(Path.GetFileName(f));
                }
            return r;
        }

        public int Dazu(Eintrag e, string name = null)
        {
            var s = (byte[])e.Satz.Clone();
            if (name != null)
            {
                Array.Clear(s, 0, 32);
                Latein.GetBytes(name).CopyTo(s, 0);
            }
            var n = new Eintrag(false, s, e.Daten);
            int i = Suchen(n.Name);
            if (i >= 0)
                return i;
            Alle.Add(n);
            return Bewegungen.Count() - 1;
        }

        public void Schreiben(string pakZiel, string tmpZiel)
        {
            int n = Alle.Count,
                m = Figuren.Count(),
                b = n - m,
                ort = 0x100 + 12 * n;
            ort = ort + 15 & ~15;
            var vor = new byte[ort];
            kopf.CopyTo(vor, 0);
            void Z(byte[] d, int o, int v) => BitConverter.GetBytes(v).CopyTo(d, o);
            Z(vor, 4, n);
            Z(vor, 8, m);
            Z(vor, 12, b);
            int q = 0x100;
            long pos = ort;
            foreach (var e in Alle)
            {
                int l = e.Satz.Length,
                    g = l + e.Daten.Laenge;
                if (e.Daten.Laenge > 0)
                    e.Zahl(36, checked((int)(pos + l)));
                e.Zahl(40, e.Daten.Laenge);
                Z(vor, q, e.Modell ? 64 : 65);
                Z(vor, q + 4, checked((int)pos));
                Z(vor, q + 8, g);
                q += 12;
                pos += g + 3 & ~3;
            }
            using (var f = new FileStream(pakZiel, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
            {
                f.Write(vor, 0, vor.Length);
                foreach (var e in Alle)
                {
                    f.Write(e.Satz, 0, e.Satz.Length);
                    f.Write(e.Daten.D, e.Daten.Ab, e.Daten.Laenge);
                    for (int i = e.Satz.Length + e.Daten.Laenge; i % 4 != 0; i++)
                        f.WriteByte(0);
                }
                if (f.Position != pos)
                    throw Fremd("MODELS.PAK");
            }
            if (tmpkopf == null)
                throw Fremd("MODELS.TMP");
            var t = (byte[])tmpkopf.Clone();
            Z(t, 8, (int)pos);
            Z(t, 12, BitConverter.ToInt32(kopf, 0x18));
            Z(t, 16, m);
            Z(t, 20, b);
            Z(t, 0x110, 0x118 + 1200 * m);
            using (var f = new FileStream(tmpZiel, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            {
                f.Write(t, 0, t.Length);
                foreach (var e in Figuren.Concat(Bewegungen))
                    f.Write(e.Satz, 0, e.Satz.Length);
            }
        }
    }
}
