using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Startzentrale
{
    public enum Exeart
    {
        Fehlt,
        Deutsch,
        Englisch,
        Steam,
        Cdschutz,
        Unbekannt,
    }

    public static class Spielexe
    {
        public static Exeart Art(string spiel)
        {
            byte[] k;
            int n;
            try
            {
                using (
                    var f = new FileStream(
                        Path.Combine(spiel, "sacred.exe"),
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.ReadWrite | FileShare.Delete
                    )
                )
                {
                    k = new byte[0x1000];
                    n = f.Read(k, 0, k.Length);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return Exeart.Fehlt;
            }
            if (n < 0x200 || k[0] != 'M' || k[1] != 'Z')
                return Exeart.Unbekannt;
            int pe = BitConverter.ToInt32(k, 0x3C);
            if (pe <= 0 || pe > n - 0x100 || BitConverter.ToUInt32(k, pe) != 0x4550 || BitConverter.ToUInt16(k, pe + 4) != 0x14C)
                return Exeart.Unbekannt;
            uint zeit = BitConverter.ToUInt32(k, pe + 8),
                ein = BitConverter.ToUInt32(k, pe + 0x28);
            int zahl = BitConverter.ToUInt16(k, pe + 6),
                t = pe + 24 + BitConverter.ToUInt16(k, pe + 20);
            string wo = null;
            var namen = new List<string>();
            for (int i = 0; i < zahl && t + 40 <= n; i++, t += 40)
            {
                var name = Encoding.ASCII.GetString(k, t, 8).TrimEnd('\0', ' ');
                namen.Add(name);
                uint a = BitConverter.ToUInt32(k, t + 12),
                    l = Math.Max(BitConverter.ToUInt32(k, t + 8), BitConverter.ToUInt32(k, t + 16));
                if (ein >= a && ein < a + l)
                    wo = name;
            }
            if (namen.Contains(".bind"))
                return Exeart.Steam;
            if (namen.Any(x => Regex.IsMatch(x, @"^(stxt\d|\.cms_|\.securom|\.sforce|\.brick)", RegexOptions.IgnoreCase)))
                return Exeart.Cdschutz;
            if (wo != ".text")
                return Exeart.Unbekannt;
            return zeit == 0x451BBE74 ? Exeart.Deutsch
                : zeit == 0x452F85C7 ? Exeart.Englisch
                : Exeart.Unbekannt;
        }

        public static bool Bekannt(Exeart a) => a == Exeart.Deutsch || a == Exeart.Englisch;

        static readonly string[] Noetig =
        {
            "granny.dll",
            "iconv.dll",
            "ijl15.dll",
            "libxml2.dll",
            "mss32.dll",
            "tincat2.dll",
            @"PAK\models.pak",
            @"PAK\texture.pak",
            @"PAK\tiles.pak",
            @"PAK\Weapon.pak",
            @"PAK\Creature.pak",
            @"PAK\Items.pak",
            @"PAK\mixed.pak",
            @"PAK\sound.pak",
            @"World\sectors.keyx",
            @"World\sectors.wldx",
            @"World\Floor.PAK",
            @"World\Static.PAK",
            @"World\Triggers.PAK",
        };

        public static List<string> Fehlend(string spiel) =>
            Noetig
                .Where(x =>
                {
                    var f = new FileInfo(Path.Combine(spiel, x));
                    return !f.Exists || f.Length == 0;
                })
                .ToList();
    }

    public static class Spielcfg
    {
        static readonly Encoding E = Encoding.GetEncoding(28591);

        static string Pfad(string o) => Path.Combine(o, "settings.cfg");

        static Regex Zeile(string name) => new Regex(@"(?m)^([ \t]*" + Regex.Escape(name) + @"[ \t]*:[ \t]*)([^\r\n]*?)([ \t]*\r?)$");

        public static string Wert(string spiel, string name)
        {
            try
            {
                if (!File.Exists(Pfad(spiel)))
                    return null;
                var m = Zeile(name).Match(E.GetString(Dateien.Lesen(Pfad(spiel))));
                return m.Success ? m.Groups[2].Value : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static void Eintragen(string spiel, string name, string wert)
        {
            var t = E.GetString(Dateien.Lesen(Pfad(spiel)));
            var z = Zeile(name);
            if (wert != null && z.IsMatch(t))
            {
                Setzen(spiel, name, wert);
                return;
            }
            if (wert == null && !z.IsMatch(t))
                return;
            var neu =
                wert == null
                    ? new Regex(z + @"\n?").Replace(t, "", 1)
                    : t + (t.Length == 0 || t.EndsWith("\n") ? "" : "\r\n") + name + " : " + wert + "\r\n";
            var p = Pfad(spiel);
            bool fest = (File.GetAttributes(p) & FileAttributes.ReadOnly) != 0;
            Dateien.Schreiben(p, E.GetBytes(neu));
            if (fest)
                File.SetAttributes(p, File.GetAttributes(p) | FileAttributes.ReadOnly);
        }

        public static bool Setzen(string spiel, string name, string wert)
        {
            var t = E.GetString(Dateien.Lesen(Pfad(spiel)));
            var z = Zeile(name);
            if (!z.IsMatch(t))
                return false;
            var neu = z.Replace(t, m => m.Groups[1].Value + wert + m.Groups[3].Value, 1);
            if (neu == t)
                return true;
            var p = Pfad(spiel);
            bool fest = (File.GetAttributes(p) & FileAttributes.ReadOnly) != 0;
            Dateien.Schreiben(p, E.GetBytes(neu));
            if (fest)
                File.SetAttributes(p, File.GetAttributes(p) | FileAttributes.ReadOnly);
            return true;
        }
    }

    public interface IKompat
    {
        string Lesen(string exe);
        string FuerAlle(string exe);
        void Setzen(string exe, string wert);
    }

    public sealed class Windowskompat : IKompat
    {
        const string Ast = @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";

        static string Holen(Microsoft.Win32.RegistryKey w, string exe)
        {
            try
            {
                using (var k = w.OpenSubKey(Ast, false))
                    return k?.GetValue(exe) as string;
            }
            catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is IOException)
            {
                return null;
            }
        }

        public string Lesen(string exe) => Holen(Microsoft.Win32.Registry.CurrentUser, exe);

        public string FuerAlle(string exe)
        {
            using (
                var w = Microsoft.Win32.RegistryKey.OpenBaseKey(
                    Microsoft.Win32.RegistryHive.LocalMachine,
                    Microsoft.Win32.RegistryView.Registry64
                )
            )
                return Holen(w, exe);
        }

        public void Setzen(string exe, string wert)
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Ast))
                    if (wert == null)
                        k.DeleteValue(exe, false);
                    else
                        k.SetValue(exe, wert);
            }
            catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException)
            {
                throw new HinweisFehler(
                    T.X("Windows lässt mich diese Einstellung nicht ändern.", "Windows does not let me change this setting."),
                    e
                );
            }
        }
    }

    public sealed class Dateikompat : IKompat
    {
        readonly string datei;

        public Dateikompat(string datei)
        {
            this.datei = datei;
        }

        Dictionary<string, string> Alles() =>
            (File.Exists(datei) ? File.ReadAllLines(datei) : new string[0])
                .Select(z => z.Split('\t'))
                .Where(z => z.Length == 2)
                .ToDictionary(z => z[0], z => z[1], StringComparer.OrdinalIgnoreCase);

        public string Lesen(string exe) => Alles().TryGetValue(exe, out var w) ? w : null;

        public string FuerAlle(string exe) => Alles().TryGetValue("ALLE|" + exe, out var w) ? w : null;

        public void Setzen(string exe, string wert)
        {
            var a = Alles();
            if (wert == null)
                a.Remove(exe);
            else
                a[exe] = wert;
            File.WriteAllLines(datei, a.Select(x => x.Key + "\t" + x.Value));
        }
    }

    public static class Kompat
    {
        public static IKompat Ablage = new Windowskompat();

        static string Exe(string spiel) => Path.Combine(Dateien.Normal(spiel), "sacred.exe");

        static readonly Regex Stoerend = new Regex(@"^(WIN|VISTA|NT4|RUNASADMIN$|256COLOR$|16BITCOLOR$|640X480$)", RegexOptions.IgnoreCase);

        static string[] Teile(string w) => (w ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        public static string[] Stoert(string spiel) => Teile(Ablage.Lesen(Exe(spiel))).Where(x => Stoerend.IsMatch(x)).ToArray();

        public static string[] StoertAlle(string spiel) => Teile(Ablage.FuerAlle(Exe(spiel))).Where(x => Stoerend.IsMatch(x)).ToArray();

        public static string Worte(IEnumerable<string> l) =>
            string.Join(
                ", ",
                l.Select(x =>
                    {
                        x = x.ToUpperInvariant();
                        return x == "RUNASADMIN" ? T.X("„Als Administrator ausführen“", "“Run as administrator”")
                            : x.StartsWith("WINXP") ? "Windows XP"
                            : x.StartsWith("WIN9") ? "Windows " + x.Substring(3, 2)
                            : x.StartsWith("VISTA") ? "Windows Vista"
                            : x.StartsWith("WIN2000") ? "Windows 2000"
                            : Regex.IsMatch(x, @"^WIN\d+RTM") ? "Windows " + Regex.Match(x, @"\d+").Value
                            : x.StartsWith("WIN") || x.StartsWith("NT") ? T.X("altes Windows", "old Windows")
                            : x == "640X480" ? T.X("kleiner Bildschirm", "small screen")
                            : T.X("weniger Farben", "fewer colors");
                    })
                    .Distinct()
            );

        public static string Jetzt(string spiel) => Ablage.Lesen(Exe(spiel));

        public static void Nehmen(string spiel)
        {
            var rest = Teile(Jetzt(spiel)).Where(x => !Stoerend.IsMatch(x)).ToArray();
            Dateien.Schritt?.Invoke("kompat");
            Ablage.Setzen(Exe(spiel), rest.All(x => x == "~" || x == "$") ? null : string.Join(" ", rest));
        }

        public static void Zurueck(string spiel, string alt)
        {
            Dateien.Schritt?.Invoke("kompat");
            Ablage.Setzen(Exe(spiel), alt);
        }
    }
}
