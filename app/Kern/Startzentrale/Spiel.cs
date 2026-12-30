using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class SpielInfo
    {
        public string Ordner,
            Version,
            Sprache,
            Bild,
            Gear;
        public bool Da,
            Laeuft;
        public bool Original;
        public int Staende;

        public string SpracheText =>
            Sprache == "de" ? T.X("deutsche Fassung", "German version")
            : Sprache == "en" ? T.X("englische Fassung", "English version")
            : T.X("unbekannte Fassung", "unknown version");

        public bool ModsMoeglich => Gear != null && (Bild != null || Original);
    }

    public static class Spiel
    {
        static readonly string[] Spielnamen = { "sacred", Kopie, "sacredNL", "pureHD", "SacredClosedNet", "SacredReborn", "gameserver" };

        public const string Kopie = "Sacred_LAA";

        public static int Spielt(int pid)
        {
            var h = CreateToolhelp32Snapshot(2, 0);
            if (h == new IntPtr(-1))
                return pid;
            try
            {
                var e = new Eintrag { gr = Marshal.SizeOf(typeof(Eintrag)) };
                for (bool da = Process32FirstW(h, ref e); da; da = Process32NextW(h, ref e))
                    if (e.eltern == pid && string.Equals(e.name, Kopie + ".exe", StringComparison.OrdinalIgnoreCase))
                        return e.pid;
            }
            finally
            {
                CloseHandle(h);
            }
            return pid;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Eintrag
        {
            public int gr,
                nutzung,
                pid;
            public IntPtr haufen;
            public int modul,
                faeden,
                eltern,
                vorrang,
                flags;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string name;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr CreateToolhelp32Snapshot(int was, int pid);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool Process32FirstW(IntPtr h, ref Eintrag e);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool Process32NextW(IntPtr h, ref Eintrag e);

        public static void Beenden(int pid, int ms)
        {
            foreach (var id in new[] { pid, Spielt(pid) }.Distinct().ToArray())
                try
                {
                    using (var p = Process.GetProcessById(id))
                        if (new[] { "sacred", Kopie, "SacredReborn" }.Contains(p.ProcessName, StringComparer.OrdinalIgnoreCase))
                        {
                            try
                            {
                                p.Kill();
                            }
                            catch (Win32Exception)
                            {
                                if (!p.WaitForExit(Math.Min(ms, 2000)))
                                    throw;
                            }
                            p.WaitForExit(ms);
                        }
                }
                catch (Exception e) when (e is ArgumentException || e is InvalidOperationException) { }
        }

        public static string StartZusatz = "";

        public static bool Ordner(string p)
        {
            try
            {
                return !string.IsNullOrWhiteSpace(p) && File.Exists(Path.Combine(p, "sacred.exe"));
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static List<string> Finden(string gemerkt = null)
        {
            var l = new List<string>();
            void Dazu(string p)
            {
                try
                {
                    if (Ordner(p))
                    {
                        p = Echt(p);
                        if (!l.Contains(p, StringComparer.OrdinalIgnoreCase))
                            l.Add(p);
                    }
                }
                catch (Exception e)
                    when (e is IOException || e is ArgumentException || e is NotSupportedException || e is UnauthorizedAccessException) { }
            }
            Dazu(gemerkt);
            var ich = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 3 && ich != null; i++)
            {
                Dazu(ich);
                ich = Path.GetDirectoryName(ich.TrimEnd('\\'));
            }
            foreach (var p in Gog())
                Dazu(p);
            foreach (var p in Steam())
                Dazu(p);
            foreach (
                var w in new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                }.Where(x => x.Length > 0)
            )
            {
                Dazu(Path.Combine(w, "GOG Galaxy", "Games", "Sacred Gold"));
                Dazu(Path.Combine(w, "Sacred Gold"));
                Dazu(Path.Combine(w, "Ascaron Entertainment", "Sacred Gold"));
            }
            foreach (var d in Laufwerke())
            foreach (
                var u in new[] { @"GOG Games\Sacred Gold", @"GOG\Sacred Gold", @"Games\Sacred Gold", @"Spiele\Sacred Gold", @"Sacred Gold" }
            )
                Dazu(d + u);
            return l;
        }

        public static string Gilt(string verlangt, Gemerkt g, out string weg)
        {
            weg = null;
            verlangt = verlangt?.Trim(' ', '"').Split('"')[0];
            var soll = string.IsNullOrWhiteSpace(verlangt) ? g.Spielordner : verlangt;
            if (string.IsNullOrWhiteSpace(soll))
            {
                var z = g.Wort("zuletzt", null);
                if (z == null || Ordner(z))
                    return Finden().FirstOrDefault();
                weg = z;
                return null;
            }
            if (Ordner(soll))
                return Echt(soll);
            if (
                soll == verlangt
                && Ordner(g.Spielordner)
                && string.Equals(g.Wort("statt", "").TrimEnd('\\'), soll.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
            )
                return Echt(g.Spielordner);
            weg = soll;
            return null;
        }

        public static string Gemerktes()
        {
            var o = Gilt(null, Gemerkt.Lesen(), out var weg);
            if (weg != null)
                throw new HinweisFehler(
                    T.X("Dein Sacred liegt nicht mehr in ", "Your Sacred is no longer in ")
                        + weg
                        + T.X(". Nenn den neuen Ordner mit --spiel ORDNER.", ". Name the new folder with --spiel FOLDER.")
                );
            return o;
        }

        static string Echt(string p)
        {
            p = Dateien.Normal(p);
            try
            {
                var t = new DirectoryInfo(p);
                var e = t.Parent?.GetDirectories(t.Name).FirstOrDefault();
                if (e != null)
                    return e.FullName;
            }
            catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { }
            return p;
        }

        static IEnumerable<string> Laufwerke()
        {
            try
            {
                return DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady).Select(d => d.Name).ToList();
            }
            catch (IOException)
            {
                return new[] { @"C:\" };
            }
        }

        static string Reg(RegistryKey w, string s, string n)
        {
            try
            {
                using (var k = w.OpenSubKey(s, false))
                    return k?.GetValue(n) as string;
            }
            catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is IOException)
            {
                return null;
            }
        }

        static IEnumerable<string> Gog()
        {
            foreach (var s in new[] { @"SOFTWARE\WOW6432Node\GOG.com\Games\", @"SOFTWARE\GOG.com\Games\" })
            {
                yield return Reg(Registry.LocalMachine, s + "1207658688", "path");
                var andere = new List<string>();
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(s.TrimEnd('\\'), false))
                        if (k != null)
                            foreach (var n in k.GetSubKeyNames())
                                if (
                                    (Reg(Registry.LocalMachine, s + n, "gameName") ?? "").IndexOf(
                                        "Sacred",
                                        StringComparison.OrdinalIgnoreCase
                                    ) >= 0
                                )
                                    andere.Add(Reg(Registry.LocalMachine, s + n, "path"));
                }
                catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is IOException)
                { }
                foreach (var a in andere)
                    yield return a;
            }
        }

        static IEnumerable<string> Steam()
        {
            var w = new List<string>
            {
                Reg(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath"),
                Reg(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
            }
                .Where(x => !string.IsNullOrEmpty(x))
                .Select(x => x.Replace('/', '\\'))
                .ToList();
            var b = new List<string>(w);
            foreach (var s in w)
            {
                var v = Path.Combine(s, "steamapps", "libraryfolders.vdf");
                try
                {
                    if (File.Exists(v))
                        b.AddRange(SteamBibliotheken(File.ReadAllText(v)));
                }
                catch (IOException) { }
            }
            foreach (var x in b.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var c = Path.Combine(x, "steamapps", "common");
                yield return Path.Combine(c, "Sacred Gold");
                string[] mehr;
                try
                {
                    mehr = Directory.Exists(c) ? Directory.GetDirectories(c, "Sacred*") : new string[0];
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    mehr = new string[0];
                }
                foreach (var m in mehr)
                    yield return m;
            }
        }

        public static List<string> SteamBibliotheken(string vdf) =>
            Regex
                .Matches(vdf, "\"(?:path|\\d+)\"\\s+\"([^\"]+)\"")
                .Cast<Match>()
                .Select(m => m.Groups[1].Value.Replace(@"\\", @"\"))
                .Where(x => x.Contains(":"))
                .ToList();

        public static SpielInfo Info(string ordner)
        {
            var i = new SpielInfo { Ordner = ordner, Da = Ordner(ordner) };
            if (!i.Da)
                return i;
            var exe = Path.Combine(ordner, "sacred.exe");
            try
            {
                var v = FileVersionInfo.GetVersionInfo(exe);
                if (v.FileMajorPart == 2 && v.FileMinorPart == 0)
                    i.Version = "2." + (v.FileBuildPart * 10 + v.FilePrivatePart).ToString("00");
                else
                    i.Version = v.FileVersion;
                if ((v.SpecialBuild ?? "").IndexOf("GER", StringComparison.OrdinalIgnoreCase) >= 0)
                    i.Sprache = "de";
            }
            catch (FileNotFoundException) { }
            var z = Zeitstempel(exe);
            if (z == 0x451BBE74)
                i.Sprache = "de";
            else if (z == 0x452F85C7)
                i.Sprache = "en";
            i.Bild = DllVersion(ordner, "ddraw.dll", "SacredBild");
            i.Gear = DllVersion(ordner, "SacredGear.dll", "Sacred Gear");
            i.Original = Grafikwahl.Modlader.Frei(ordner);
            i.Laeuft = Laeuft(ordner);
            try
            {
                var so = Spielart.Ordner(ordner);
                i.Staende = Directory.Exists(so) ? Directory.GetFiles(so, "*.PAK").Length : 0;
            }
            catch (IOException) { }
            return i;
        }

        public static bool LaedtMods(string o) =>
            DllVersion(o, "SacredGear.dll", "Sacred Gear") != null
            && (DllVersion(o, "ddraw.dll", "SacredBild") != null || Grafikwahl.Modlader.Frei(o));

        static string DllVersion(string o, string datei, string produkt)
        {
            var p = Path.Combine(o, datei);
            if (!File.Exists(p))
                return null;
            var v = FileVersionInfo.GetVersionInfo(p);
            if ((v.ProductName ?? "").IndexOf(produkt, StringComparison.OrdinalIgnoreCase) < 0)
                return null;
            return string.IsNullOrEmpty(v.FileVersion) ? "?" : v.FileVersion.Trim();
        }

        static uint Zeitstempel(string exe)
        {
            try
            {
                using (var f = new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var b = new BinaryReader(f))
                {
                    f.Position = 0x3C;
                    var o = b.ReadInt32();
                    if (o < 0 || o > f.Length - 12)
                        return 0;
                    f.Position = o + 8;
                    return b.ReadUInt32();
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return 0;
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(int recht, bool erben, int pid);

        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool QueryFullProcessImageNameW(IntPtr h, int f, StringBuilder s, ref int n);

        [DllImport("kernel32.dll")]
        static extern bool GetExitCodeProcess(IntPtr h, out int code);

        static string ProzessPfad(int pid)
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
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return true;
            }
        }

        public static bool Laeuft(string ordner)
        {
            if (ordner == null)
                return false;
            ordner = Dateien.Normal(ordner);
            foreach (var n in Spielnamen)
            foreach (var p in Process.GetProcessesByName(n))
                using (p)
                {
                    bool weg;
                    try
                    {
                        weg = p.HasExited;
                    }
                    catch (Exception e) when (e is Win32Exception || e is InvalidOperationException)
                    {
                        weg = false;
                    }
                    if (weg)
                        continue;
                    var pf = ProzessPfad(p.Id);
                    if (pf == "")
                        continue;
                    if (pf == null)
                    {
                        if (Benutzt(Path.Combine(ordner, n + ".exe")))
                            return true;
                        continue;
                    }
                    if (Dateien.Gleich(Path.GetDirectoryName(pf), ordner))
                        return true;
                }
            return false;
        }

        public static Process Prozess(string ordner)
        {
            ordner = Dateien.Normal(ordner);
            foreach (var p in new[] { "sacred", "SacredReborn" }.SelectMany(Process.GetProcessesByName))
            {
                var pf = ProzessPfad(p.Id);
                if (!string.IsNullOrEmpty(pf) && Dateien.Gleich(Path.GetDirectoryName(pf), ordner))
                    try
                    {
                        var h = p.Handle;
                        return p;
                    }
                    catch (Exception e) when (e is Win32Exception || e is InvalidOperationException) { }
                p.Dispose();
            }
            return null;
        }

        public static void MussAusSein(string ordner)
        {
            if (Laeuft(ordner))
                throw new HinweisFehler(T.X("Das Spiel läuft gerade. Bitte erst beenden.", "The game is running. Please quit it first."));
        }

        [DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int pid);

        public static Process Starten(string ordner, string zusatz = "", string exe = "sacred.exe")
        {
            if (!Ordner(ordner))
                throw new HinweisFehler(T.X("In diesem Ordner liegt keine sacred.exe.", "There is no sacred.exe in this folder."));
            using (Grafikwahl.Umschalter.Allein(ordner))
                try
                {
                    MussAusSein(ordner);
                    Grafikwahl.Modlader.Abgleichen(ordner);
                    AllowSetForegroundWindow(-1);
                    var p = Process.Start(
                        new ProcessStartInfo(Path.Combine(ordner, exe))
                        {
                            WorkingDirectory = ordner,
                            UseShellExecute = true,
                            Arguments = (StartZusatz + " " + zusatz).Trim(),
                        }
                    );
                    if (p != null)
                        Direktstart.Aufpassen(p.Id);
                    return p;
                }
                catch (Win32Exception e) when (e.NativeErrorCode == 1223)
                {
                    throw new HinweisFehler(T.X("Der Start wurde abgebrochen.", "The start was canceled."), e);
                }
                catch (Win32Exception e)
                {
                    throw new HinweisFehler(T.X("Das Spiel ließ sich nicht starten: ", "The game could not be started: ") + e.Message, e);
                }
        }
    }
}
