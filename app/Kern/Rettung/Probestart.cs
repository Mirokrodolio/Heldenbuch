using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Rettung
{
    public enum Ausgang
    {
        Gut,
        Absturz,
        Haenger,
        Beendet,
        KeinStart,
        Abgebrochen,
    }

    public sealed class Startauftrag
    {
        public ICollection<string> Mods;
        public List<ModInfo> Da;
        public string Stand;
        public double Sekunden = 8;
        public IDictionary<string, string> Ersatz;
        public string Instanz;
        public string Bild;

        public double GrenzeStart = 90,
            GrenzeLaden = 90,
            GrenzeSpiel = 10;
    }

    public sealed class Startbericht
    {
        public Ausgang Ausgang;
        public uint Code;
        public string Stelle,
            Stufe = "";
        public double Dauer,
            BisMenue,
            BisWelt,
            ImSpiel;
        public List<ModFehler> Fehler = new List<ModFehler>();
        public List<string> Geladen = new List<string>();
        public string Gear = "",
            Bild = "";
        public int Bilder;
        public int Neustarts;
        public bool Schlecht => Ausgang == Ausgang.Absturz || Ausgang == Ausgang.Haenger || Ausgang == Ausgang.Beendet;
        public string Was =>
            Ausgang == Ausgang.Absturz ? T.X("Absturz", "crash")
            : Ausgang == Ausgang.Haenger ? T.X("eingefroren", "frozen")
            : Ausgang == Ausgang.Beendet ? T.X("von selbst beendet", "closed by itself")
            : Ausgang == Ausgang.Gut ? T.X("lief", "ran fine")
            : T.X("kein Ergebnis", "no result");
    }

    public static partial class Probestart
    {
        const string Manifest =
            "return {id = 'ancaria-probelauf', name = 'Ancaria Probelauf', version = '1.0.0', author = 'Ancaria-Werkstatt', priority = -1000, automation = true}\n";

        static string Code(double sek, bool stand, bool bild) =>
            @"local A, stufe, bilder, da, menue = gear.auto, 'start', 0, nil, nil
local SEK, STAND = "
            + sek.ToString("0.##", CultureInfo.InvariantCulture)
            + ", "
            + (stand ? "true" : "false")
            + @"
local letzter = -1
local function puls(jetzt)
    local t = gear.time()
    if not jetzt and t - letzter < 0.5 then return end
    letzter = t
    A.write('puls.txt', stufe .. '|' .. bilder .. '|' .. string.format('%.2f', da and t - da or 0) .. '\n')
end
local function fertig() stufe = 'fertig' puls(true) A.quit(0) end
gear.on('idle', function()
    if stufe == 'start' and A.state().menus then stufe = 'menue' menue = gear.time() end
    puls()
    if stufe == 'menue' and not STAND and gear.time() - menue >= SEK then fertig() end
end)
gear.on('frame', function()
    bilder = bilder + 1
    puls()
    if da and gear.time() - da >= SEK then da = nil fertig() end
end)
gear.on('session.start', function(held)
    if da or stufe == 'fertig' then return end
    stufe, da = 'welt', gear.time()
    puls(true)
    gear.task(function()
        local x, y = held:position()
        gear.wait(1)
        for i = 1, math.max(1, math.floor(SEK / 6)) do
            A.press('i') gear.wait(1.2) A.press('i') gear.wait(0.4)
            if x and not held:is_dead() then held:order_move(x + (i % 2 == 0 and -400 or 400), y + (i % 3 == 0 and -400 or 400)) end
            gear.wait(1) A.press('c') gear.wait(1) A.press('c') gear.wait(0.6)
            local x2, y2 = held:position() print('Held: ' .. tostring(x) .. ',' .. tostring(y) .. ' -> ' .. tostring(x2) .. ',' .. tostring(y2))
        end
"
            + (bild ? "        A.press('i') gear.wait(0.4) A.screenshot('ende')\n" : "")
            + @"    end)
end)
";

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Si
        {
            public int cb;
            public string a,
                desktop,
                titel;
            public int x,
                y,
                bx,
                by,
                zx,
                zy,
                f,
                flags;
            public short zeigen,
                r2;
            public IntPtr r3,
                ein,
                aus,
                fehler;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Pi
        {
            public IntPtr prozess,
                faden;
            public int pid,
                tid;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct JobGrund
        {
            public long a,
                b;
            public uint grenzen;
            public UIntPtr c,
                d;
            public uint e;
            public UIntPtr f;
            public uint g,
                h;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct JobMehr
        {
            public JobGrund grund;
            public ulong i1,
                i2,
                i3,
                i4,
                i5,
                i6;
            public UIntPtr m1,
                m2,
                m3,
                m4;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool CreateProcessW(
            string app,
            StringBuilder zeile,
            IntPtr p,
            IntPtr t,
            bool erben,
            uint flags,
            IntPtr umgebung,
            string ordner,
            ref Si si,
            out Pi pi
        );

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr CreateJobObjectW(IntPtr s, IntPtr n);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetInformationJobObject(IntPtr j, int art, ref JobMehr m, int gr);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool AssignProcessToJobObject(IntPtr j, IntPtr p);

        [DllImport("kernel32.dll")]
        static extern bool TerminateJobObject(IntPtr j, uint code);

        [DllImport("kernel32.dll")]
        static extern uint ResumeThread(IntPtr t);

        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll")]
        static extern uint WaitForSingleObject(IntPtr h, uint ms);

        [DllImport("kernel32.dll")]
        static extern bool GetExitCodeProcess(IntPtr h, out uint c);

        [DllImport("kernel32.dll")]
        static extern bool TerminateProcess(IntPtr h, uint c);

        [DllImport("kernel32.dll")]
        static extern uint SetErrorMode(uint m);

        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int n);

        delegate bool FensterFn(IntPtr w, IntPtr x);

        [DllImport("user32.dll")]
        static extern bool EnumWindows(FensterFn f, IntPtr x);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr w, out int pid);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr w);

        [ComImport, Guid("56FDF342-FD6D-11d0-958A-006097C9A090"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ITaskbarList
        {
            void HrInit();
            void AddTab(IntPtr w);
            void DeleteTab(IntPtr w);
            void ActivateTab(IntPtr w);
            void SetActiveAlt(IntPtr w);
        }

        static bool Verstecken(int pid)
        {
            bool da = false;
            EnumWindows(
                (w, x) =>
                {
                    GetWindowThreadProcessId(w, out var p);
                    if (p != pid || !IsWindowVisible(w))
                        return true;
                    da = true;
                    SetWindowPos(w, IntPtr.Zero, GetSystemMetrics(76) - 5000, GetSystemMetrics(77), 0, 0, 0x4015);
                    try
                    {
                        var l = (ITaskbarList)
                            Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("56FDF344-FD6D-11d0-958A-006097C9A090")));
                        l.HrInit();
                        l.DeleteTab(w);
                        Marshal.ReleaseComObject(l);
                    }
                    catch (Exception e) when (e is COMException || e is InvalidCastException || e is NotImplementedException) { }
                    return true;
                },
                IntPtr.Zero
            );
            return da;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr CreateDesktopW(string name, IntPtr a, IntPtr b, int flags, uint recht, IntPtr s);

        [DllImport("user32.dll")]
        static extern bool CloseDesktop(IntPtr d);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr w, IntPtr nach, int x, int y, int b, int h, uint f);

        public static bool EigeneFlaeche = true;
        static readonly object StartSchloss = new object();
        static int nummer;
        static IntPtr flaeche;
        static string flaechenname;

        static IntPtr Flaeche()
        {
            lock (StartSchloss)
            {
                if (flaeche == IntPtr.Zero)
                {
                    flaechenname = "AncariaProbe-" + Process.GetCurrentProcess().Id;
                    flaeche = CreateDesktopW(flaechenname, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero);
                }
                return flaeche;
            }
        }

        public static void FlaecheWeg()
        {
            lock (StartSchloss)
            {
                if (flaeche != IntPtr.Zero)
                    CloseDesktop(flaeche);
                flaeche = IntPtr.Zero;
            }
        }

        const uint Startverweigert = 0xC0000142;

        public static Startbericht Laufen(Probekopie k, Startauftrag a, CancellationToken ab)
        {
            var name = (a.Instanz ?? "rettung") + "-" + Process.GetCurrentProcess().Id + "-" + Interlocked.Increment(ref nummer);
            if (name.Length > 48)
                name = name.Substring(name.Length - 48);
            var b = new Startbericht();
            var dort = Path.Combine(k.Ordner, "GearAutomation", name);
            var uhr = Stopwatch.StartNew();
            k.Bereiten(a.Mods, a.Da, name, a.Stand, a.Ersatz, Manifest, Code(a.Sekunden, a.Stand != null, a.Bild != null));
            if (ab.IsCancellationRequested)
            {
                b.Ausgang = Ausgang.Abgebrochen;
                return b;
            }
            for (int versuch = 0; ; versuch++)
            {
                uhr.Restart();
                b.Stufe = "";
                b.Code = 0;
                Einmal(k, a, name, dort, b, uhr, versuch < 2, ab);
                b.Neustarts = versuch;

                if (
                    b.Ausgang != Ausgang.Absturz
                    || b.Stufe != ""
                    || File.Exists(Path.Combine(dort, "SacredGear.log"))
                    || File.Exists(Path.Combine(dort, "SacredBild.log"))
                )
                    break;
                if (versuch >= 2)
                {
                    if (b.Code == Startverweigert)
                        b.Ausgang = Ausgang.KeinStart;
                    break;
                }
                Thread.Sleep(400 * (versuch + 1));
            }
            b.Dauer = uhr.Elapsed.TotalSeconds;
            b.Gear = Protokoll.Lesen(Path.Combine(dort, "SacredGear.log"));
            b.Bild = Protokoll.Lesen(Path.Combine(dort, "SacredBild.log"));
            b.Fehler = Protokoll.Fehler(b.Gear);
            b.Geladen = Protokoll.Geladen(b.Gear);
            b.Stelle = Protokoll.Absturz(b.Bild);
            if (b.Stelle != null && b.Ausgang == Ausgang.Beendet)
                b.Ausgang = Ausgang.Absturz;
            return b;
        }

        static void Einmal(
            Probekopie k,
            Startauftrag a,
            string name,
            string dort,
            Startbericht b,
            Stopwatch uhr,
            bool eigene,
            CancellationToken ab
        )
        {
            var exe = Path.Combine(k.Ordner, "sacred.exe");
            int slot = -1;
            if (
                a.Stand != null
                && !int.TryParse(Path.GetFileNameWithoutExtension(a.Stand).ToUpperInvariant().Replace("GAME", ""), out slot)
            )
                slot = -1;
            var zeile = new StringBuilder(
                "\""
                    + exe
                    + "\" -gear-auto"
                    + (slot >= 0 ? " -gear-load=" + slot : "")
                    + " -gear-instance="
                    + name
                    + " -gear-window=1024x768 -gear-timeout="
                    + (int)(a.GrenzeStart + a.GrenzeLaden + a.Sekunden + 60)
            );
            var wo = EigeneFlaeche && eigene ? Flaeche() : IntPtr.Zero;
            var si = new Si
            {
                flags = 1,
                zeigen = 4,
                desktop = wo == IntPtr.Zero ? null : flaechenname,
            };
            si.cb = Marshal.SizeOf(typeof(Si));
            Pi pi;
            IntPtr job = CreateJobObjectW(IntPtr.Zero, IntPtr.Zero);
            try
            {
                var g = new JobMehr();
                g.grund.grenzen = 0x2000 | 0x400;
                SetInformationJobObject(job, 9, ref g, Marshal.SizeOf(typeof(JobMehr)));
                lock (StartSchloss)
                {
                    var alt = SetErrorMode(3);
                    try
                    {
                        if (
                            !CreateProcessW(
                                exe,
                                zeile,
                                IntPtr.Zero,
                                IntPtr.Zero,
                                false,
                                0x4 | 0x4000,
                                IntPtr.Zero,
                                k.Ordner,
                                ref si,
                                out pi
                            )
                        )
                            throw new HinweisFehler(
                                T.X("Der Probestart ließ sich nicht starten: ", "The test start could not be started: ")
                                    + new Win32Exception(Marshal.GetLastWin32Error()).Message
                            );
                    }
                    finally
                    {
                        SetErrorMode(alt);
                    }
                }
                AssignProcessToJobObject(job, pi.prozess);
                ResumeThread(pi.faden);
                CloseHandle(pi.faden);
                try
                {
                    Beobachten(pi.prozess, wo == IntPtr.Zero ? pi.pid : 0, dort, a, b, uhr, ab);
                }
                finally
                {
                    if (a.Bild != null && File.Exists(Path.Combine(dort, "ende.bmp")))
                        File.Copy(Path.Combine(dort, "ende.bmp"), a.Bild, true);
                    if (WaitForSingleObject(pi.prozess, 0) != 0)
                    {
                        TerminateJobObject(job, 1);
                        TerminateProcess(pi.prozess, 1);
                        WaitForSingleObject(pi.prozess, 10000);
                    }
                    CloseHandle(pi.prozess);
                }
            }
            finally
            {
                CloseHandle(job);
            }
        }

        static void Beobachten(IntPtr p, int pid, string dort, Startauftrag a, Startbericht b, Stopwatch uhr, CancellationToken ab)
        {
            var puls = Path.Combine(dort, "puls.txt");
            string letzter = null;
            double seit = 0,
                leiste = 0;
            for (; ; )
            {
                bool zu = WaitForSingleObject(p, 100) == 0;
                var jetzt = uhr.Elapsed.TotalSeconds;
                string t = null;
                try
                {
                    if (File.Exists(puls))
                        using (var f = new FileStream(puls, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                        using (var r = new StreamReader(f))
                            t = r.ReadToEnd();
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                if (!string.IsNullOrEmpty(t) && t.EndsWith("\n") && t != letzter)
                {
                    letzter = t;
                    seit = jetzt;
                    var w = t.Trim().Split('|');
                    if (w.Length == 3)
                    {
                        b.Stufe = w[0];
                        int.TryParse(w[1], out b.Bilder);
                        if (double.TryParse(w[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && s > b.ImSpiel)
                            b.ImSpiel = s;
                    }
                    if (b.BisMenue == 0)
                        b.BisMenue = jetzt;
                    if (b.BisWelt == 0 && (b.Stufe == "welt" || b.Stufe == "fertig" && a.Stand != null))
                        b.BisWelt = jetzt;
                }
                if (!zu && pid != 0 && jetzt >= leiste && jetzt < 15)
                {
                    Verstecken(pid);
                    leiste = jetzt + 0.4;
                }
                if (zu)
                {
                    GetExitCodeProcess(p, out b.Code);
                    b.Ausgang =
                        Rueckblick.IstAbsturz(b.Code) ? Ausgang.Absturz
                        : b.Stufe == "fertig" ? Ausgang.Gut
                        : b.Code == 3 ? Ausgang.Haenger
                        : b.Code == 4 || b.Stufe == "" ? Ausgang.KeinStart
                        : Ausgang.Beendet;
                    return;
                }
                if (ab.IsCancellationRequested)
                {
                    b.Ausgang = Ausgang.Abgebrochen;
                    return;
                }
                var grenze =
                    b.Stufe == "" ? a.GrenzeStart
                    : b.Stufe == "start" || b.Stufe == "menue" ? (a.Stand == null ? a.GrenzeSpiel + 5 : a.GrenzeLaden)
                    : a.GrenzeSpiel;
                if (jetzt - seit > grenze)
                {
                    b.Ausgang = b.Stufe == "" && !File.Exists(Path.Combine(dort, "SacredGear.log")) ? Ausgang.KeinStart : Ausgang.Haenger;
                    return;
                }
            }
        }
    }
}
