using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Startzentrale
{
    public static class Reborn
    {
        public const string Id = "reborn",
            Textdatei = "reborn-texte.lua",
            Eigenexe = "SacredReborn.exe";

        internal static readonly string[] Streit = { "ancaria-bugfix", "ancaria-questreihe", "ancaria-armalion" };

        static string Ort(string spiel)
        {
            var o = Path.Combine(spiel, "mods", Id);
            if (File.Exists(Path.Combine(o, "mod.lua")) || !Directory.Exists(Path.Combine(spiel, "mods")))
                return o;
            return Directory
                .GetDirectories(Path.Combine(spiel, "mods"))
                .FirstOrDefault(x =>
                    File.Exists(Path.Combine(x, "abilities_edits.json"))
                    && File.Exists(Path.Combine(x, "mod.lua"))
                    && ModListe.Einer(x).Id == Id
                )
                ?? o;
        }

        public static bool An(string spiel)
        {
            try
            {
                return File.Exists(Path.Combine(Ort(spiel), "mod.lua")) && GearZustand.Lesen(spiel).An(ModListe.Einer(Ort(spiel)));
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        static readonly Regex Groesse = new Regex(@"\bsize\s*=\s*(\d+)");

        static long Fuer(string datei)
        {
            using (var f = new StreamReader(datei, Encoding.GetEncoding(28591)))
            {
                var k = new char[2048];
                int n = f.ReadBlock(k, 0, k.Length);
                var m = Groesse.Match(new string(k, 0, n));
                return m.Success ? long.Parse(m.Groups[1].Value) : -1;
            }
        }

        public static string Textregel(string spiel, string bote)
        {
            var ziel = Path.Combine(bote, Textdatei);
            try
            {
                var q = Path.Combine(Ort(spiel), "patches", "texts");
                var spielt = new FileInfo(Path.Combine(spiel, "scripts", "us", "global.res"));
                string von = null;
                if (spielt.Exists && Directory.Exists(q) && An(spiel))
                {
                    var l = Directory.GetFiles(q, "*.lua");
                    if (!l.Any(f => Path.GetFileName(f).Equals("us.lua", StringComparison.OrdinalIgnoreCase) && Fuer(f) == spielt.Length))
                        von = l.FirstOrDefault(f => Fuer(f) == spielt.Length);
                }
                if (von == null)
                {
                    if (File.Exists(ziel))
                        File.Delete(ziel);
                    return null;
                }
                var e = Encoding.GetEncoding(28591);
                var soll = Regex.Replace(
                    e.GetString(Dateien.Lesen(von)),
                    @"(\btarget\s*=\s*')scripts/\w+/global\.res'",
                    "$1scripts/us/global.res'"
                );
                if (!File.Exists(ziel) || e.GetString(Dateien.Lesen(ziel)) != soll)
                    Dateien.Schreiben(ziel, e.GetBytes(soll));
                return @"scripts\us\global.res = patch:" + Textdatei;
            }
            catch (Exception x) when (x is IOException || x is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static string Hinweis(string spiel, string sprache)
        {
            var l = new System.Collections.Generic.List<string>();
            if (File.Exists(Path.Combine(spiel, Eigenexe)))
                l.Add(
                    T.X(
                        "Dein eigenständiges ReBorn mit eigener EXE startest du über „Sacred spielen“, solange dieser Mod aus ist.",
                        "You start your standalone ReBorn with its own exe through “Play Sacred” while this mod is off."
                    )
                );
            if (sprache == "de" && Luecke(spiel))
                l.Add(
                    T.X(
                        "Mit der deutschen sacred.exe greifen einige neue Werte der Gegner noch nicht.",
                        "With the German sacred.exe some of the new enemy numbers do not work yet."
                    )
                );
            return l.Count == 0 ? null : string.Join(" ", l);
        }

        static bool Luecke(string spiel)
        {
            try
            {
                var p = Path.Combine(spiel, "SacredGear.log");
                if (!File.Exists(p))
                    return true;
                using (var f = new StreamReader(new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
                    for (int i = 0; i < 400 && f.ReadLine() is string z; i++)
                        if (z.Contains("Site hooks: "))
                            return z.Contains("Site hooks: 0 of ");
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return true;
            }
        }
    }
}
