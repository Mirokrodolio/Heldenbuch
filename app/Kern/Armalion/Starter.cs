using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public sealed class Startwunsch
    {
        public string Bild = Bildwahl.Vorgabe;
        public bool Film,
            Ton = true,
            Deutsch = true;
    }

    public static class Bildwahl
    {
        public const string Vorgabe = "voll";

        public sealed class Art
        {
            public string Schalter,
                Umgebung;
            public string[] Conf;
        }

        static string[] Werte(bool schirm, bool app, bool altEnter, bool maus, string attribute, string aufloesung, int bilder) =>
            new[]
            {
                "General/FullScreenMode=" + J(schirm),
                "General/ScalingMode=stretched_ar",
                "General/KeepWindowAspectRatio=true",
                "General/CenterAppWindow=true",
                "General/CaptureMouse=true",
                "GeneralExt/FullscreenAttributes=" + attribute,
                "GeneralExt/WindowedAttributes=",
                "GeneralExt/FreeMouse=" + J(maus),
                "GeneralExt/Resampling=lanczos-3",
                "GeneralExt/PresentationModel=auto",
                "GeneralExt/FPSLimit=" + bilder,
                "DirectX/Resolution=" + aufloesung,
                "DirectX/AppControlledScreenMode=" + J(app),
                "DirectX/DisableAltEnterToToggleScreenMode=" + J(!altEnter),
                "DirectX/ForceVerticalSync=false",
            };

        static string J(bool b) => b ? "true" : "false";

        public static readonly Dictionary<string, Art> Arten = new Dictionary<string, Art>
        {
            ["voll"] = new Art
            {
                Schalter = "-full",
                Umgebung = "HIGHDPIAWARE",
                Conf = Werte(true, true, false, true, "fake", "max_isf", 120),
            },
            ["fenster"] = new Art
            {
                Schalter = "-full",
                Umgebung = "HIGHDPIAWARE",
                Conf = Werte(false, false, true, true, "fake", "max_isf", 120),
            },
        };

        public static readonly Art Klein = new Art
        {
            Schalter = "-win",
            Umgebung = "16BITCOLOR",
            Conf = Werte(true, true, true, false, "", "unforced", 0),
        };

        public static Art Fuer(string ordner, bool repariert, string bild) =>
            repariert && Programmstellen.MausRechnet(Path.Combine(ordner, Fassungen.Exe)) ? Arten[bild] : Klein;

        public static void Setzen(string ordner, Art art)
        {
            string Schluessel(string z) => z.Substring(0, z.IndexOf('=')).Trim();
            var arten = Arten.Values.Concat(new[] { Klein }).ToList();
            var alle = arten.SelectMany(a => a.Conf.Select(Schluessel)).Distinct().ToList();
            foreach (var a in arten)
            foreach (var k in alle)
                if (!a.Conf.Any(z => Schluessel(z) == k))
                    throw new InvalidOperationException("Bildwahl " + k);
            var p = Path.Combine(ordner, "dgVoodoo.conf");
            if (alle.Count == 0 || !File.Exists(p))
                return;
            var i = IniDatei.Lesen(p);
            foreach (var z in art.Conf)
            {
                var k = Schluessel(z).Split('/');
                var w = z.Substring(z.IndexOf('=') + 1).Trim();
                if (i.Wert(k[0], k[1]) != w)
                    i.Setzen(k[0], k[1], w);
            }
            var neu = i.Inhalt();
            if (!neu.SequenceEqual(File.ReadAllBytes(p)))
                Dateien.Schreiben(p, neu);
        }
    }

    public static class Starter
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(int recht, bool erben, int pid);

        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll")]
        static extern bool GetExitCodeProcess(IntPtr h, out int code);

        [DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int pid);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool QueryFullProcessImageNameW(IntPtr h, int f, StringBuilder s, ref int n);

        static string Pfad(int pid)
        {
            var h = OpenProcess(0x1000, false, pid);
            if (h == IntPtr.Zero)
                return Marshal.GetLastWin32Error() == 87 ? "" : null;
            try
            {
                if (GetExitCodeProcess(h, out var c) && c != 259)
                    return "";
                var s = new StringBuilder(2048);
                int n = s.Capacity;
                return QueryFullProcessImageNameW(h, 0, s, ref n) ? s.ToString() : null;
            }
            finally
            {
                CloseHandle(h);
            }
        }

        static bool Benutzt(string exe)
        {
            if (!File.Exists(exe))
                return false;
            try
            {
                using (new FileStream(exe, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete))
                    return false;
            }
            catch (IOException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        public static bool Laeuft(IEnumerable<string> ordner)
        {
            var o = ordner.Where(x => x != null).ToList();
            bool eins = false;
            foreach (var p in Process.GetProcessesByName("armalion"))
                using (p)
                {
                    var pf = Pfad(p.Id);
                    if (pf == null)
                        eins = true;
                    else if (pf != "" && o.Any(x => Dateien.Gleich(Path.GetDirectoryName(pf), x)))
                        return true;
                }
            return eins && o.Any(x => Benutzt(Path.Combine(x, Fassungen.Exe)));
        }

        public static void MussAusSein(IEnumerable<string> ordner)
        {
            if (Laeuft(ordner))
                throw new HinweisFehler(T.X("Armalion läuft gerade. Bitte beende es erst.", "Armalion is running. Please quit it first."));
        }

        public static string Werte(Startwunsch w, Bildwahl.Art art) =>
            art.Schalter + (w.Film ? "" : " -nomovie") + (w.Ton ? "" : " -nosound") + (w.Deutsch ? " -de" : " -us");

        public static int Starten(string ordner, bool repariert, Startwunsch w)
        {
            MussAusSein(new[] { ordner });
            var art = Bildwahl.Fuer(ordner, repariert, w.Bild);
            if (repariert)
                try
                {
                    Bildwahl.Setzen(ordner, art);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            var s = new ProcessStartInfo(Path.Combine(ordner, Fassungen.Exe), Werte(w, art))
            {
                WorkingDirectory = ordner,
                UseShellExecute = false,
            };
            s.EnvironmentVariables["__COMPAT_LAYER"] = art.Umgebung;
            AllowSetForegroundWindow(-1);
            try
            {
                using (var p = Process.Start(s))
                    return p.Id;
            }
            catch (Win32Exception e)
            {
                throw new HinweisFehler(T.X("Armalion ließ sich nicht starten: ", "Armalion could not be started: ") + e.Message, e);
            }
        }
    }
}
