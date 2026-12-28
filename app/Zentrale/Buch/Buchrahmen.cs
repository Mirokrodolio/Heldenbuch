using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale
{
    public sealed class Buchrahmen
    {
        public const double Verhaeltnis = 112 / 62.0;
        const double BL = .9 / 112,
            BR = 111.1 / 112,
            BO = .8 / 62,
            BU = 61.2 / 62;

        [StructLayout(LayoutKind.Sequential)]
        public struct R
        {
            public int l,
                o,
                r,
                u;
            public int B => r - l;
            public int H => u - o;

            public override string ToString() => $"{l},{o} {B}x{H}";
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct P
        {
            public int x,
                y;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Mi
        {
            public int gross;
            public R ganz,
                arbeit;
            public int art;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Weich
        {
            public int was;

            [MarshalAs(UnmanagedType.Bool)]
            public bool an;
            public IntPtr flaeche;

            [MarshalAs(UnmanagedType.Bool)]
            public bool gross;
        }

        delegate IntPtr Unter(IntPtr h, int m, IntPtr w, IntPtr l, IntPtr id, IntPtr d);

        [DllImport("comctl32")]
        static extern bool SetWindowSubclass(IntPtr h, Unter s, IntPtr id, IntPtr d);

        [DllImport("comctl32")]
        static extern IntPtr DefSubclassProc(IntPtr h, int m, IntPtr w, IntPtr l);

        [DllImport("dwmapi")]
        static extern int DwmIsCompositionEnabled([MarshalAs(UnmanagedType.Bool)] out bool an);

        [DllImport("dwmapi")]
        static extern int DwmEnableBlurBehindWindow(IntPtr h, ref Weich b);

        [DllImport("dwmapi")]
        static extern int DwmSetWindowAttribute(IntPtr h, int was, ref int wert, int laenge);

        [DllImport("gdi32")]
        static extern IntPtr CreateRectRgn(int a, int b, int c, int d);

        [DllImport("gdi32")]
        static extern bool DeleteObject(IntPtr o);

        [DllImport("user32")]
        static extern int GetWindowLong(IntPtr h, int i);

        [DllImport("user32")]
        static extern int SetWindowLong(IntPtr h, int i, int v);

        [DllImport("user32")]
        static extern bool SetLayeredWindowAttributes(IntPtr h, uint f, byte a, uint w);

        [DllImport("user32")]
        static extern bool GetWindowRect(IntPtr h, out R r);

        [DllImport("user32")]
        static extern bool SetWindowPos(IntPtr h, IntPtr n, int x, int y, int b, int ho, uint f);

        [DllImport("user32")]
        static extern bool GetCursorPos(out P p);

        [DllImport("user32")]
        static extern short GetAsyncKeyState(int t);

        [DllImport("user32")]
        static extern int GetSystemMetrics(int i);

        [DllImport("user32")]
        static extern bool ReleaseCapture();

        [DllImport("user32")]
        static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);

        [DllImport("user32")]
        static extern IntPtr MonitorFromRect(ref R r, uint f);

        [DllImport("user32")]
        static extern bool GetMonitorInfo(IntPtr m, ref Mi i);

        readonly Window w;
        readonly Unter unter;
        IntPtr h;
        bool eigen,
            durch,
            gross;
        double[][] umriss = new double[0][];
        DispatcherTimer fuehler,
            spaeter;
        R vorher;
        EventHandler zieher;

        internal Func<P> Zeiger = () =>
        {
            GetCursorPos(out var p);
            return p;
        };
        internal Func<bool> Taste = () => (GetAsyncKeyState(GetSystemMetrics(23) != 0 ? 2 : 1) & 0x8000) != 0;
        internal Func<R, R> Flaeche = r =>
        {
            var m = new Mi { gross = 40 };
            GetMonitorInfo(MonitorFromRect(ref r, 2), ref m);
            return m.arbeit;
        };
        internal bool Durch => durch;
        internal R Ort
        {
            get
            {
                GetWindowRect(h, out var r);
                return r;
            }
        }
        internal bool Gross => gross;
        internal string Merkdatei => Path.Combine(Ablage.Einstellungen, "buchplatz.txt");
        internal bool Merken = true;
        public bool Frei { get; private set; }

        static bool Moeglich(string[] a)
        {
            if (
                a.Contains("--rahmen")
                || !Gemerkt.Lesen().Ja("freibuch", true)
                || Environment.OSVersion.Version.Major < 10
                || GetSystemMetrics(0x1000) != 0
            )
                return false;
            try
            {
                return DwmIsCompositionEnabled(out var an) == 0 && an && RenderCapability.Tier >> 16 >= 2;
            }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
            {
                return false;
            }
        }

        public Buchrahmen(Window f, string[] a)
        {
            w = f;
            unter = Hoeren;
            Frei = Moeglich(a);
            var platz = SystemParameters.WorkArea;
            if (!Frei)
            {
                w.Height = Math.Min(platz.Height * .92, platz.Width * .92 / Verhaeltnis + 31);
                w.Width = (w.Height - 31) * Verhaeltnis;
                w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                return;
            }
            w.WindowStyle = WindowStyle.None;
            w.ResizeMode = ResizeMode.CanMinimize;
            w.Background = Brushes.Transparent;
            w.MinWidth = 840;
            w.MinHeight = 840 / Verhaeltnis;
            w.Width = Math.Min(platz.Width * .97, platz.Height * .97 * Verhaeltnis);
            w.Height = w.Width / Verhaeltnis;
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            w.Left = platz.Left + (platz.Width - w.Width) / 2;
            w.Top = platz.Top + (platz.Height - w.Height) / 2;
        }

        public bool Anlegen(IntPtr griff, string[] a)
        {
            h = griff;
            if (!Frei)
                return false;
            HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Colors.Transparent;
            var leer = CreateRectRgn(0, 0, -1, -1);
            var b = new Weich
            {
                was = 3,
                an = true,
                flaeche = leer,
            };
            int fehler;
            try
            {
                fehler = a.Contains("--ohnedurchsicht") ? -1 : DwmEnableBlurBehindWindow(h, ref b);
            }
            finally
            {
                DeleteObject(leer);
            }
            if (fehler != 0 || !SetWindowSubclass(h, unter, new IntPtr(77), IntPtr.Zero))
            {
                Kasten();
                return false;
            }
            int eckig = 1,
                keine = unchecked((int)0xFFFFFFFE);
            DwmSetWindowAttribute(h, 33, ref eckig, 4);
            DwmSetWindowAttribute(h, 34, ref keine, 4);
            durch = true;
            Stil(0x80020, 0);
            SetLayeredWindowAttributes(h, 0, 255, 2);
            fuehler = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(12) };
            fuehler.Tick += (o, e) => Fuehlen();
            fuehler.Start();
            spaeter = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            spaeter.Tick += (o, e) =>
            {
                spaeter.Stop();
                if (w.WindowState != WindowState.Minimized)
                {
                    if (gross)
                        Setze(Voll(Ort));
                    else
                        Einpassen(true);
                    Schreiben();
                }
            };
            w.Closed += (o, e) =>
            {
                fuehler.Stop();
                spaeter.Stop();
            };
            return true;
        }

        void Kasten()
        {
            Frei = false;
            var p = SystemParameters.WorkArea;
            w.WindowStyle = WindowStyle.SingleBorderWindow;
            w.ResizeMode = ResizeMode.CanResize;
            w.Background = new SolidColorBrush(Color.FromRgb(22, 11, 6));
            HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor = Color.FromRgb(22, 11, 6);
            w.Height = Math.Min(p.Height * .92, p.Width * .92 / Verhaeltnis + 31);
            w.Width = (w.Height - 31) * Verhaeltnis;
            if (w.ShowInTaskbar)
            {
                w.Left = p.Left + (p.Width - w.Width) / 2;
                w.Top = p.Top + (p.Height - w.Height) / 2;
            }
        }

        void Stil(int dazu, int weg)
        {
            eigen = true;
            try
            {
                SetWindowLong(h, -20, GetWindowLong(h, -20) & ~weg | dazu);
            }
            finally
            {
                eigen = false;
            }
        }

        IntPtr Hoeren(IntPtr f, int m, IntPtr wp, IntPtr lp, IntPtr id, IntPtr d)
        {
            if (m == 0x7C && (int)wp.ToInt64() == -20)
            {
                if (!eigen)
                {
                    DefSubclassProc(f, m, wp, lp);
                    Marshal.WriteInt32(lp, 4, Marshal.ReadInt32(lp, 4) | 0x80000 | (durch ? 0x20 : 0));
                }
                return IntPtr.Zero;
            }
            if (m == 0x112 && (wp.ToInt64() & 0xFFF0) == 0xF030)
            {
                Grossmachen();
                return IntPtr.Zero;
            }
            var r = DefSubclassProc(f, m, wp, lp);
            if (m == 0x232)
                Nachher();
            else if (m == 0x7E || m == 0x2E0 || m == 0x1A && wp.ToInt64() == 0x2F)
            {
                spaeter?.Stop();
                spaeter?.Start();
            }
            return r;
        }

        internal void Fuehlen()
        {
            if (umriss.Length == 0 || zieher != null || w.WindowState == WindowState.Minimized)
                return;
            var p = Zeiger();
            var r = Ort;
            if (r.B <= 0 || p.x < r.l || p.x >= r.r || p.y < r.o || p.y >= r.u)
                return;
            double x = (p.x - r.l) / (double)r.B,
                y = (p.y - r.o) / (double)r.H;
            var neben = !umriss.Any(q => x >= q[0] && y >= q[1] && x < q[2] && y < q[3]);
            if (neben == durch || neben && (Taste() || GetAsyncKeyState(GetSystemMetrics(23) != 0 ? 1 : 2) < 0))
                return;
            durch = neben;
            Stil(neben ? 0x20 : 0, neben ? 0 : 0x20);
        }

        public void Nachricht(string was, Dictionary<string, object> j)
        {
            if (!Frei)
                return;
            if (was == "umriss")
                umriss = ((System.Collections.IEnumerable)j["r"])
                    .Cast<System.Collections.IEnumerable>()
                    .Select(z => z.Cast<object>().Select(Convert.ToDouble).ToArray())
                    .Where(z => z.Length == 4)
                    .ToArray();
            else if (was == "gross")
                Grossmachen();
            else if (was == "klein")
                w.WindowState = WindowState.Minimized;
            else if (was == "ziehen")
                w.Dispatcher.BeginInvoke(
                    new Action(() =>
                    {
                        if (!Taste())
                            return;
                        gross = false;
                        ReleaseCapture();
                        SendMessage(h, 0x112, new IntPtr(0xF012), IntPtr.Zero);
                    })
                );
            else if (was == "groesse")
            {
                var e = Convert.ToInt32(j["ecke"]);
                w.Dispatcher.BeginInvoke(new Action(() => Groesse(e)));
            }
        }

        internal void Groesse(int ecke)
        {
            if (zieher != null || !Taste())
                return;
            var a = Ort;
            var s = Zeiger();
            int sx = ecke == 5 || ecke == 8 ? 1 : -1,
                sy = ecke == 7 || ecke == 8 ? 1 : -1;
            var f = Flaeche(a);
            double hoch = Math.Min(f.B / (BR - BL), f.H / (BU - BO) * Verhaeltnis),
                tief = Math.Min(hoch, 840 * VisualTreeHelper.GetDpi(w).DpiScaleX);
            var alt = a.B;
            gross = false;
            zieher = (o, e) =>
            {
                if (!Taste())
                {
                    CompositionTarget.Rendering -= zieher;
                    zieher = null;
                    Nachher();
                    return;
                }
                var p = Zeiger();
                var b = (int)Math.Round(Math.Max(tief, Math.Min(hoch, a.B + (sx * (p.x - s.x) + sy * (p.y - s.y) * Verhaeltnis) / 2)));
                if (b == alt)
                    return;
                alt = b;
                var hh = (int)Math.Round(b / Verhaeltnis);
                Setze(
                    new R
                    {
                        l = sx > 0 ? a.l : a.r - b,
                        r = sx > 0 ? a.l + b : a.r,
                        o = sy > 0 ? a.o : a.u - hh,
                        u = sy > 0 ? a.o + hh : a.u,
                    }
                );
            };
            CompositionTarget.Rendering += zieher;
        }

        void Setze(R r)
        {
            SetWindowPos(h, IntPtr.Zero, r.l, r.o, r.B, r.H, 0x14);
        }

        R Voll(R r)
        {
            var f = Flaeche(r);
            double b = Math.Min(f.B / (BR - BL), f.H / (BU - BO) * Verhaeltnis),
                hh = b / Verhaeltnis;
            int l = (int)Math.Round(f.l + (f.B - b) / 2),
                o = (int)Math.Round(f.o + f.H / 2.0 - hh * (BO + BU) / 2);
            return new R
            {
                l = l,
                o = o,
                r = l + (int)Math.Floor(b),
                u = o + (int)Math.Floor(hh),
            };
        }

        internal void Grossmachen()
        {
            if (zieher != null)
                return;
            var r = Ort;
            if (gross)
            {
                gross = false;
                Setze(vorher);
                Einpassen(false);
            }
            else
            {
                vorher = r;
                gross = true;
                Setze(Voll(r));
            }
            Schreiben();
        }

        void Nachher()
        {
            if (w.WindowState == WindowState.Minimized)
                return;
            Einpassen(false);
            Schreiben();
        }

        internal void Einpassen(bool streng)
        {
            var r = Ort;
            var f = Flaeche(r);
            double hoch = Math.Min(f.B / (BR - BL), f.H / (BU - BO) * Verhaeltnis),
                b = Math.Min(r.B, hoch),
                hh = b / Verhaeltnis,
                x = r.l,
                y = r.o;
            if (b < r.B)
            {
                x += (r.B - b) / 2;
                y += (r.H - hh) / 2;
            }
            double x0 = f.l - BL * b,
                x1 = f.r - BR * b,
                y0 = f.o - BO * hh,
                y1 = f.u - BU * hh;
            if (!streng)
            {
                x0 -= .72 * b;
                x1 += .72 * b;
                y1 += .80 * hh;
                y0 -= .02 * hh;
            }
            x = Math.Max(x0, Math.Min(Math.Max(x0, x1), x));
            y = Math.Max(y0, Math.Min(Math.Max(y0, y1), y));
            var n = new R { l = (int)Math.Round(x), o = (int)Math.Round(y) };
            n.r = n.l + (int)Math.Round(b);
            n.u = n.o + (int)Math.Round(hh);
            if (n.l != r.l || n.o != r.o || Math.Abs(n.B - r.B) > 1 || Math.Abs(n.H - r.H) > 1)
                Setze(n);
        }

        void Schreiben()
        {
            if (!Merken)
                return;
            var r = gross ? vorher : Ort;
            try
            {
                Directory.CreateDirectory(Ablage.Einstellungen);
                File.WriteAllText(Merkdatei, string.Join(" ", r.l, r.o, r.B, gross ? 1 : 0));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void Zurueck()
        {
            if (!Frei)
                return;
            try
            {
                var z = File.Exists(Merkdatei) ? File.ReadAllText(Merkdatei).Split(' ').Select(int.Parse).ToArray() : null;
                if (z == null || z.Length != 4 || z[2] < 300 || z[2] > 20000)
                {
                    Einpassen(true);
                    return;
                }
                var r = new R
                {
                    l = z[0],
                    o = z[1],
                    r = z[0] + z[2],
                    u = z[1] + (int)Math.Round(z[2] / Verhaeltnis),
                };
                Setze(r);
                Setze(r);
                Einpassen(true);
                if (z[3] == 1)
                {
                    vorher = Ort;
                    gross = true;
                    Setze(Voll(vorher));
                }
            }
            catch (Exception e)
                when (e is IOException || e is FormatException || e is OverflowException || e is UnauthorizedAccessException)
            {
                Einpassen(true);
            }
        }
    }
}
