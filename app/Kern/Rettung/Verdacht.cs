using System;
using System.Collections.Generic;
using System.Linq;

namespace Ancaria.Kern.Rettung
{
    public sealed class Verdacht
    {
        static readonly double[] P =  { 0.995, 0.8, 0.55, 0.3, 0.15 },
            Pv =  { 0.62, 0.12, 0.12, 0.09, 0.05 };

        const double Rauschen = 0.02;
        public readonly int N;
        readonly int[][] braucht;
        readonly int[] a,
            b;
        readonly double[,] w;
        readonly List<Tuple<bool[], bool>> gesehen = new List<Tuple<bool[], bool>>();
        readonly Random zufall = new Random(7);

        public Verdacht(int n, int[][] brauchtListe, double[] vorwissen)
        {
            N = n;
            braucht = brauchtListe;
            var la = new List<int> { -1 };
            var lb = new List<int> { -1 };
            for (int i = 0; i < n; i++)
            {
                la.Add(i);
                lb.Add(-1);
            }
            for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                la.Add(i);
                lb.Add(j);
            }
            a = la.ToArray();
            b = lb.ToArray();
            w = new double[a.Length, P.Length];
            double s1 = vorwissen.Sum(),
                s2 = 0;
            for (int h = 1 + n; h < a.Length; h++)
                s2 += vorwissen[a[h]] * vorwissen[b[h]];
            for (int h = 0; h < a.Length; h++)
            {
                double v =
                    h == 0 ? 0.03
                    : b[h] < 0 ? 0.80 * vorwissen[a[h]] / s1
                    : 0.17 * vorwissen[a[h]] * vorwissen[b[h]] / s2;
                for (int p = 0; p < P.Length; p++)
                    w[h, p] = v * Pv[p];
            }
        }

        public bool[] Mit(IEnumerable<int> mods)
        {
            var s = new bool[N];
            var o = new Stack<int>(mods);
            while (o.Count > 0)
            {
                int i = o.Pop();
                if (s[i])
                    continue;
                s[i] = true;
                foreach (var x in braucht[i])
                    o.Push(x);
            }
            return s;
        }

        bool In(int h, bool[] s) => a[h] < 0 || s[a[h]] && (b[h] < 0 || s[b[h]]);

        public void Merken(bool[] satz, bool schlecht)
        {
            gesehen.Add(Tuple.Create((bool[])satz.Clone(), schlecht));
            double summe = 0;
            for (int h = 0; h < a.Length; h++)
            {
                bool drin = In(h, satz);
                for (int p = 0; p < P.Length; p++)
                {
                    double q = drin ? P[p] + (1 - P[p]) * Rauschen : Rauschen;
                    summe += w[h, p] *= schlecht ? q : 1 - q;
                }
            }
            for (int h = 0; h < a.Length; h++)
            for (int p = 0; p < P.Length; p++)
                w[h, p] /= summe;
        }

        double Gewicht(int h)
        {
            double s = 0;
            for (int p = 0; p < P.Length; p++)
                s += w[h, p];
            return s;
        }

        public bool[] Feld()
        {
            foreach (var s in gesehen.Where(x => x.Item2).Select(x => x.Item1).OrderBy(x => x.Count(y => y)))
            {
                double m = 0;
                for (int h = 1; h < a.Length; h++)
                    if (In(h, s))
                        m += Gewicht(h);
                if (m > 0.2)
                    return s;
            }
            return Enumerable.Repeat(true, N).ToArray();
        }

        public sealed class Tipp
        {
            public int A,
                B;
            public double Sicher,
                Haeufig;
            public int Zahl =>
                A < 0 ? 0
                : B < 0 ? 1
                : 2;
        }

        public Tipp Bester()
        {
            var f = Feld();
            double summe = 0,
                best = -1;
            int bh = 0;
            for (int h = 0; h < a.Length; h++)
                if (In(h, f))
                {
                    var g = Gewicht(h);
                    summe += g;
                    if (g > best)
                    {
                        best = g;
                        bh = h;
                    }
                }
            double e = 0;
            for (int p = 0; p < P.Length; p++)
                e += w[bh, p] * P[p];
            return new Tipp
            {
                A = a[bh],
                B = b[bh],
                Sicher = best / summe,
                Haeufig = e / best,
            };
        }

