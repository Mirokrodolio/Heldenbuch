using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Ancaria.Kern.Spielbilder
{
    public sealed class ModellPak : IDisposable
    {
        const uint Granny = 0xCA5E0000;
        readonly FileStream datei;
        readonly Dictionary<string, long> modelle = new Dictionary<string, long>(),
            bewegungen = new Dictionary<string, long>();

        public ModellPak(string pfad)
        {
            datei = new FileStream(
                pfad,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                1 << 16,
                FileOptions.RandomAccess
            );
            try
            {
                var kopf = Lies(0, 8);
                if (kopf.Length < 8 || kopf[0] != 'M' || kopf[1] != 'D' || kopf[2] != 'L')
                    throw new InvalidDataException("models.pak");
                int n = BitConverter.ToInt32(kopf, 4);
                if (n < 0 || n > 200000 || 256 + 12L * n > datei.Length)
                    throw new InvalidDataException("models.pak");
                var t = Lies(256, 12 * n);
                for (int i = 0; i < n; i++)
                {
                    uint art = BitConverter.ToUInt32(t, 12 * i),
                        o = BitConverter.ToUInt32(t, 12 * i + 4);
                    if (art != 64 && art != 65 || o == 0 || o + 48L > datei.Length)
                        continue;
                    var b = Lies(o, 32);
                    int l = Array.IndexOf(b, (byte)0);
                    var name = Encoding.GetEncoding(28591).GetString(b, 0, l < 0 ? 32 : l).ToUpperInvariant();
                    if (art == 64)
                        modelle[name] = o;
                    else if (!bewegungen.ContainsKey(name))
                        bewegungen[name] = o;
                }
            }
            catch
            {
                datei.Dispose();
                throw;
            }
        }

        public bool Hat(string modell) => modelle.ContainsKey(modell);

        public bool HatBewegung(string name) => bewegungen.ContainsKey(name);

        public Modell Modell(string name) => new Modell(Daten(modelle[name]));

        public Dictionary<string, Spur> Bewegung(string name) => Spur.Lesen(Daten(bewegungen[name]));

        byte[] Daten(long o)
        {
            var k = Lies(o + 36, 8);
            uint a = BitConverter.ToUInt32(k, 0),
                g = BitConverter.ToUInt32(k, 4);
            for (int i = 0; i < 4; i++)
            {
                var m = Lies(a + 0x40L, 4);
                if (m.Length == 4 && BitConverter.ToUInt32(m, 0) == Granny)
                    break;
                k = Lies(a + 36L, 8);
                if (k.Length < 8)
                    break;
                a = BitConverter.ToUInt32(k, 0);
                g = BitConverter.ToUInt32(k, 4);
            }
            if (g > 64 << 20)
                throw new InvalidDataException("Granny");
            return Lies(a, (int)g);
        }

        byte[] Lies(long ort, int anzahl)
        {
            var b = new byte[anzahl];
            int da = 0;
            lock (datei)
            {
                datei.Position = ort;
                while (da < anzahl)
                {
                    int n = datei.Read(b, da, anzahl - da);
                    if (n <= 0)
                        break;
                    da += n;
                }
            }
            if (da < anzahl)
                Array.Resize(ref b, da);
            return b;
        }

        public void Dispose() => datei.Dispose();
    }

    struct Abschnitt
    {
        public int Art,
            O,
            L;

        public static Abschnitt[] Alle(byte[] g)
        {
            int n = BitConverter.ToInt32(g, 0x44),
                b = -1;
            for (int k = 0; k < n && b < 0; k++)
                if (BitConverter.ToUInt32(g, 0x60 + 20 * k) == 0xCA5E0103)
                    b = BitConverter.ToInt32(g, 0x68 + 20 * k);
            if (b < 0)
                throw new InvalidDataException("Granny");
            var r = new Abschnitt[BitConverter.ToInt32(g, b)];
            for (int i = 0; i < r.Length; i++)
            {
                r[i].Art = BitConverter.ToInt32(g, b + 16 + 12 * i) & 0xFFFF;
                r[i].O = b + BitConverter.ToInt32(g, b + 20 + 12 * i);
            }
            for (int i = 0; i < r.Length; i++)
                r[i].L = (i + 1 < r.Length ? r[i + 1].O : g.Length) - r[i].O;
            return r;
        }
    }

    sealed class Namen
    {
        readonly List<string> texte = new List<string>();
        public readonly List<Dictionary<string, string>> Dinge = new List<Dictionary<string, string>>();
        readonly List<int> bande = new List<int>();

        public Namen(byte[] g, Abschnitt[] l)
        {
            var t = l.First(x => x.Art == 0x200);
            int n = BitConverter.ToInt32(g, t.O),
                gr = BitConverter.ToInt32(g, t.O + 4),
                a = t.O + 8,
                ende = a + gr;
            while (texte.Count < n && a <= ende)
            {
                int e = Array.IndexOf(g, (byte)0, a, Math.Max(0, ende - a));
                if (e < 0)
                    e = ende;
                texte.Add(Encoding.GetEncoding(28591).GetString(g, a, e - a));
                a = e + 1;
            }
            string schl = null;
            bool offen = false;
            foreach (var x in l)
                switch (x.Art)
                {
                    case 0xF00:
                        Dinge.Add(new Dictionary<string, string>());
                        break;
                    case 0xF01:
                        schl = texte[BitConverter.ToInt32(g, x.O)];
                        break;
                    case 0xB00:
                        offen = true;
                        break;
                    case 0xF02:
                        if (Dinge.Count > 0)
                        {
                            int v = BitConverter.ToInt32(g, x.O + 4);
                            Dinge[Dinge.Count - 1][schl] = v < texte.Count ? texte[v] : "";
                        }
                        break;
                    case 0xF04:
                        if (offen)
                        {
                            bande.Add(BitConverter.ToInt32(g, x.O));
                            offen = false;
                        }
                        break;
                }
        }

        public string Ding(int i, string feld) => 0 < i && i <= Dinge.Count && Dinge[i - 1].TryGetValue(feld, out var s) ? s : "";

        public string Band(int k) => Ding(0 < k && k <= bande.Count ? bande[k - 1] : 0, "__ObjectName");
    }

    public sealed class Knochen
    {
        public int Eltern;
        public float[] Lage;
        public string Name = "";
    }

    public sealed class Netz
    {
        public float[] Pos,
            Uv;
        public int[] Drei,
            Bild,
            Fach;
        public KeyValuePair<int, float>[][] Gewicht;
        public int Punkte => Pos.Length / 3;
    }

    public sealed class Modell
    {
        public readonly List<Knochen> Knochen = new List<Knochen>();
        public readonly List<Netz> Netze;
        public readonly List<string> Texturen = new List<string>();

        sealed class Block
        {
            public int Stoff;
            public int[] Drei;
            public int[] Uv;
        }

        public Modell(byte[] g)
        {
            var l = Abschnitt.Alle(g);
            var namen = new Namen(g, l);
            int U(int o) => BitConverter.ToInt32(g, o);
            float[] F(int o, int n)
            {
                var f = new float[n];
                Buffer.BlockCopy(g, o, f, 0, 4 * n);
                return f;
            }
            int[] tie = null;
            var binde = new Dictionary<int, List<int>>();
            List<int> akt = null;
            int bm = 1;
            var netze = new List<Netz>();
            Netz m = null;
            var stoffe = new List<int>();
            int[] e02 = null;
            var texdinge = new List<int>();
            bool intex = false;
            var gruppen = new List<KeyValuePair<int, List<Block>>>();
            var gr = new Dictionary<int, List<Block>>();
            int bnr = 0;
            foreach (var x in l)
                switch (x.Art)
                {
                    case 0x506:
                        Knochen.Add(new Knochen { Eltern = U(x.O), Lage = F(x.O + 4, 16) });
                        break;
                    case 0xC02:
                        if (tie == null)
                        {
                            tie = new int[x.L / 4];
                            Buffer.BlockCopy(g, x.O, tie, 0, 4 * tie.Length);
                        }
                        break;
                    case 0xC03:
                        bm = U(x.O);
                        break;
                    case 0xC09:
                        binde[bm - 1] = akt = new List<int>();
                        break;
                    case 0xC0A:
                        akt?.Add(U(x.O));
                        break;
                    case 0x601:
                        netze.Add(m = new Netz());
                        break;
                    case 0x801:
                        if (m != null)
                            m.Pos = F(x.O, x.L / 12 * 3);
                        break;
                    case 0x803:
                        if (m != null && m.Uv == null)
                        {
                            int n = (x.L - 4) / 12;
                            var f = F(x.O + 4, 3 * n);
                            m.Uv = new float[2 * n];
                            for (int i = 0; i < n; i++)
                            {
                                m.Uv[2 * i] = f[3 * i];
                                m.Uv[2 * i + 1] = f[3 * i + 1];
                            }
                        }
                        break;
                    case 0x901:
                        if (m != null)
                        {
                            int n = x.L / 24;
                            m.Drei = new int[3 * n];
                            for (int i = 0; i < n; i++)
                            for (int k = 0; k < 3; k++)
                                m.Drei[3 * i + k] = U(x.O + 24 * i + 4 * k);
                        }
                        break;
                    case 0x702:
                        if (m != null)
                        {
                            int n = U(x.O),
                                p = x.O + 12;
                            var w = new KeyValuePair<int, float>[n][];
                            for (int i = 0; i < n; i++)
                            {
                                int k = U(p);
                                p += 4;
                                w[i] = new KeyValuePair<int, float>[k];
                                for (int j = 0; j < k; j++, p += 8)
                                    w[i][j] = new KeyValuePair<int, float>(U(p), BitConverter.ToSingle(g, p + 4));
                            }
                            m.Gewicht = w;
                        }
                        break;
                    case 0x303:
                        intex = true;
                        break;
                    case 0xF04:
                        if (intex)
                        {
                            texdinge.Add(U(x.O));
                            intex = false;
                        }
                        break;
                    case 0xD00:
                        stoffe.Add(0);
                        break;
                    case 0xD03:
                        if (stoffe.Count > 0)
                            stoffe[stoffe.Count - 1] = U(x.O + 4);
                        break;
                    case 0xE02:
                        e02 = new[] { U(x.O), U(x.O + 4) };
                        break;
                    case 0xE06:
                        if (U(x.O) != 0)
                        {
                            int n = U(x.O),
                                st = (x.L - 4) / n / 4;
                            var b = new Block
                            {
                                Stoff = e02?[1] ?? 1,
                                Drei = new int[n],
                                Uv = new int[3 * n],
                            };
                            for (int i = 0; i < n; i++)
                            {
                                int o = x.O + 4 + 4 * st * i;
                                b.Drei[i] = U(o);
                                if (st >= 4)
                                    for (int k = 0; k < 3; k++)
                                        b.Uv[3 * i + k] = U(o + 4 * (st >= 7 ? 2 + 2 * k : 1 + k));
                            }
                            int s = e02?[0] ?? -1 - bnr;
                            if (!gr.TryGetValue(s, out var li))
                            {
                                gr[s] = li = new List<Block>();
                                gruppen.Add(new KeyValuePair<int, List<Block>>(s, li));
                            }
                            li.Add(b);
                            bnr++;
                            e02 = null;
                        }
                        break;
                }
            for (int i = 0; i < Knochen.Count; i++)
                if (tie != null && i < tie.Length)
                    Knochen[i].Name = namen.Band(tie[i]);
            foreach (var i in texdinge)
            {
                var s = namen.Ding(i, "__FileName").Replace('\\', '/');
                Texturen.Add(s.Substring(s.LastIndexOf('/') + 1));
            }

            var gut = Enumerable
                .Range(0, netze.Count)
                .Where(i => netze[i].Pos != null && netze[i].Drei != null && netze[i].Drei.Length > 0 && netze[i].Uv != null)
                .ToList();
            Netze = gut.Select(i => netze[i]).ToList();

            var frei = new SortedSet<int>(Enumerable.Range(0, Netze.Count));
            foreach (var p in gruppen.OrderByDescending(x => x.Value.Sum(b => b.Drei.Length)))
            {
                int n = p.Value.Sum(b => b.Drei.Length);
                var t = new int[3 * n];
                var fach = new int[n];
                foreach (var b in p.Value)
                {
                    var d = b.Drei;
                    if (p.Value.Count == 1 && d.Max() >= n)
                        d = Enumerable.Range(0, n).ToArray();
                    if (d.Max() >= n)
                        break;
                    int s = 0 < b.Stoff && b.Stoff <= stoffe.Count ? stoffe[b.Stoff - 1] - 1 : b.Stoff - 1;
                    for (int i = 0; i < d.Length; i++)
                    {
                        fach[d[i]] = s;
                        for (int k = 0; k < 3; k++)
                            t[3 * d[i] + k] = b.Uv[3 * i + k];
                    }
                }
                int best = -1;
                double wert = double.MaxValue;
                foreach (var i in frei)
                    if (Netze[i].Drei.Length == 3 * n && Guete(Netze[i], t) is double w && w < wert)
                    {
                        wert = w;
                        best = i;
                    }
                if (best >= 0)
                {
                    Netze[best].Bild = t;
                    Netze[best].Fach = fach;
                    frei.Remove(best);
                }
            }
            for (int i = 0; i < Netze.Count; i++)
            {
                var b = binde.TryGetValue(gut[i], out var bb) ? bb : new List<int>();
                var z = Netze[i];
                int n = z.Punkte;
                if (z.Gewicht != null && z.Gewicht.Any(w => w.Length > 0))
                    z.Gewicht = z
                        .Gewicht.Select(w =>
                            w.Where(x => x.Key < b.Count).Select(x => new KeyValuePair<int, float>(b[x.Key], x.Value)).ToArray()
                        )
                        .ToArray();
                else
                {
                    var eins = b.Count == 1 ? new[] { new KeyValuePair<int, float>(b[0], 1) } : new KeyValuePair<int, float>[0];
                    z.Gewicht = Enumerable.Repeat(eins, n).ToArray();
                }
            }
        }

        static double? Guete(Netz m, int[] t)
        {
            int nu = m.Uv.Length / 2;
            foreach (var i in t)
                if (i >= nu)
                    return null;
            int n = t.Length / 3;
            var v = new double[n];
            double s = 0;
            for (int i = 0; i < n; i++)
            {
                int a = 3 * m.Drei[3 * i],
                    b = 3 * m.Drei[3 * i + 1],
                    c = 2 * t[3 * i],
                    d = 2 * t[3 * i + 1];
                double x = m.Pos[a] - m.Pos[b],
                    y = m.Pos[a + 1] - m.Pos[b + 1],
                    z = m.Pos[a + 2] - m.Pos[b + 2],
                    e = m.Uv[c] - m.Uv[d],
                    f = m.Uv[c + 1] - m.Uv[d + 1];
                v[i] = Math.Log((Math.Sqrt(e * e + f * f) + 1e-6) / (Math.Sqrt(x * x + y * y + z * z) + 1e-6));
                s += v[i];
            }
            s /= n;
            double q = 0;
            foreach (var x in v)
                q += (x - s) * (x - s);
            return Math.Sqrt(q / n);
        }
    }

    public sealed class Spur
    {
        public float[] T,
            P,
            Qt,
            Q;

        internal static Dictionary<string, Spur> Lesen(byte[] g)
        {
            var l = Abschnitt.Alle(g);
            var namen = new Namen(g, l);
            var r = new Dictionary<string, Spur>();
            foreach (var x in l.Where(x => x.Art == 0x1204))
            {
                int o = x.O,
                    nt = BitConverter.ToInt32(g, o + 24),
                    nq = BitConverter.ToInt32(g, o + 28),
                    ns = BitConverter.ToInt32(g, o + 32);
                var name = namen.Band(BitConverter.ToInt32(g, o));
                o += 52;
                float[] F(int n)
                {
                    var f = new float[n];
                    Buffer.BlockCopy(g, o, f, 0, 4 * n);
                    o += 4 * n;
                    return f;
                }
                var s = new Spur { T = F(nt), Qt = F(nq) };
                o += 4 * ns;
                s.P = F(3 * nt);
                s.Q = F(4 * nq);
                r[name] = s;
            }
            return r;
        }
    }
}
