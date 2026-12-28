using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Rettung
{
    public static partial class Probestart
    {
        [DllImport("user32.dll")]
        static extern bool EnumDesktopWindows(IntPtr d, FensterFn f, IntPtr x);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassNameW(IntPtr w, StringBuilder s, int n);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowTextW(IntPtr w, StringBuilder s, int n);

        public static bool SchonOffen()
        {
            try
            {
                if (Mutex.TryOpenExisting("SACRED_INSTANCE", out var m))
                {
                    m.Dispose();
                    return true;
                }
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
        }

        public const string Schwarz = "presenting failed";

        public static Startbericht BisMenue(
            Probekopie k,
            IDictionary<string, string> ini,
            CancellationToken ab,
            double bleiben = 2.5,
            double still = 35,
            double hoechstens = 100
        )
        {
            var b = new Startbericht();
            k.BereitenLeer(ini);
            if (ab.IsCancellationRequested)
            {
                b.Ausgang = Ausgang.Abgebrochen;
                return b;
            }
            var log = Path.Combine(k.Ordner, "SacredBild.log");
            var uhr = Stopwatch.StartNew();
            for (int versuch = 0; ; versuch++)
            {
                b.Stufe = "";
                b.Code = 0;
                b.Stelle = null;
                uhr.Restart();
                EinmalLeer(k, b, log, uhr, bleiben, still, hoechstens, ab);
                if (b.Ausgang != Ausgang.Absturz || b.Code != Startverweigert || versuch >= 2)
                    break;
                Thread.Sleep(500 * (versuch + 1));
            }
            if (b.Code == Startverweigert)
                b.Ausgang = Ausgang.KeinStart;
            b.Dauer = uhr.Elapsed.TotalSeconds;
            b.Bild = Protokoll.Lesen(log);
            b.Neustarts = 0;
            if (b.Ausgang == Ausgang.Beendet && Protokoll.Absturz(b.Bild) != null)
                b.Ausgang = Ausgang.Absturz;
            return b;
        }

        static void EinmalLeer(
            Probekopie k,
            Startbericht b,
            string log,
            Stopwatch uhr,
            double bleiben,
            double still,
            double hoechstens,
            CancellationToken ab
        )
        {
            var wo = Flaeche();
            if (wo == IntPtr.Zero)
            {
                b.Ausgang = Ausgang.KeinStart;
                return;
            }
            var exe = Path.Combine(k.Ordner, "sacred.exe");
            var zeile = new StringBuilder("\"" + exe + "\" -nomovie");
            var si = new Si
            {
                flags = 1,
                zeigen = 4,
                desktop = flaechenname,
            };
            si.cb = Marshal.SizeOf(typeof(Si));
            Pi pi;
            var job = CreateJobObjectW(IntPtr.Zero, IntPtr.Zero);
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
                    double regung = 0,
                        menue = 0,
                        loesen = 3;
                    long gross = -1;
                    string t = "";
                    for (; ; )
                    {
                        bool zu = WaitForSingleObject(pi.prozess, 120) == 0;
                        var jetzt = uhr.Elapsed.TotalSeconds;
                        try
                        {
                            var f = new FileInfo(log);
                            if (f.Exists && f.Length != gross)
                            {
                                gross = f.Length;
                                regung = jetzt;
                                t = Protokoll.Lesen(log) ?? "";
                            }
                        }
                        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                        if (menue == 0 && Startklar.ImMenue(t))
                        {
                            menue = jetzt;
                            b.BisMenue = jetzt;
                            b.Stufe = "menue";
                        }
                        if (t.Contains(Schwarz))
                        {
                            b.Stelle = "schwarz";
                            b.Ausgang = Ausgang.Haenger;
                            return;
                        }
                        if (zu)
                        {
                            GetExitCodeProcess(pi.prozess, out b.Code);
                            b.Ausgang = Rueckblick.IstAbsturz(b.Code) ? Ausgang.Absturz : Ausgang.Beendet;
                            return;
                        }
                        if (ab.IsCancellationRequested)
                        {
                            b.Ausgang = Ausgang.Abgebrochen;
                            return;
                        }
                        if (menue > 0 && jetzt - menue >= bleiben)
                        {
                            b.ImSpiel = jetzt - menue;
                            b.Ausgang = Ausgang.Gut;
                            return;
                        }

                        if (menue == 0 && jetzt >= loesen)
                        {
                            loesen = Direktstart.Loesen(pi.pid) ? double.MaxValue : jetzt + 1.5;
                            string meldung = null;
                            EnumDesktopWindows(
                                wo,
                                (w, x) =>
                                {
                                    GetWindowThreadProcessId(w, out var p);
                                    if (p != pi.pid || !IsWindowVisible(w))
                                        return true;
                                    var s = new StringBuilder(80);
                                    GetClassNameW(w, s, 80);
                                    if (s.ToString() != "#32770")
                                        return true;
                                    var n = new StringBuilder(200);
                                    GetWindowTextW(w, n, 200);
                                    meldung = n.ToString();
                                    return false;
                                },
                                IntPtr.Zero
                            );
                            if (meldung != null)
                            {
                                b.Stelle = meldung;
                                b.Ausgang = Ausgang.KeinStart;
                                return;
                            }
                        }
                        if (menue == 0 && (jetzt - regung > still || jetzt > hoechstens))
                        {
                            b.Ausgang = Ausgang.Haenger;
                            return;
                        }
                    }
                }
                finally
                {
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
    }
}
