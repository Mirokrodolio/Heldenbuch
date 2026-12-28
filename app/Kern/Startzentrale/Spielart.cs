using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Grafikwahl;

namespace Ancaria.Kern.Startzentrale
{
    public static class Spielart
    {
        public const string Alt = "vanilla",
            AltMods = "vanilla_mod",
            Neu = "nuova_ancaria",
            NeuMods = "nuova_ancaria_mod";
        public static readonly string[] Jede = { Alt, AltMods, Neu, NeuMods };
        public const string Ini = @"remaster\sacred_motore.ini";

        public static bool Tiere(string a) => a == Neu || a == NeuMods;

        public static bool ModArt(string a) => a == AltMods || a == NeuMods;

        public static string Zwilling(string a) =>
            a == Alt ? AltMods
            : a == AltMods ? Alt
            : a == Neu ? NeuMods
            : Neu;

        public static string Rel(string a) => a == Alt ? "save" : @"remaster\" + a + @"\save";

        static string Heim(string spiel, string a) => Path.Combine(spiel, "remaster", a);

        static Tuple<string, string> gelesen = Tuple.Create("", "");

        static string Lader(string spiel)
        {
            try
            {
                var f = new FileInfo(Path.Combine(spiel, "version.dll"));
                if (!f.Exists)
                    return "";
                var k = f.FullName + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks;
                var g = gelesen;
                if (g.Item1 == k)
                    return g.Item2;
                var t = Encoding.GetEncoding(28591).GetString(Dateien.Lesen(f.FullName));
                t = (t.Contains("modalita") ? "modalita " : "") + (t.Contains("vanilla_mod") ? "vanilla_mod" : "");
                gelesen = Tuple.Create(k, t);
                return t;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return "";
            }
        }

        public static bool Da(string spiel) => Lader(spiel).Contains("modalita");

        public static bool Vier(string spiel) => Lader(spiel).Contains("vanilla_mod");

        public static bool HatTiere(string spiel) => Da(spiel) && File.Exists(Path.Combine(Heim(spiel, Neu), "Pak", "models.pak"));

        public static bool Hat(string spiel, string a) =>
            a == Alt || a == AltMods && Vier(spiel) || Tiere(a) && HatTiere(spiel) && (a == Neu || Vier(spiel));

        public static bool MitMods(string spiel, string a) => !Da(spiel) || ModArt(a) || !Vier(spiel);

        static string Eingetragen(string spiel)
        {
            try
            {
                var p = Path.Combine(spiel, Ini);
                var m = File.Exists(p) ? IniDatei.Lesen(p).Wert("motore", "modalita") : null;
                return Jede.Contains(m) ? m : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static string Gewaehlt(string spiel)
        {
            if (string.IsNullOrEmpty(spiel) || !Da(spiel))
                return Alt;
            var m = Eingetragen(spiel);
            return m != null && Hat(spiel, m) ? m : Alt;
        }

        public static bool EigeneStaende(string spiel)
        {
            var m = Eingetragen(spiel);
            return m != null && m != Alt && !Gleich(spiel, m, Alt) && Dateien1(Path.Combine(spiel, Rel(m))).Count > 0;
        }

        public static string Aktiv(string spiel)
        {
            var a = Gewaehlt(spiel);
            return a == Alt || Directory.Exists(Heim(spiel, a)) && (a != NeuMods || Directory.Exists(Heim(spiel, Neu))) ? a : Alt;
        }

        public static string Ordner(string spiel) => Path.Combine(spiel, Rel(Aktiv(spiel)));

        static string Wohin(string spiel, string a)
        {
            var o = Path.Combine(spiel, Rel(a));
            var z = Verknuepfung.Ziel(o);
            return Dateien.Normal(z ?? o);
        }

        public static bool Gleich(string spiel, string a, string b) =>
            a == b || string.Equals(Wohin(spiel, a), Wohin(spiel, b), StringComparison.OrdinalIgnoreCase);

        public static List<string> Vorhandene(string spiel) =>
            spiel == null
                ? new List<string>()
                : Jede.Where(a => Offen(Path.Combine(spiel, Rel(a))) && (a == Alt || !Gleich(spiel, a, Alt))).ToList();

        public static bool Offen(string ordner)
        {
            if (!Directory.Exists(ordner))
                return false;
            if (!Verknuepfung.Ist(ordner))
                return true;
            try
            {
                using (var e = Directory.EnumerateFileSystemEntries(ordner).GetEnumerator())
                    e.MoveNext();
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        public static string Haupt(string spiel, string a) => a != Alt && Gleich(spiel, a, Alt) ? Alt : a;

        static readonly Regex Muster = new Regex(
            @"\A(?:save|remaster/(vanilla_mod|nuova_ancaria|nuova_ancaria_mod)/save)/([^/]+)\z",
            RegexOptions.IgnoreCase
        );

        public static string ArtVon(string pfad)
        {
            var m = Muster.Match(pfad.Replace('\\', '/'));
            return !m.Success ? null
                : m.Groups[1].Success ? m.Groups[1].Value.ToLowerInvariant()
                : Alt;
        }

        public static string Pfad(string a, string datei) => Rel(a).Replace('\\', '/') + "/" + datei;

        static readonly Regex Datei = new Regex(@"\A(GAME\d{2,5}\.PAK|HERO\d\d\.PAX)\z", RegexOptions.IgnoreCase);

        public static List<FileInfo> Dateien1(string ordner) =>
            Offen(ordner) ? new DirectoryInfo(ordner).GetFiles().Where(f => Datei.IsMatch(f.Name)).ToList() : new List<FileInfo>();

        public static bool BrauchtUmlenkung(string spiel, string a) => Tiere(a) && MitMods(spiel, a);

        public static string Kennung(string spiel, string a, string datei)
        {
            var n = Path.GetFileNameWithoutExtension(datei ?? "").ToUpperInvariant();
            return Tiere(a) ? "mods_ancaria_start_" + a + "-" + n : n;
        }

        public static string Kennung(string spiel, string datei) => Kennung(spiel, Aktiv(spiel), datei);

        public static string Welt(string a) =>
            Tiere(a) ? T.X("mit neuen Tieren", "with the new animals") : T.X("wie früher", "as it used to be");

        public static string Wo(string spiel, string a) =>
            a == Neu && Directory.Exists(Path.Combine(spiel, Rel(NeuMods)))
                ? T.X("in Sacra Ancaria mit neuen Tieren, ohne Mods", "in Sacra Ancaria with the new animals, without mods")
            : Tiere(a) ? T.X("in Sacra Ancaria mit neuen Tieren", "in Sacra Ancaria with the new animals")
            : a == AltMods && !Gleich(spiel, a, Alt) ? T.X("in Sacra Ancaria wie früher", "in Sacra Ancaria as it used to be")
            : T.X("im gewohnten Sacred", "in the usual Sacred");
    }
}
