using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Rettung
{
    public sealed class Probekopie
    {
        public const string Sammelordner = "Ancaria-Probe";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool CreateHardLinkW(string neu, string alt, IntPtr s);

        public static bool NurKopieren;

        public readonly string Spiel,
            Ordner;
        readonly List<string> verknuepft = new List<string>();
        readonly List<string> kopiert = new List<string>();

        public long Belegt;
        public bool OhneVerknuepfung;

        Probekopie(string spiel, int nr)
        {
            Spiel = Dateien.Normal(spiel);
            Ordner = Path.Combine(Spiel, Sammelordner, nr.ToString());
        }

        static readonly HashSet<string> NurLesen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "PAK", "World", "movie", "mp3" };
        static readonly HashSet<string> Weglassen = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "save",
            "mods",
            "GearAutomation",
            "SacredGear-native",
            "__support",
            "readme",
        };
        static readonly HashSet<string> Programm = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".exe",
            ".dll",
            ".asi",
            ".m3d",
            ".flt",
        };

        static bool RestUnwichtig(string n) =>
            Regex.IsMatch(
                n,
                @"\.(pdf|pdb|ico|lnk|log|dmp|jpg|msg|html|rtf|hashdb|bak)$|^unins\d|^sacred_laa\.exe$|^goggame|^goglog|\.kaputt-",
                RegexOptions.IgnoreCase
            );

        public static Probekopie Anlegen(string spiel, int nr)
        {
            var k = new Probekopie(spiel, nr);
            if (Directory.Exists(k.Ordner))
                Entfernen(k.Spiel, k.Ordner);
            try
            {
                var bild = Ancaria.Kern.Grafikwahl.Umschalter.BildZumProbieren(k.Spiel)
                    ?? throw new HinweisFehler(
                        T.X(
                            "Dafür starte ich Sacred unsichtbar, und das geht nur, wenn SacredBild da ist. Hol es dir unter Grafik. Danach darfst du wieder das Original einschalten.",
                            "For this I start Sacred invisibly, and that only works if SacredBild is there. Get it under Graphics. After that you can switch back to the original."
                        )
                    );
                Directory.CreateDirectory(k.Ordner);
                k.Uebernehmen(bild, "ddraw.dll", true);
                k.kopiert.Remove("ddraw.dll");
                foreach (var f in new DirectoryInfo(k.Spiel).GetFiles())
                    if (
                        !RestUnwichtig(f.Name)
                        && !f.Name.Equals("ddraw.dll", StringComparison.OrdinalIgnoreCase)
                        && !f.Name.Equals("settings.cfg", StringComparison.OrdinalIgnoreCase)
                    )
                        k.Uebernehmen(f.FullName, f.Name, Programm.Contains(f.Extension) || f.Length > 20 << 20);
                foreach (var d in new DirectoryInfo(k.Spiel).GetDirectories())
                {
                    if (
                        Weglassen.Contains(d.Name)
                        || Regex.IsMatch(d.Name, @"^[._$]|^Ancaria-|^mods|backup|sicherung", RegexOptions.IgnoreCase)
                        || (d.Attributes & FileAttributes.Hidden) != 0
                    )
                        continue;
                    bool lesen = NurLesen.Contains(d.Name),
                        bin = d.Name.Equals("bin", StringComparison.OrdinalIgnoreCase);
                    var alle = Dateien.Alle(d.FullName, d.Name + "/").Where(f => Spielart.ArtVon(f.Key) == null).Take(4001).ToList();
                    if (alle.Count > 4000 && !lesen && !bin)
                        continue;
                    foreach (var f in alle)
                        k.Uebernehmen(
                            f.Value,
                            f.Key.Replace('/', '\\'),
                            !bin
                                && !f.Key.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)
                                && (lesen || new FileInfo(f.Value).Length > 1 << 20)
                        );
                }
                return k;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                k.Weg();
                throw new HinweisFehler(
                    T.X(
                        "Für den Probestart lässt sich kein Ordner im Spielordner anlegen: ",
                        "No folder for the test start can be created in the game folder: "
                    ) + e.Message,
                    e
                );
            }
            catch
            {
                k.Weg();
                throw;
            }
        }

        void Uebernehmen(string von, string rel, bool verknuepfen)
        {
            var z = Path.Combine(Ordner, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(z));
            if (verknuepfen && !NurKopieren && !OhneVerknuepfung)
            {
                if (CreateHardLinkW(z, von, IntPtr.Zero))
                {
                    verknuepft.Add(rel);
                    return;
                }
                OhneVerknuepfung = Marshal.GetLastWin32Error() != 1142;
            }
            if (verknuepfen)
            {
                var l = new FileInfo(von).Length;
                if (new DriveInfo(Path.GetPathRoot(Ordner)).AvailableFreeSpace < l + (500L << 20))
                    throw new HinweisFehler(
                        T.X(
                            "Auf diesem Laufwerk ist nicht genug Platz für einen Probestart. Es müssen etwa 3 GB frei sein.",
                            "There is not enough space on this drive for a test start. About 3 GB must be free."
                        )
                    );
            }
            Kopieren(von, z);
            Belegt += new FileInfo(z).Length;
            kopiert.Add(rel);
        }

        static void Kopieren(string von, string nach)
        {
            File.Copy(von, nach, true);
            var a = File.GetAttributes(nach);
            if ((a & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(nach, a & ~FileAttributes.ReadOnly);
        }

        public void Bereiten(
            ICollection<string> mods,
            List<ModInfo> da,
            string instanz,
            string stand,
            IDictionary<string, string> ersatz,
            string probemodManifest,
            string probemodCode
        )
        {
            StaendeLeeren();
            foreach (var n in new[] { "mods", "GearAutomation", "SacredGear-native" })
                Leeren(Path.Combine(Ordner, n));
            foreach (var rel in kopiert)
            {
                var a = new FileInfo(Path.Combine(Spiel, rel));
                var b = new FileInfo(Path.Combine(Ordner, rel));
                if (a.Exists && (!b.Exists || a.Length != b.Length || a.LastWriteTimeUtc != b.LastWriteTimeUtc))
                    Kopieren(a.FullName, b.FullName);
            }
            Einstellungen();
            Directory.CreateDirectory(Path.Combine(Ordner, "save"));
            long summe = 0;
            var o = Spielart.Ordner(Spiel);
            var ma = Spielart.Modart(Spiel);
            if (ma != null && !da.Any(m => mods.Contains(m.Id) && m.Ordner.Equals(ma.Substring(5), StringComparison.OrdinalIgnoreCase)))
                ma = null;
            var zo = Path.Combine(Ordner, Spielart.Rel(ma ?? Spielart.Haupt(Spiel, Spielart.Aktiv(Spiel))));
            Directory.CreateDirectory(zo);
            if (Spielart.Offen(o))
                foreach (
                    var f in new DirectoryInfo(o)
                        .GetFiles()
                        .OrderByDescending(f => f.Name.Equals(stand, StringComparison.OrdinalIgnoreCase))
                        .ThenByDescending(f => f.LastWriteTimeUtc)
                )
                {
                    summe += f.Length;
                    if (summe > 200 << 20 && !f.Name.Equals(stand, StringComparison.OrdinalIgnoreCase))
                        break;
                    Kopieren(f.FullName, Path.Combine(zo, f.Name));
                }
            var zm = Path.Combine(Ordner, "mods");
            Directory.CreateDirectory(zm);
            var qm = Path.Combine(Spiel, "mods");
            if (Directory.Exists(qm))
                foreach (var f in Directory.GetFiles(qm))
                    if (
                        new FileInfo(f).Length < 32 << 20
                        && !Path.GetFileName(f).StartsWith("gear_mods.json", StringComparison.OrdinalIgnoreCase)
                    )
                        Kopieren(f, Path.Combine(zm, Path.GetFileName(f)));
            foreach (var m in da.Where(m => mods.Contains(m.Id)))
                ModHinein(ersatz != null && ersatz.TryGetValue(m.Id, out var e) ? e : m.Pfad, Path.Combine(zm, m.Ordner));
            var p = Path.Combine(zm, "ancaria-probelauf");
            Directory.CreateDirectory(p);
            File.WriteAllText(Path.Combine(p, "mod.lua"), probemodManifest, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(p, "main.lua"), probemodCode, new UTF8Encoding(false));
            GearZustand z;
            try
            {
                z = GearZustand.Lesen(Spiel);
            }
            catch (HinweisFehler)
            {
                z = GearZustand.AusText("");
            }
            z.Setzen(da, mods);
            z.Alles.Tafel("mods")["ancaria-probelauf"] = new Dictionary<string, object> { ["enabled"] = true };
            var i = Path.Combine(Ordner, "GearAutomation", instanz);
            Directory.CreateDirectory(i);
            File.WriteAllText(Path.Combine(i, "gear_mods.json"), Js.Schreiben(z.Alles), new UTF8Encoding(false));
            Verweise();
        }

        void StaendeLeeren()
        {
            foreach (var a in Spielart.Jede)
                Leeren(Path.Combine(Ordner, Spielart.Rel(a)));
        }

        void Verweise()
        {
            try
            {
                Spielartwerk.Abgleichen(Ordner);
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException) { }
        }

        public void BereitenLeer(IDictionary<string, string> ini)
        {
            StaendeLeeren();
            foreach (var n in new[] { "mods", "GearAutomation" })
                Leeren(Path.Combine(Ordner, n));
            foreach (var n in new[] { "SacredBild.log", "SacredGear.log" })
            {
                var p = Path.Combine(Ordner, n);
                if (File.Exists(p))
                    File.Delete(p);
            }
            foreach (var rel in kopiert)
            {
                var a = new FileInfo(Path.Combine(Spiel, rel));
                if (a.Exists)
                    Kopieren(a.FullName, Path.Combine(Ordner, rel));
            }
            Einstellungen();
            Directory.CreateDirectory(Path.Combine(Ordner, "save"));
            Directory.CreateDirectory(Path.Combine(Ordner, "mods"));
            var ziel = Path.Combine(Ordner, "SacredBild.ini");
            var i = Ancaria.Kern.Grafikwahl.IniDatei.Lesen(ziel);
            foreach (var x in ini)
            {
                var t = x.Key.Split('/');
                i.Setzen(t[0], t[1], x.Value);
            }
            File.WriteAllBytes(ziel, i.Inhalt());
            Verweise();
        }

        static void ModHinein(string von, string nach)
        {
            var staende = Startzentrale.ModInfo.SpeicherVon(von)?.Replace('\\', '/') + "/";
            foreach (
                var d in Dateien.Alle(von).Where(d => staende == "/" || !d.Key.StartsWith(staende, StringComparison.OrdinalIgnoreCase))
            )
            {
                var z = Path.Combine(nach, d.Key.Replace('/', '\\'));
                Directory.CreateDirectory(Path.GetDirectoryName(z));
                if (
                    new FileInfo(d.Value).Length > 256 << 10
                    && !NurKopieren
                    && Regex.IsMatch(d.Key, @"\.(pak|gpak|png|jpg|dds|tga|wav|ogg|mp3|grn|ttf|otf)$", RegexOptions.IgnoreCase)
                    && CreateHardLinkW(z, d.Value, IntPtr.Zero)
                )
                    continue;
                Kopieren(d.Value, z);
                if (d.Key.Equals("mod.lua", StringComparison.OrdinalIgnoreCase))
                {
                    var l = Encoding.GetEncoding(28591);
                    var t = File.ReadAllText(z, l);
                    var n = Regex.Replace(t, @"\bautomation(\s*=\s*)true\b", "automation$1false");
                    if (n != t)
                        File.WriteAllText(z, n, l);
                }
            }
        }

        void Einstellungen()
        {
            var q = Path.Combine(Spiel, "settings.cfg");
            if (!File.Exists(q))
                return;
            var l = Encoding.GetEncoding(28591);
            var t = l.GetString(Dateien.Lesen(q));
            foreach (var x in new[] { "FULLSCREEN", "MUSICVOLUME", "SFXVOLUME", "VOICEVOLUME", "SHOWMOVIE" })
                t = Regex.Replace(t, @"(?m)^(\s*" + x + @"\s*:\s*)[^\r\n]*?(\s*)$", "${1}0${2}");
            t = Regex.Replace(t, @"(?m)^\s*NETWORK_CDKEY2?\s*:[^\r\n]*\r?\n?", "");
            File.WriteAllText(Path.Combine(Ordner, "settings.cfg"), t, l);
        }

        public bool Weg() => Entfernen(Spiel, Ordner);

        public static bool AllesWeg(string spiel)
        {
            var o = Path.Combine(Dateien.Normal(spiel), Sammelordner);
            if (!Directory.Exists(o))
                return true;
            bool ok = true;
            foreach (var d in Directory.GetDirectories(o))
                ok &= Entfernen(spiel, d);
            try
            {
                if (ok)
                    Directory.Delete(o, false);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return ok;
        }

        static bool Entfernen(string spiel, string ordner)
        {
            var wurzel = Path.Combine(Dateien.Normal(spiel), Sammelordner) + "\\";
            if (!Dateien.Normal(ordner).StartsWith(wurzel, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(ordner);
            for (int i = 0; ; i++)
            {
                if (Leeren(ordner))
                {
                    try
                    {
                        if (!Directory.EnumerateFileSystemEntries(wurzel).Any())
                            Directory.Delete(wurzel.TrimEnd('\\'), false);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                    return true;
                }
                if (i >= 12)
                    return false;
                System.Threading.Thread.Sleep(150);
            }
        }

        static bool Leeren(string o)
        {
            if (!Directory.Exists(o))
                return true;
            bool ok = true;
            var d = new DirectoryInfo(o);
            if ((d.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                try
                {
                    d.Delete(false);
                    return true;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    return false;
                }
            }
            foreach (var f in d.GetFiles())
                try
                {
                    var a = f.Attributes;
                    if ((a & FileAttributes.ReadOnly) != 0)
                        Schreibgeschuetzt(f, a);
                    else
                        f.Delete();
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    ok = false;
                }
            foreach (var u in d.GetDirectories())
                ok &= Leeren(u.FullName);
            if (ok)
                try
                {
                    d.Delete(false);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    ok = false;
                }
            return ok;
        }

        static void Schreibgeschuetzt(FileInfo f, FileAttributes a)
        {
            var p = f.FullName;
            int i = p.IndexOf("\\" + Sammelordner + "\\", StringComparison.OrdinalIgnoreCase);
            var rest = p.Substring(i + Sammelordner.Length + 2);
            var original = Path.Combine(p.Substring(0, i), rest.Substring(rest.IndexOf('\\') + 1));
            bool war = File.Exists(original) && (File.GetAttributes(original) & FileAttributes.ReadOnly) != 0;
            File.SetAttributes(p, a & ~FileAttributes.ReadOnly);
            try
            {
                f.Delete();
            }
            finally
            {
                if (war)
                    File.SetAttributes(original, File.GetAttributes(original) | FileAttributes.ReadOnly);
            }
        }
    }
}
