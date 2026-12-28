using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Ancaria.Kern.Spielbilder
{
    static class Malen
    {
        static double Kern(double x)
        {
            x = Math.Abs(x);
            if (x < 1e-8)
                return 1;
            if (x >= 3)
                return 0;
            x *= Math.PI;
            return 3 * Math.Sin(x) * Math.Sin(x / 3) / (x * x);
        }

        public static Rohbild Skaliert(this Rohbild q, int b, int h, double x0 = 0, double y0 = 0, double x1 = 0, double y1 = 0)
        {
            if (x1 <= x0)
            {
                x1 = q.B;
                y1 = q.H;
            }
            var a = new float[4 * q.B * q.H];
            for (int i = 0; i < a.Length; i += 4)
            {
                float d = q.D[i + 3] / 255f;
                a[i] = q.D[i] * d;
                a[i + 1] = q.D[i + 1] * d;
                a[i + 2] = q.D[i + 2] * d;
                a[i + 3] = q.D[i + 3];
            }
            int cx0 = Math.Max(0, (int)Math.Floor(x0)),
                cx1 = Math.Min(q.B, (int)Math.Ceiling(x1)),
                cy0 = Math.Max(0, (int)Math.Floor(y0)),
                cy1 = Math.Min(q.H, (int)Math.Ceiling(y1));
            void Gewichte(double von, double bis, int n, int lo, int hi, out int[] ab, out float[][] g)
            {
                double f = (bis - von) / n,
                    s = Math.Max(1, f);
                ab = new int[n];
                g = new float[n][];
                for (int i = 0; i < n; i++)
                {
                    double m = von + (i + .5) * f;
                    int l = Math.Max(lo, (int)Math.Floor(m - 3 * s)),
                        r = Math.Min(hi, (int)Math.Ceiling(m + 3 * s));
                    if (r <= l)
                    {
                        l = Math.Min(Math.Max(lo, (int)m), hi - 1);
                        r = l + 1;
                    }
                    var w = new float[r - l];
                    double z = 0;
                    for (int k = l; k < r; k++)
                        z += w[k - l] = (float)Kern((k + .5 - m) / s);
                    if (Math.Abs(z) < 1e-6)
                    {
                        w[0] = 1;
                        z = 1;
                    }
                    for (int k = 0; k < w.Length; k++)
                        w[k] = (float)(w[k] / z);
                    ab[i] = l;
                    g[i] = w;
                }
            }
            Gewichte(x0, x1, b, cx0, cx1, out var ax, out var gx);
            Gewichte(y0, y1, h, cy0, cy1, out var ay, out var gy);
            var t = new float[4 * b * q.H];
            var aus = new Rohbild(b, h);
            Parallel.For(cy0, cy1, y =>
            {
                for (int x = 0; x < b; x++)
                {
                    var w = gx[x];
                    int o = 4 * (y * q.B + ax[x]);
                    float r = 0,
                        g = 0,
                        bl = 0,
                        d = 0;
                    for (int k = 0; k < w.Length; k++, o += 4)
                    {
                        float v = w[k];
                        r += v * a[o];
                        g += v * a[o + 1];
                        bl += v * a[o + 2];
                        d += v * a[o + 3];
                    }
                    o = 4 * (y * b + x);
                    t[o] = r;
                    t[o + 1] = g;
                    t[o + 2] = bl;
                    t[o + 3] = d;
                }
            });
            Parallel.For(0, h, y =>
            {
                var w = gy[y];
                for (int x = 0; x < b; x++)
                {
                    float r = 0,
                        g = 0,
                        bl = 0,
                        d = 0;
                    int o = 4 * (ay[y] * b + x);
                    for (int k = 0; k < w.Length; k++, o += 4 * b)
                    {
                        float v = w[k];
                        r += v * t[o];
                        g += v * t[o + 1];
                        bl += v * t[o + 2];
                        d += v * t[o + 3];
                    }
                    o = 4 * (y * b + x);
                    if (d < .5f)
                        continue;
                    float f = 255 / Math.Max(d, 1);
                    aus.D[o] = Byte(r * f);
                    aus.D[o + 1] = Byte(g * f);
                    aus.D[o + 2] = Byte(bl * f);
                    aus.D[o + 3] = Byte(d);
                }
            });
            return aus;
        }

        public static byte Byte(double v) =>
            v <= 0 ? (byte)0
            : v >= 255 ? (byte)255
            : (byte)(v + .5);

        public static Rohbild Teil(this Rohbild q, int x0, int y0, int x1, int y1)
        {
            var r = new Rohbild(x1 - x0, y1 - y0);
            for (int y = 0; y < r.H; y++)
                Buffer.BlockCopy(q.D, 4 * ((y + y0) * q.B + x0), r.D, 4 * y * r.B, 4 * r.B);
            return r;
        }

        public static Rohbild Gespiegelt(this Rohbild q, bool quer, bool hoch)
        {
            var r = new Rohbild(q.B, q.H);
            for (int y = 0; y < q.H; y++)
            for (int x = 0; x < q.B; x++)
                Buffer.BlockCopy(q.D, 4 * ((hoch ? q.H - 1 - y : y) * q.B + (quer ? q.B - 1 - x : x)), r.D, 4 * (y * q.B + x), 4);
            return r;
        }

        public static Rohbild Deckend(this Rohbild q, int r = 0, int g = 0, int b = 0)
        {
            for (int i = 0; i < q.D.Length; i += 4)
            {
                int a = q.D[i + 3];
                q.D[i] = (byte)((q.D[i] * a + r * (255 - a)) / 255);
                q.D[i + 1] = (byte)((q.D[i + 1] * a + g * (255 - a)) / 255);
                q.D[i + 2] = (byte)((q.D[i + 2] * a + b * (255 - a)) / 255);
                q.D[i + 3] = 255;
            }
            return q;
        }

        public static void Auflegen(this Rohbild u, Rohbild o, int x0, int y0)
        {
            for (int y = Math.Max(0, -y0); y < o.H && y + y0 < u.H; y++)
            for (int x = Math.Max(0, -x0); x < o.B && x + x0 < u.B; x++)
            {
                int p = 4 * (y * o.B + x),
                    z = 4 * ((y + y0) * u.B + x + x0);
                double a = o.D[p + 3] / 255.0,
                    ua = u.D[z + 3] / 255.0,
                    n = a + ua * (1 - a);
                if (n <= 0)
                    continue;
                for (int k = 0; k < 3; k++)
                    u.D[z + k] = Byte((o.D[p + k] * a + u.D[z + k] * ua * (1 - a)) / n);
                u.D[z + 3] = Byte(255 * n);
            }
        }

        public static float[] Weich(float[] a, int b, int h, double s)
        {
            int r = Math.Max(1, (int)Math.Round((Math.Sqrt(4 * s * s + 1) - 1) / 2));
            var t = new float[a.Length];
            a = (float[])a.Clone();
            for (int k = 0; k < 3; k++)
            {
                Zug(a, t, b, h, 1, b, r);
                Zug(t, a, h, b, b, 1, r);
            }
            return a;
            void Zug(float[] q, float[] z, int n, int m, int schritt, int reihe, int w) => Parallel.For(0, m, j =>
                {
                    int o = j * reihe;
                    double su = 0;
                    for (int i = -w; i <= w; i++)
                        su += q[o + Math.Min(Math.Max(i, 0), n - 1) * schritt];
                    for (int i = 0; i < n; i++)
                    {
                        z[o + i * schritt] = (float)(su / (2 * w + 1));
                        su += q[o + Math.Min(i + w + 1, n - 1) * schritt] - q[o + Math.Max(i - w, 0) * schritt];
                    }
                });
        }

        public static float[] Wolke(int b, int h, double zelle, int saat, int stufen)
        {
            var aus = new float[b * h];
            double st = 1;
            for (int s = 0; s < stufen; s++, st *= .55, zelle = Math.Max(2, zelle / 2))
            {
                int gb = (int)(b / zelle) + 3,
                    gh = (int)(h / zelle) + 3;
                var r = new Random(saat + s);
                var g = new float[gb * gh];
                for (int i = 0; i < g.Length; i++)
                    g[i] = (float)(r.NextDouble() * 2 - 1);
                double z = zelle,
                    w = st / 1.6;
                Parallel.For(0, h, y =>
                {
                    double v = y / z;
                    int j = (int)v;
                    v -= j;
                    v = v * v * (3 - 2 * v);
                    for (int x = 0; x < b; x++)
                    {
                        double u = x / z;
                        int i = (int)u;
                        u -= i;
                        u = u * u * (3 - 2 * u);
                        int o = j * gb + i;
                        aus[y * b + x] += (float)(
                            w * ((g[o] * (1 - u) + g[o + 1] * u) * (1 - v) + (g[o + gb] * (1 - u) + g[o + gb + 1] * u) * v)
                        );
                    }
                });
            }
            return aus;
        }

        public static void Ablegen(this Rohbild r, string datei, bool klein = false)
        {
            bool deckt = klein || r.B >= 700;
            for (int i = 3; i < r.D.Length && deckt; i += 4)
                deckt = r.D[i] == 255;
            File.WriteAllBytes(datei, deckt ? r.Jpg(90) : r.Png());
        }

        public static byte[] Jpg(this Rohbild r, long guete)
        {
            using (var b = new System.Drawing.Bitmap(r.B, r.H, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
            {
                var d = b.LockBits(
                    new System.Drawing.Rectangle(0, 0, r.B, r.H),
                    System.Drawing.Imaging.ImageLockMode.WriteOnly,
                    b.PixelFormat
                );
                var z = new byte[3 * r.B];
                for (int y = 0; y < r.H; y++)
                {
                    for (int x = 0, q = 4 * y * r.B; x < r.B; x++, q += 4)
                    {
                        z[3 * x] = r.D[q + 2];
                        z[3 * x + 1] = r.D[q + 1];
                        z[3 * x + 2] = r.D[q];
                    }
                    System.Runtime.InteropServices.Marshal.Copy(z, 0, d.Scan0 + y * d.Stride, z.Length);
                }
                b.UnlockBits(d);
                using (var s = new MemoryStream())
                using (var p = new System.Drawing.Imaging.EncoderParameters(1))
                {
                    p.Param[0] = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality, guete);
                    b.Save(
                        s,
                        System
                            .Drawing.Imaging.ImageCodecInfo.GetImageEncoders()
                            .First(c => c.FormatID == System.Drawing.Imaging.ImageFormat.Jpeg.Guid),
                        p
                    );
                    return s.ToArray();
                }
            }
        }

        public static Rohbild Lies(string datei)
        {
            using (var s = new MemoryStream(File.ReadAllBytes(datei)))
            using (var b = new System.Drawing.Bitmap(s))
            using (
                var c = b.Clone(new System.Drawing.Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.PixelFormat.Format32bppArgb)
            )
            {
                var r = new Rohbild(c.Width, c.Height);
                var d = c.LockBits(
                    new System.Drawing.Rectangle(0, 0, r.B, r.H),
                    System.Drawing.Imaging.ImageLockMode.ReadOnly,
                    c.PixelFormat
                );
                for (int y = 0; y < r.H; y++)
                    System.Runtime.InteropServices.Marshal.Copy(d.Scan0 + y * d.Stride, r.D, 4 * y * r.B, 4 * r.B);
                c.UnlockBits(d);
                for (int i = 0; i < r.D.Length; i += 4)
                {
                    var t = r.D[i];
                    r.D[i] = r.D[i + 2];
                    r.D[i + 2] = t;
                }
                return r;
            }
        }
    }
}