        public double[] JeMod()
        {
            var f = Feld();
            var r = new double[N];
            double summe = 0;
            for (int h = 0; h < a.Length; h++)
                if (In(h, f))
                {
                    var g = Gewicht(h);
                    summe += g;
                    if (a[h] >= 0)
                    {
                        r[a[h]] += g;
                        if (b[h] >= 0)
                            r[b[h]] += g;
                    }
                }
            for (int i = 0; i < N; i++)
                r[i] /= summe;
            return r;
        }

        static double H(double x) => x <= 0 || x >= 1 ? 0 : -(x * Math.Log(x, 2) + (1 - x) * Math.Log(1 - x, 2));

        public bool[] Naechster(ICollection<bool[]> laufend)
        {
            var f = Feld();
            var im = Enumerable.Range(0, N).Where(i => f[i]).ToList();
            var g = JeMod();
            var nach = im.OrderByDescending(i => g[i]).ToList();
            var l = new List<bool[]>();
            void Dazu(IEnumerable<int> x)
            {
                var s = Mit(x);
                if (s.Any(y => y))
                    l.Add(s);
            }
            var best = Bester();
            if (best.Zahl == 1)
                Dazu(new[] { best.A });
            if (best.Zahl == 2)
            {
                Dazu(new[] { best.A, best.B });
                Dazu(new[] { best.A });
                Dazu(new[] { best.B });
            }
            if (best.A >= 0)
                Dazu(im.Where(i => i != best.A));
            for (int n = 1; n < nach.Count; n = n < 8 ? n + 1 : n + 1 + n / 8)
            {
                Dazu(nach.Take(n));
                Dazu(nach.Skip(n));
            }

            for (int k = 0; k < 260; k++)
            {
                double anteil = 0.2 + 0.7 * zufall.NextDouble();
                Dazu(im.Where(i => zufall.NextDouble() < anteil));
            }
            var vor = laufend.FirstOrDefault();
            double besser = -1;
            bool[] wahl = null;
            foreach (var s in l)
            {
                double v = Wert(s, vor, f) - 0.002 * s.Count(x => x) / N;
                if (v > besser + 1e-9)
                {
                    besser = v;
                    wahl = s;
                }
            }
            return wahl ?? f;
        }

        double Wert(bool[] s, bool[] vor, bool[] f)
        {
            var t = new double[4, P.Length];
            double summe = 0;
            for (int h = 0; h < a.Length; h++)
                if (In(h, f))
                {
                    int m = (In(h, s) ? 1 : 0) + (vor != null && In(h, vor) ? 2 : 0);
                    for (int p = 0; p < P.Length; p++)
                    {
                        t[m, p] += w[h, p];
                        summe += w[h, p];
                    }
                }
            double bb = 0,
                bg = 0,
                gb = 0,
                gg = 0,
                bedingt = 0;
            for (int m = 0; m < 4; m++)
            for (int p = 0; p < P.Length; p++)
            {
                double x = t[m, p] / summe;
                if (x == 0)
                    continue;
                double q = P[p] + (1 - P[p]) * Rauschen,
                    q1 = (m & 1) != 0 ? q : Rauschen,
                    q2 = vor == null ? 0
                    : (m & 2) != 0 ? q
                    : Rauschen;
                bb += x * q1 * q2;
                bg += x * q1 * (1 - q2);
                gb += x * (1 - q1) * q2;
                gg += x * (1 - q1) * (1 - q2);
                bedingt += x * (H(q1) + H(q2));
            }
            double e = 0;
            foreach (var x in new[] { bb, bg, gb, gg })
                if (x > 0)
                    e -= x * Math.Log(x, 2);
            return e - bedingt;
        }

        public bool AlleinSchlecht(bool[] satz) => gesehen.Any(x => x.Item2 && !x.Item1.Where((y, i) => y && !satz[i]).Any());

        public IEnumerable<Tuple<bool[], bool>> Gesehen => gesehen;
    }
}
