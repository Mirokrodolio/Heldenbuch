using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Ancaria.Kern.Karte
{
    public sealed class Kartenblatt
    {
        public string Id;
        public int Breite,
            Hoehe,
            Stufen;
        public double Kx,
            Ky,
            Ox,
            Oy;
    }

    public sealed class Weltkarte : IDisposable
    {
        public const int Stueck = 512;
        const int Versatz = 25600,
            Verkleinert = 8;
        public static readonly Kartenblatt Spiel = new Kartenblatt
        {
            Id = "spiel",
            Breite = 51200,
            Hoehe = 25600,
            Stufen = 7,
            Kx = 4,
            Ky = 2,
            Ox = Versatz + 256,
            Oy = 0,
        };
        public static readonly Kartenblatt Papier = new Kartenblatt
        {
            Id = "papier",
            Breite = 2048,
            Hoehe = 2816,
            Stufen = 4,
            Kx = 0.357408,
            Ky = 0.357936,
            Ox = 1018.75,
            Oy = -186.947,
        };
        static readonly byte[] Leer = { 0x19, 0x17, 0x06 };

        readonly TexturPak pak;
        readonly Lazy<byte[]> uebersicht,
            papier;
        readonly Dictionary<string, LinkedListNode<KeyValuePair<string, byte[]>>> merker =
            new Dictionary<string, LinkedListNode<KeyValuePair<string, byte[]>>>();
        readonly LinkedList<KeyValuePair<string, byte[]>> folge = new LinkedList<KeyValuePair<string, byte[]>>();
        readonly SemaphoreSlim rechner = new SemaphoreSlim(Math.Max(1, Math.Min(3, Environment.ProcessorCount / 2)));

        public Weltkarte(string spielordner)
        {
            pak = new TexturPak(Path.Combine(spielordner, "PAK", "texture.pak"), "MINIMAP", "UI_WORLDMAP");
            uebersicht = new Lazy<byte[]>(BaueUebersicht);
            papier = new Lazy<byte[]>(BauePapier);
        }

        public bool HatSpielbild => pak.Namen.Any(n => n.StartsWith("MINIMAP", StringComparison.OrdinalIgnoreCase));

        public static Kartenblatt Blatt(string id) =>
            id == Spiel.Id ? Spiel
            : id == Papier.Id ? Papier
            : null;

        public void Vorbereiten()
        {
            var a = uebersicht.Value;
            var b = papier.Value;
        }

        public byte[] Hole(string id, int stufe, int x, int y)
        {
            var blatt = Blatt(id);
            if (blatt == null || stufe < 0 || stufe >= blatt.Stufen || x < 0 || y < 0)
                return null;
            int schritt = Stueck << stufe;
            if ((long)x * schritt >= blatt.Breite || (long)y * schritt >= blatt.Hoehe)
                return null;
            string s = id + "/" + stufe + "/" + x + "/" + y;
            lock (merker)
                if (merker.TryGetValue(s, out var da))
                {
                    folge.Remove(da);
                    folge.AddFirst(da);
                    return da.Value.Value;
                }
            rechner.Wait();
            byte[] jpeg;
            try
            {
                using (var bild = Rechne(blatt, stufe, x, y))
                    jpeg = Jpeg(bild);
            }
            finally
            {
                rechner.Release();
            }
            lock (merker)
                if (!merker.ContainsKey(s))
                {
                    merker[s] = folge.AddFirst(new KeyValuePair<string, byte[]>(s, jpeg));
                    while (folge.Count > 400)
                    {
                        merker.Remove(folge.Last.Value.Key);
                        folge.RemoveLast();
                    }
                }
            return jpeg;
        }

        Bitmap Rechne(Kartenblatt blatt, int stufe, int x, int y)
        {
            int schritt = Stueck << stufe;
            if (blatt == Papier)
                return Ausschnitt(papier.Value, Papier.Breite, Papier.Hoehe, x * schritt, y * schritt, schritt);
            if (stufe >= 3)
                return Ausschnitt(
                    uebersicht.Value,
                    Spiel.Breite / Verkleinert,
                    Spiel.Hoehe / Verkleinert,
                    x * schritt / Verkleinert,
                    y * schritt / Verkleinert,
                    schritt / Verkleinert
                );

            int f = 1 << stufe,
                kante = 256 / f,
                x0 = x * schritt - Versatz,
                y0 = y * schritt;
            var ziel = Neu(Stueck, Stueck, out var punkte);
            var stellen = new List<(int a, int b)>();
            for (int a = Boden(x0, 256); a * 256 < x0 + schritt; a++)
            for (int b = Boden(y0, 128) - 1; b * 128 < y0 + schritt; b++)
                if (((a + b) & 1) == 0)
                    stellen.Add((a, b));
            Parallel.ForEach(stellen, new ParallelOptions { MaxDegreeOfParallelism = 4 }, s =>
            {
                var klein = Sektor((s.a + s.b) / 2, (s.b - s.a) / 2, f);
                if (klein == null)
                    return;
                int zx = (s.a * 256 - x0) / f,
                    zy = (s.b * 128 - y0) / f;
                for (int j = Math.Max(0, -zy); j < kante && zy + j < Stueck; j++)
                {
                    int von = Math.Max(0, -zx),
                        bis = Math.Min(kante, Stueck - zx);
                    if (bis > von)
                        Buffer.BlockCopy(klein, (j * kante + von) * 3, punkte, ((zy + j) * Stueck + zx + von) * 3, (bis - von) * 3);
                }
            });
            Schreibe(ziel, punkte);
            return ziel;
        }

        static int Boden(int a, int b) => (int)Math.Floor(a / (double)b);

        byte[] Sektor(int gx, int gy, int f)
        {
            if (gx < 0 || gy < 0 || gx > 99 || gy > 99)
                return null;
            var p = pak.Bild("MINIMAP" + gx.ToString("000") + gy.ToString("000") + ".TGA", 65536, out var art);
            if (p == null || art != 4)
                return null;
            int k = 256 / f;
            var aus = new byte[k * k * 3];
            for (int y = 0, z = 0; y < k; y++)
            for (int x = 0; x < k; x++, z += 3)
            {
                int r = 0,
                    g = 0,
                    b = 0;
                for (int j = 0; j < f; j++)
                for (int i = 0, q = ((y * f + j) * 256 + x * f) * 2; i < f; i++, q += 2)
                {
                    b += p[q] & 15;
                    g += p[q] >> 4;
                    r += p[q + 1] & 15;
                }
                if ((r | g | b) == 0)
                {
                    aus[z] = Leer[0];
                    aus[z + 1] = Leer[1];
                    aus[z + 2] = Leer[2];
                }
                else
                {
                    int n = f * f;
                    aus[z] = (byte)(b * 17 / n);
                    aus[z + 1] = (byte)(g * 17 / n);
                    aus[z + 2] = (byte)(r * 17 / n);
                }
            }
            return aus;
        }

        byte[] BaueUebersicht()
        {
            int w = Spiel.Breite / Verkleinert,
                h = Spiel.Hoehe / Verkleinert,
                k = 256 / Verkleinert;
            var aus = new byte[w * h * 3];
            Fuelle(aus);
            var namen = pak.Namen.Where(n => n.Length == 17 && n.StartsWith("MINIMAP", StringComparison.OrdinalIgnoreCase)).ToArray();
            Parallel.ForEach(namen, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, n =>
            {
                if (!int.TryParse(n.Substring(7, 3), out int gx) || !int.TryParse(n.Substring(10, 3), out int gy))
                    return;
                var s = Sektor(gx, gy, Verkleinert);
                if (s == null)
                    return;
                int x = ((gx - gy) * 256 + Versatz) / Verkleinert,
                    y = (gx + gy) * 128 / Verkleinert;
                if (x < 0 || x + k > w)
                    return;
                for (int j = 0; j < k && y + j < h; j++)
                    Buffer.BlockCopy(s, j * k * 3, aus, ((y + j) * w + x) * 3, k * 3);
            });
            return aus;
        }

        byte[] BauePapier()
        {
            var aus = new byte[Papier.Breite * Papier.Hoehe * 3];
            Fuelle(aus);
            for (int zeile = 0; zeile < 11; zeile++)
            for (int spalte = 0; spalte < 8; spalte++)
            {
                var p = pak.Bild(
                    zeile < 3 ? "UI_WORLDMAPUW" + zeile + spalte + ".TGA" : "UI_WORLDMAPX" + (zeile - 3) + spalte + ".TGA",
                    65536,
                    out var art
                );
                if (p == null || art != 6)
                    continue;
                for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    int q = (y * 256 + x) * 4,
                        z = ((zeile * 256 + y) * Papier.Breite + spalte * 256 + x) * 3;
                    if ((p[q] | p[q + 1] | p[q + 2]) != 0)
                    {
                        aus[z] = p[q];
                        aus[z + 1] = p[q + 1];
                        aus[z + 2] = p[q + 2];
                    }
                }
            }
            return aus;
        }

        static void Fuelle(byte[] b)
        {
            for (int i = 0; i + 2 < b.Length; i += 3)
            {
                b[i] = Leer[0];
                b[i + 1] = Leer[1];
                b[i + 2] = Leer[2];
            }
        }

        static Bitmap Ausschnitt(byte[] quelle, int w, int h, int x0, int y0, int kante)
        {
            var teil = Neu(kante, kante, out var p);
            for (int j = 0; j < kante && y0 + j < h; j++)
            {
                int n = Math.Min(kante, w - x0);
                if (n > 0)
                    Buffer.BlockCopy(quelle, ((y0 + j) * w + x0) * 3, p, j * kante * 3, n * 3);
            }
            Schreibe(teil, p);
            if (kante == Stueck)
                return teil;
            var ziel = new Bitmap(Stueck, Stueck, PixelFormat.Format24bppRgb);
            using (teil)
            using (var g = Graphics.FromImage(ziel))
            using (var a = new ImageAttributes())
            {
                a.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(teil, new Rectangle(0, 0, Stueck, Stueck), 0, 0, kante, kante, GraphicsUnit.Pixel, a);
            }
            return ziel;
        }

        static Bitmap Neu(int w, int h, out byte[] punkte)
        {
            punkte = new byte[w * h * 3];
            Fuelle(punkte);
            return new Bitmap(w, h, PixelFormat.Format24bppRgb);
        }

        static void Schreibe(Bitmap b, byte[] p)
        {
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            try
            {
                for (int y = 0; y < b.Height; y++)
                    Marshal.Copy(p, y * b.Width * 3, d.Scan0 + y * d.Stride, b.Width * 3);
            }
            finally
            {
                b.UnlockBits(d);
            }
        }

        static readonly ImageCodecInfo JpegArt = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);

        static byte[] Jpeg(Bitmap b)
        {
            using (var s = new MemoryStream())
            using (var p = new EncoderParameters(1))
            {
                p.Param[0] = new EncoderParameter(Encoder.Quality, 84L);
                b.Save(s, JpegArt, p);
                return s.ToArray();
            }
        }

        public void Dispose() => pak.Dispose();
    }
}
