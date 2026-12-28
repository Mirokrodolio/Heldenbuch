using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ancaria.Zentrale
{
    public static class Bilder
    {
        struct Schnitt
        {
            public string Datei;
            public Rect Feld;
            public Color Ton;
        }

        static readonly Schnitt[] Karten =
        {
            new Schnitt
            {
                Datei = "loading0.bmp",
                Feld = new Rect(66, 96, 300, 400),
                Ton = Color.FromRgb(0x3A, 0x2A, 0x5C),
            },
            new Schnitt
            {
                Datei = "loading1.bmp",
                Feld = new Rect(60, 100, 300, 420),
                Ton = Color.FromRgb(0x5C, 0x22, 0x1C),
            },
            new Schnitt
            {
                Datei = "LoadingUW00.bmp",
                Feld = new Rect(300, 98, 440, 560),
                Ton = Color.FromRgb(0x08, 0x6A, 0x66),
            },
            new Schnitt
            {
                Datei = "savegame.bmp",
                Feld = new Rect(242, 60, 540, 560),
                Ton = Color.FromRgb(0x24, 0x4C, 0x58),
            },
            new Schnitt
            {
                Datei = "LoadingUW00.bmp",
                Feld = new Rect(0, 100, 330, 420),
                Ton = Color.FromRgb(0x08, 0x5A, 0x6A),
            },
            new Schnitt
            {
                Datei = "loadgame.bmp",
                Feld = new Rect(300, 60, 300, 330),
                Ton = Color.FromRgb(0x3E, 0x30, 0x50),
            },
            new Schnitt
            {
                Datei = "LoadingUW00.bmp",
                Feld = new Rect(690, 110, 330, 420),
                Ton = Color.FromRgb(0x0A, 0x55, 0x50),
            },
        };
        static readonly Dictionary<string, BitmapSource> Lager = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);

        public static BitmapSource Datei(string spiel, string name, int breite = 0)
        {
            if (spiel == null)
                return null;
            var p = System.IO.Path.Combine(spiel, "PAK", name);
            var k = p + "|" + breite;
            if (Lager.TryGetValue(k, out var b))
                return b;
            try
            {
                if (File.Exists(p))
                {
                    var i = new BitmapImage();
                    i.BeginInit();
                    i.CacheOption = BitmapCacheOption.OnLoad;
                    i.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    if (breite > 0)
                        i.DecodePixelWidth = breite;
                    i.UriSource = new Uri(p);
                    i.EndInit();
                    b = new FormatConvertedBitmap(i, PixelFormats.Bgr32, null, 0);
                    b.Freeze();
                }
            }
            catch (Exception e)
                when (e is IOException
                    || e is NotSupportedException
                    || e is FileFormatException
                    || e is UnauthorizedAccessException
                    || e is System.Runtime.InteropServices.COMException
                    || e is OverflowException
                    || e is ArgumentException
                )
            {
                b = null;
            }
            return Lager[k] = b;
        }

        public static Brush Karte(string spiel, int nr)
        {
            var s = Karten[((nr % Karten.Length) + Karten.Length) % Karten.Length];
            var b = Datei(spiel, s.Datei);
            if (b == null)
                return Eigene(s.Ton);
            double fx = b.PixelWidth / 1024.0,
                fy = b.PixelHeight / 768.0;
            var p = new ImageBrush(b)
            {
                Stretch = Stretch.UniformToFill,
                AlignmentX = AlignmentX.Center,
                AlignmentY = AlignmentY.Top,
                ViewboxUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(
                    s.Feld.X * fx * b.Width / b.PixelWidth,
                    s.Feld.Y * fy * b.Height / b.PixelHeight,
                    s.Feld.Width * fx * b.Width / b.PixelWidth,
                    s.Feld.Height * fy * b.Height / b.PixelHeight
                ),
            };
            p.Freeze();
            return p;
        }

        public static Color Ton(int nr) => Karten[((nr % Karten.Length) + Karten.Length) % Karten.Length].Ton;

        static Brush Eigene(Color c)
        {
            var g = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.28),
                GradientOrigin = new Point(0.5, 0.22),
                RadiusX = 0.95,
                RadiusY = 0.75,
            };
            g.GradientStops.Add(new GradientStop(Hell(c, 1.55), 0));
            g.GradientStops.Add(new GradientStop(c, 0.45));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(3, 16, 15), 1));
            g.Freeze();
            return g;
        }

        static Color Hell(Color c, double f) =>
            Color.FromRgb((byte)Math.Min(255, c.R * f), (byte)Math.Min(255, c.G * f), (byte)Math.Min(255, c.B * f));

        public static Brush Hintergrund(string spiel)
        {
            var b = Datei(spiel, "LoadingUW00.bmp", 24);
            if (b == null)
                return Eigene(Color.FromRgb(0x3C, 0x22, 0x12));
            var p = new ImageBrush(b)
            {
                Stretch = Stretch.UniformToFill,
                ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
                Viewbox = new Rect(0.02, 0.15, 0.96, 0.7),
            };
            RenderOptions.SetBitmapScalingMode(p, BitmapScalingMode.HighQuality);
            p.Freeze();
            return p;
        }

        static string Buchdatei(string p) =>
            System.IO.Path.Combine(
                Ancaria.Kern.Spielbilder.Buchseiten.Offen ?? System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "buch"),
                p
            );

        public static Brush Leder()
        {
            var p = Buchdatei(@"bilder\leder.jpg");
            if (!File.Exists(p))
                return null;
            try
            {
                var b = new BitmapImage();
                b.BeginInit();
                b.CacheOption = BitmapCacheOption.OnLoad;
                b.UriSource = new Uri(p);
                b.EndInit();
                b.Freeze();
                var k = new ImageBrush(b)
                {
                    TileMode = TileMode.Tile,
                    ViewportUnits = BrushMappingMode.Absolute,
                    Viewport = new Rect(0, 0, 420, 420.0 * b.PixelHeight / b.PixelWidth),
                };
                k.Freeze();
                return k;
            }
            catch (Exception e) when (e is IOException || e is NotSupportedException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static FontFamily Buchschrift(string name) =>
            File.Exists(Buchdatei(@"schrift\buch_titel.ttf")) ? new FontFamily(new Uri(Buchdatei(@"schrift\")), "./#" + name) : null;

        public static BitmapSource Stand(ushort[] w)
        {
            if (w == null)
                return null;
            var d = new byte[128 * 96 * 4];
            bool leer = true;
            for (int i = 0; i < w.Length; i++)
            {
                int v = w[i];
                d[4 * i] = (byte)((v & 15) * 17);
                d[4 * i + 1] = (byte)((v >> 4 & 15) * 17);
                d[4 * i + 2] = (byte)((v >> 8 & 15) * 17);
                if ((v & 0xFFF) != 0)
                    leer = false;
            }
            if (leer)
                return null;
            var b = BitmapSource.Create(128, 96, 96, 96, PixelFormats.Bgr32, null, d, 512);
            b.Freeze();
            return b;
        }

        public static FontFamily Titelschrift(string spiel)
        {
            if (spiel == null)
                return null;
            var p = System.IO.Path.Combine(spiel, "font", "ANTQS__.TTF");
            try
            {
                if (!File.Exists(p))
                    return null;
                var g = new GlyphTypeface(new Uri(p));
                foreach (var z in "ÄÖÜäöüßaz09")
                    if (!g.CharacterToGlyphMap.ContainsKey(z))
                        return null;
                string n = null;
                foreach (var x in g.Win32FamilyNames.Values)
                {
                    n = x;
                    break;
                }
                return n == null
                    ? null
                    : new FontFamily(new Uri(System.IO.Path.GetDirectoryName(p) + "\\"), "./#" + n + ", Palatino Linotype, Georgia");
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
