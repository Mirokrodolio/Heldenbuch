using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Ancaria.Kern.Startzentrale
{
    public static class Bericht
    {
        static readonly string[] Texte =
        {
            "SacredBild.log",
            "SacredGear.log",
            "SacredGear.old.log",
            "SacredBild.old.log",
            "SacredBild.prev.log",
            "SacredBild.prev2.log",
            "SacredGear.prev.log",
            "SacredGear.prev2.log",
            "DEBUG.LOG",
            "ExpLog.LOG",
            "SacredBild.ini",
            "SacredBild_version.txt",
            "SacredGear_version.txt",
        };

        public static List<KeyValuePair<string, long>> Vorschau(string spiel)
        {
            var l = Texte
                .Select(t => new FileInfo(Path.Combine(spiel, t)))
                .Where(f => f.Exists && f.Length > 0)
                .Select(f => new KeyValuePair<string, long>(f.Name, f.Length))
                .ToList();
            var g = new FileInfo(GearZustand.Pfad(spiel));
            if (g.Exists)
                l.Add(new KeyValuePair<string, long>("mods\\gear_mods.json", g.Length));
            return l;
        }

        static List<string> Geheim(string spiel)
        {
            var l = new List<string>();
            var p = Path.Combine(spiel, "settings.cfg");
            if (!File.Exists(p))
                return l;
            foreach (var z in Encoding.GetEncoding(1252).GetString(Dateien.Lesen(p)).Split('\n'))
            {
                int d = z.IndexOf(':');
                if (d < 0)
                    continue;
                var n = z.Substring(0, d).Trim().ToUpperInvariant();
                var w = z.Substring(d + 1).Trim().Trim('"');
                if (!(n.Contains("KEY") && !n.EndsWith("_HIDE") || n.Contains("IP_ADDRESS") || n.Contains("PASS")))
                    continue;
                if (w.Length >= 6)
                {
                    l.Add(w);
                    var ohne = Regex.Replace(w, @"[^A-Za-z0-9]", "");
                    if (ohne.Length >= 8 && ohne != w)
                        l.Add(ohne);
                }
            }
            return l.Distinct().OrderByDescending(x => x.Length).ToList();
        }

        public static string Saeubern(string t, IEnumerable<string> geheim)
        {
            foreach (var g in geheim)
                t = Regex.Replace(t, Regex.Escape(g), "[entfernt]", RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"(?im)^(.*?\b(?:NETWORK_)?CD.?KEY\w*\s*[:=]).*$", "$1 [entfernt]");
            t = Regex.Replace(t, @"\b[A-Z0-9]{4,5}(?:-[A-Z0-9]{4,5}){3,}\b", "[entfernt]");
            t = Regex.Replace(t, @"(?i)([a-z]:[\\/]+users[\\/]+)[^\\/\r\n""<>|:*?]+", "$1[Benutzer]");
            t = Regex.Replace(t, @"[\w.+-]+@[\w-]+\.[\w.-]+", "[E-Mail]");
            foreach (var n in new[] { Environment.UserName, Environment.MachineName })
                if (
                    n.Length >= 4
                    && !Regex.IsMatch(
                        n,
                        "^(administrator|admin|user|benutzer|gamer|player|spieler|sacred|desktop)$",
                        RegexOptions.IgnoreCase
                    )
                )
                    t = Regex.Replace(t, @"\b" + Regex.Escape(n) + @"\b", "[Benutzer]", RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"(?<![\d.])(?:\d{1,3}\.){3}\d{1,3}(?![\d.])", m =>
                IPAddress.TryParse(m.Value, out var a)
                && m.Value.Split('.').All(x => int.Parse(x) < 256)
                && !m.Value.StartsWith("127.")
                && m.Value != "0.0.0.0"
                && m.Value != "255.255.255.255"
                    ? "[Adresse]"
                    : m.Value
            );
            t = Regex.Replace(
                t,
                @"(?i)(?<![\w:])(?:[0-9a-f]{1,4}:){4,7}[0-9a-f]{1,4}(?![\w:])|(?<![\w:])(?:[0-9a-f]{1,4}:){2,6}:[0-9a-f:]{1,30}",
                "[Adresse]"
            );
            return t;
        }

        static string GearText(string spiel)
        {
            try
            {
                var z = GearZustand.Lesen(spiel);
                var mods = z.Alles.Tafel("mods");
                foreach (var id in mods.Keys.ToList())
                {
                    var e = mods.Tafel(id);
                    if (e == null)
                        continue;
                    if (id.StartsWith("twi", StringComparison.OrdinalIgnoreCase))
                    {
                        e.Remove("settings");
                        continue;
                    }
                    var s = e.Tafel("settings");
                    if (s != null)
                        foreach (var k in s.Keys.ToList())
                            if (
                                s[k] is string
                                && Regex.IsMatch(
                                    k,
                                    "token|pass|secret|key|auth|login|name|mail|host|server|url|channel",
                                    RegexOptions.IgnoreCase
                                )
                            )
                                s[k] = "[entfernt]";
                }
                return Js.Schreiben(z.Alles);
            }
            catch (HinweisFehler e)
            {
                return e.Message;
            }
        }

        static string Uebersicht(string spiel)
        {
            var i = Spiel.Info(spiel);
            var s = new StringBuilder();
            void Z(string a, object b) => s.Append(a.PadRight(22)).Append(b).Append("\r\n");
            Z("Bericht / report", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            Z("Sacred", i.Version + " (" + i.Sprache + ")");
            Z("SacredBild", i.Bild ?? "-");
            Z("Sacred Gear", i.Gear ?? "-");
            Z("Ordner / folder", spiel);
            Z("Windows", Windows());
            Z("Speicher / memory", Speicher());
            Z("Bildschirm / screen", GetSystemMetrics(0) + " x " + GetSystemMetrics(1));
            Z("Prozessoren / CPUs", Environment.ProcessorCount);
            s.Append("\r\n--- Mods ---\r\n");
            var da = ModListe.VomSpiel(spiel);
            HashSet<string> an;
            try
            {
                an = GearZustand.Lesen(spiel).Angeschaltet(da);
            }
            catch (HinweisFehler)
            {
                an = new HashSet<string>();
            }
            foreach (var m in da)
                s.Append(an.Contains(m.Id) ? "[x] " : "[ ] ")
                    .Append(m.Id.PadRight(26))
                    .Append(m.Version)
                    .Append(m.Kaputt ? "  !! " + m.Fehler : "")
                    .Append("\r\n");
            s.Append("\r\n--- Spielstaende / saves ---\r\n");
            foreach (var x in StandInfo.Alle(spiel))
                s.Append(x.Datei.PadRight(16))
                    .Append((x.Groesse / 1024 + " KB").PadLeft(10))
                    .Append("  ")
                    .Append(x.Fehler ?? StandInfo.Klassen(x.Klasse) + " " + x.Stufe)
                    .Append(x.Fehler == null && !x.IstHeld ? "" : "")
                    .Append("\r\n");
            s.Append("\r\n--- Dateien / files ---\r\n");
            foreach (var f in new DirectoryInfo(spiel).GetFiles().OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
                s.Append(f.Name.PadRight(40))
                    .Append(f.Length.ToString().PadLeft(12))
                    .Append("  ")
                    .Append(f.LastWriteTime.ToString("yyyy-MM-dd HH:mm"))
                    .Append("\r\n");
            return s.ToString();
        }

        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int n);

        [StructLayout(LayoutKind.Sequential)]
        struct Mem
        {
            public uint L,
                Last;
            public ulong Ganz,
                Frei,
                A,
                B,
                C,
                D,
                E;
        }

        [DllImport("kernel32.dll")]
        static extern bool GlobalMemoryStatusEx(ref Mem m);

        static string Speicher()
        {
            var m = new Mem { L = (uint)Marshal.SizeOf(typeof(Mem)) };
            return GlobalMemoryStatusEx(ref m) ? (m.Ganz >> 20) + " MB, " + (m.Frei >> 20) + " MB frei / free" : "?";
        }

        static string Windows()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", false))
                {
                    var b = k?.GetValue("CurrentBuildNumber") as string ?? "?";
                    return (int.TryParse(b, out var n) && n >= 22000 ? "11" : k?.GetValue("ProductName") as string) + ", Build " + b;
                }
            }
            catch (Exception)
            {
                return Environment.OSVersion.VersionString;
            }
        }

        public static string Packen(string spiel)
        {
            var geheim = Geheim(spiel);
            var teile = new List<KeyValuePair<string, string>>();
            teile.Add(
                new KeyValuePair<string, string>(
                    "LIESMICH.txt",
                    "Bericht der Ancaria-Zentrale für Sacred Gold.\r\nDrin sind Protokolle, Versionen, Mod-Liste und Dateinamen. Nicht drin sind settings.cfg, CD-Keys und Spielstände.\r\nBenutzername, E-Mail- und Internet-Adressen sind durch [Benutzer], [E-Mail] und [Adresse] ersetzt.\r\nSieh trotzdem kurz hinein, bevor du ihn verschickst.\r\n\r\nReport made by Ancaria-Zentrale for Sacred Gold.\r\nIt holds logs, versions, the mod list and file names. It does not hold settings.cfg, CD keys or saves.\r\nUser name, e-mail and internet addresses are replaced.\r\nPlease have a quick look before you send it.\r\n"
                )
            );
            teile.Add(new KeyValuePair<string, string>("Uebersicht.txt", Uebersicht(spiel)));
            foreach (var n in Texte)
            {
                var p = Path.Combine(spiel, n);
                if (!File.Exists(p) || new FileInfo(p).Length == 0)
                    continue;
                string t;
                try
                {
                    t = Kuerzen(Dateien.TextLesen(p));
                }
                catch (IOException e)
                {
                    t = e.Message;
                }
                teile.Add(new KeyValuePair<string, string>(n, t));
            }
            if (File.Exists(GearZustand.Pfad(spiel)))
                teile.Add(new KeyValuePair<string, string>("mods/gear_mods.json", GearText(spiel)));
            var ordner = Ablage.Desktop;
            Directory.CreateDirectory(ordner);
            var ziel = Path.Combine(ordner, "Sacred-Bericht " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".zip");
            for (int n = 2; File.Exists(ziel); n++)
                ziel = Path.Combine(ordner, "Sacred-Bericht " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + " " + n + ".zip");
            var tmp = ziel + Dateien.Neu;
            try
            {
                using (var f = new FileStream(tmp, FileMode.Create))
                using (var z = new ZipArchive(f, ZipArchiveMode.Create))
                    foreach (var t in teile)
                        using (var s = new StreamWriter(z.CreateEntry(t.Key).Open(), new UTF8Encoding(true)))
                            s.Write(Saeubern(t.Value, geheim));
                using (var z = ZipFile.OpenRead(tmp))
                    foreach (var e in z.Entries)
                        using (var r = new StreamReader(e.Open(), Encoding.UTF8))
                        {
                            var t = r.ReadToEnd();
                            if (
                                e.Name.Equals("settings.cfg", StringComparison.OrdinalIgnoreCase)
                                || geheim.Any(g => t.IndexOf(g, StringComparison.OrdinalIgnoreCase) >= 0)
                            )
                                throw new HinweisFehler(
                                    T.X(
                                        "Der Bericht wurde nicht gespeichert, weil noch ein CD-Key darin stand.",
                                        "The report was not saved because it still held a CD key."
                                    )
                                );
                        }
                File.Move(tmp, ziel);
                return ziel;
            }
            catch
            {
                try
                {
                    File.Delete(tmp);
                }
                catch (IOException) { }
                throw;
            }
        }

        static string Kuerzen(string t) =>
            t.Length <= 3 << 20
                ? t
                : t.Substring(0, 1 << 18)
                    + "\r\n\r\n[... "
                    + ((t.Length - (1 << 18) - (2 << 20)) >> 10)
                    + " KB ...]\r\n\r\n"
                    + t.Substring(t.Length - (2 << 20));
    }
}
