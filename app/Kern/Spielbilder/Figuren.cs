using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Spielbilder
{
    sealed class Figuren
    {
        readonly MemoryStream blob = new MemoryStream();
        readonly ModellPak pak;

        public Figuren(ModellPak p)
        {
            pak = p;
        }

        public byte[] Daten() => blob.ToArray();

        public sealed class Netzwerk
        {
            public double Mx = 1,
                Mu = 1;
            public List<short> Pos = new List<short>(),
                Uv = new List<short>();
            public List<sbyte> Nrm = new List<sbyte>();
            public List<byte> Bi = new List<byte>(),
                Bw = new List<byte>();
            public List<int> Idx = new List<int>();
            public List<int[]> Grp = new List<int[]>();
            public string[] Bn;
            public int[] Bp;
            public float[] Br;
            public int Punkte => Pos.Count / 3;
        }

        public object Lege(Array a, int je)
        {
            while (blob.Length % 4 != 0)
                blob.WriteByte(0);
            long o = blob.Length;
            var b = new byte[a.Length * je];
            Buffer.BlockCopy(a, 0, b, 0, b.Length);
            blob.Write(b, 0, b.Length);
            return new object[] { o, a.Length };
        }

        static short K16(double v) => (short)Math.Max(-32768, Math.Min(32767, Math.Round(v)));

        public Netzwerk Lies(string name)
        {
            var m = pak.Modell(name);
            var pos = new List<float>();
            var nrm = new List<float>();
            var uv = new List<float>();
            var r = new Netzwerk();
            foreach (var x in m.Netze)
            {
                if (x.Bild == null || x.Drei.Length == 0)
                    continue;
                var p = x.Pos;
                var t = x.Drei;
                var n = new float[p.Length];
                int d = t.Length / 3;
                var f = new float[3 * d];
                for (int i = 0; i < d; i++)
                {
                    int a = 3 * t[3 * i],
                        b = 3 * t[3 * i + 1],
                        c = 3 * t[3 * i + 2];
                    float ux = p[b] - p[a],
                        uy = p[b + 1] - p[a + 1],
                        uz = p[b + 2] - p[a + 2],
                        vx = p[c] - p[a],
                        vy = p[c + 1] - p[a + 1],
                        vz = p[c + 2] - p[a + 2];
                    f[3 * i] = (float)(uy * vz) - (float)(uz * vy);
                    f[3 * i + 1] = (float)(uz * vx) - (float)(ux * vz);
                    f[3 * i + 2] = (float)(ux * vy) - (float)(uy * vx);
                }
                for (int k = 0; k < 3; k++)
                for (int i = 0; i < d; i++)
                for (int c = 0; c < 3; c++)
                    n[3 * t[3 * i + k] + c] += f[3 * i + c];
                for (int i = 0; i < n.Length; i += 3)
                {
                    float l = (float)Math.Sqrt(n[i] * n[i] + n[i + 1] * n[i + 1] + n[i + 2] * n[i + 2]) + 1e-9f;
                    n[i] /= l;
                    n[i + 1] /= l;
                    n[i + 2] /= l;
                }
                foreach (var s in x.Fach.Distinct().OrderBy(v => v))
                {
                    var ecken = new List<long>();
                    for (int i = 0; i < d; i++)
                        if (x.Fach[i] == s)
                            for (int k = 0; k < 3; k++)
                                ecken.Add((long)t[3 * i + k] << 32 | (uint)x.Bild[3 * i + k]);
                    var e = ecken.Distinct().OrderBy(v => v).ToList();
                    var nr = new Dictionary<long, int>();
                    for (int i = 0; i < e.Count; i++)
                        nr[e[i]] = i;
                    int basis = pos.Count / 3;
                    r.Grp.Add(new[] { r.Idx.Count, ecken.Count, s });
                    foreach (var v in ecken)
                        r.Idx.Add(basis + nr[v]);
                    foreach (var v in e)
                    {
                        int a = (int)(v >> 32),
                            b = (int)(uint)v;
                        for (int c = 0; c < 3; c++)
                        {
                            pos.Add(p[3 * a + c]);
                            nrm.Add(n[3 * a + c]);
                        }
                        uv.Add(x.Uv[2 * b]);
                        uv.Add(x.Uv[2 * b + 1]);
                        var w = x.Gewicht[a].OrderByDescending(g => g.Value).Take(4).ToList();
                        if (w.Count == 0)
                            w.Add(new KeyValuePair<int, float>(0, 1));
                        double z = w.Sum(g => (double)g.Value);
                        if (z == 0)
                            z = 1;
                        for (int c = 0; c < 4; c++)
                        {
                            r.Bi.Add(c < w.Count ? (byte)w[c].Key : (byte)0);
                            r.Bw.Add(c < w.Count ? (byte)Math.Round(255 * (double)w[c].Value / z) : (byte)0);
                        }
                    }
                }
            }
            if (pos.Count == 0 || pos.Count / 3 > 65535)
                return null;
            r.Mx = pos.Max(v => Math.Abs(v));
            if (r.Mx == 0)
                r.Mx = 1;
            r.Mu = uv.Max(v => Math.Abs(v));
            if (r.Mu == 0)
                r.Mu = 1;
            float mx = (float)r.Mx,
                mu = (float)r.Mu;
            foreach (var v in pos)
                r.Pos.Add(K16((float)((float)(v / mx) * 32767f)));
            foreach (var v in uv)
                r.Uv.Add(K16((float)((float)(v / mu) * 32767f)));
            foreach (var v in nrm)
                r.Nrm.Add((sbyte)Math.Round((float)(v * 127f)));
            r.Bn = m.Knochen.Select(k => k.Name).ToArray();
            r.Bp = m.Knochen.Select(k => k.Eltern).ToArray();
            r.Br = m.Knochen.SelectMany(k => k.Lage).ToArray();
            return r;
        }

        public static string Kennung(Netzwerk n)
        {
            uint h = 2166136261;
            void Z(int v)
            {
                h = (h ^ (uint)(v & 0xFFFF)) * 16777619;
            }
            Z(n.Punkte);
            foreach (var v in n.Pos)
                Z(v);
            foreach (var v in n.Idx)
                Z(v);
            return h.ToString("x8");
        }

        public static void Ausbessern(Netzwerk n, Dictionary<string, object> f)
        {
            int[] L(string k) => f.TryGetValue(k, out var o) && o is object[] a ? a.Select(Convert.ToInt32).ToArray() : new int[0];
            if (f.TryGetValue("w", out var wahl))
            {
                var w = ((object[])wahl).Select(Convert.ToInt32).ToArray();
                double mx = Convert.ToDouble(f["mx"]),
                    mu = Convert.ToDouble(f["mu"]);
                List<T> Nimm<T>(List<T> q, int je)
                {
                    var z = new List<T>();
                    foreach (var v in w)
                        for (int k = 0; k < je; k++)
                            z.Add(q[je * v + k]);
                    return z;
                }
                n.Pos = Nimm(n.Pos, 3).Select(v => K16(v * n.Mx / mx)).ToList();
                n.Uv = Nimm(n.Uv, 2).Select(v => K16(v * n.Mu / mu)).ToList();
                n.Nrm = Nimm(n.Nrm, 3);
                n.Bi = Nimm(n.Bi, 4);
                n.Bw = Nimm(n.Bw, 4);
                n.Mx = mx;
                n.Mu = mu;
                n.Idx.Clear();
            }
            var p = L("p");
            for (int i = 0; i + 3 < p.Length; i += 4)
            for (int k = 0; k < 3; k++)
                n.Pos[3 * p[i] + k] = (short)p[i + 1 + k];
            var g = L("k");
            for (int i = 0; i + 8 < g.Length; i += 9)
            for (int k = 0; k < 4; k++)
            {
                n.Bi[4 * g[i] + k] = (byte)g[i + 1 + k];
                n.Bw[4 * g[i] + k] = (byte)g[i + 5 + k];
            }
            var q0 = L("q");
            var r = L("r");
            var u = L("u");
            int uz = 0;
            for (int i = 0; i < q0.Length; i++)
            {
                int v = q0[i],
                    neu = n.Punkte;
                for (int k = 0; k < 3; k++)
                {
                    n.Pos.Add(n.Pos[3 * v + k]);
                    n.Nrm.Add((sbyte)r[3 * i + k]);
                }
                for (int k = 0; k < 2; k++)
                    n.Uv.Add(n.Uv[2 * v + k]);
                for (int k = 0; k < 4; k++)
                {
                    n.Bi.Add(n.Bi[4 * v + k]);
                    n.Bw.Add(n.Bw[4 * v + k]);
                }
                if (uz + 2 < u.Length && u[uz] == neu)
                {
                    n.Uv[2 * neu] = (short)u[uz + 1];
                    n.Uv[2 * neu + 1] = (short)u[uz + 2];
                    uz += 3;
                }
            }
            var e = L("e");
            for (int i = 0; i + 15 < e.Length; i += 16)
            {
                for (int k = 0; k < 3; k++)
                {
                    n.Pos.Add((short)e[i + k]);
                    n.Nrm.Add((sbyte)e[i + 3 + k]);
                }
                n.Uv.Add((short)e[i + 6]);
                n.Uv.Add((short)e[i + 7]);
                for (int k = 0; k < 4; k++)
                {
                    n.Bi.Add((byte)e[i + 8 + k]);
                    n.Bw.Add((byte)e[i + 12 + k]);
                }
            }
            var x = L("i");
            for (int i = 0; i + 1 < x.Length; i += 2)
                n.Idx[x[i]] = x[i + 1];
            n.Idx.AddRange(L("d"));
            if (f.TryGetValue("g", out var gr))
                n.Grp = ((object[])gr).Select(a => ((object[])a).Select(Convert.ToInt32).ToArray()).ToList();
        }

        public Dictionary<string, object> Schreibe(Netzwerk n, object[] tex) =>
            new Dictionary<string, object>
            {
                ["mx"] = n.Mx,
                ["mu"] = n.Mu,
                ["pos"] = Lege(n.Pos.ToArray(), 2),
                ["nrm"] = Lege(n.Nrm.ToArray(), 1),
                ["uv"] = Lege(n.Uv.ToArray(), 2),
                ["bi"] = Lege(n.Bi.ToArray(), 1),
                ["bw"] = Lege(n.Bw.ToArray(), 1),
                ["idx"] = Lege(n.Idx.Select(v => (ushort)v).ToArray(), 2),
                ["grp"] = n.Grp,
                ["tex"] = tex,
                ["bn"] = n.Bn,
                ["bp"] = n.Bp,
                ["br"] = Lege(n.Br, 4),
            };

        static double Zwischen(double x, float[] xs, Func<int, double> y)
        {
            int n = xs.Length;
            if (x <= xs[0])
                return y(0);
            if (x >= xs[n - 1])
                return y(n - 1);
            int lo = 0,
                hi = n - 1;
            while (hi - lo > 1)
            {
                int m = (lo + hi) / 2;
                if (xs[m] <= x)
                    lo = m;
                else
                    hi = m;
            }
            double d = (double)xs[hi] - xs[lo];
            return d <= 0 ? y(lo) : y(lo) + (y(hi) - y(lo)) * (x - xs[lo]) / d;
        }

        public Dictionary<string, object> Bewegung(string name, HashSet<string> knochen)
        {
            if (!pak.HatBewegung(name))
                return null;
            var tr = pak.Bewegung(name).Where(k => knochen.Contains(k.Key) && k.Value.Qt.Length > 0).ToList();
            if (tr.Count == 0)
                return null;
            double d = Math.Min(tr.Max(k => (double)k.Value.Qt[k.Value.Qt.Length - 1]), 6);
            int nf = Math.Max(2, (int)Math.Round((float)((float)d * 15f)) + 1),
                nk = tr.Count;
            var q = new short[4 * nk * nf];
            var orte = new double[nk, nf, 3];
            for (int i = 0; i < nk; i++)
            {
                var v = tr[i].Value;
                int nq = v.Qt.Length;
                var a = new double[4 * nq];
                for (int j = 0; j < nq; j++)
                {
                    double l = 0;
                    for (int c = 0; c < 4; c++)
                        l += (double)v.Q[4 * j + c] * v.Q[4 * j + c];
                    l = Math.Sqrt(l) + 1e-9;
                    double s = 0;
                    for (int c = 0; c < 4; c++)
                    {
                        a[4 * j + c] = v.Q[4 * j + c] / l;
                        if (j > 0)
                            s += a[4 * j + c] * a[4 * j - 4 + c];
                    }
                    if (s < 0)
                        for (int c = 0; c < 4; c++)
                            a[4 * j + c] *= -1;
                }
                for (int f = 0; f < nf; f++)
                {
                    double z = f == nf - 1 ? d : f * (d / (nf - 1)),
                        l = 0;
                    var w = new double[4];
                    for (int c = 0; c < 4; c++)
                    {
                        int cc = c;
                        w[c] = Zwischen(z, v.Qt, k => a[4 * k + cc]);
                        l += w[c] * w[c];
                    }
                    l = Math.Sqrt(l) + 1e-9;
                    for (int c = 0; c < 4; c++)
                        q[4 * (i * nf + f) + c] = K16(w[c] / l * 32767);
                    if (v.P.Length > 0)
                        for (int c = 0; c < 3; c++)
                        {
                            int cc = c;
                            orte[i, f, c] = Zwischen(z, v.T, k => v.P[3 * k + cc]);
                        }
                }
            }
            var beweg = Enumerable
                .Range(0, nk)
                .Where(i =>
                    Enumerable
                        .Range(0, 3)
                        .Any(c =>
                        {
                            double lo = double.MaxValue,
                                hi = double.MinValue;
                            for (int f = 0; f < nf; f++)
                            {
                                lo = Math.Min(lo, orte[i, f, c]);
                                hi = Math.Max(hi, orte[i, f, c]);
                            }
                            return hi - lo > .05;
                        })
                )
                .ToArray();
            var p0 = new float[3 * nk];
            for (int i = 0; i < nk; i++)
            for (int c = 0; c < 3; c++)
                p0[3 * i + c] = (float)orte[i, 0, c];
            var p = new List<float>();
            foreach (var i in beweg)
                for (int f = 0; f < nf; f++)
                for (int c = 0; c < 3; c++)
                    p.Add((float)orte[i, f, c]);
            return new Dictionary<string, object>
            {
                ["d"] = d,
                ["n"] = nf,
                ["k"] = tr.Select(k => k.Key).ToArray(),
                ["q"] = Lege(q, 2),
                ["p0"] = Lege(p0, 4),
                ["pk"] = beweg,
                ["p"] = Lege(p.ToArray(), 4),
            };
        }
    }
}
