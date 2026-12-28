using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public sealed class Armaort
    {
        public string Sammel,
            Sep,
            Dez,
            Repariert;

        public string Ziel;

        public List<string> Fehlt = new List<string>();
        public IEnumerable<string> Ordner => new[] { Repariert, Sep, Dez }.Where(x => x != null);
    }

    public static class Fassungen
    {
        public const string Exe = "armalion.exe",
            Protokoll = "reparatur.txt",
            Fassungsdatei = "reparatur-fassung.txt",
            Zielname = "Armalion repariert";

        public const string Neu = ".ancaria-neu",
            Alt = ".ancaria-alt";
        const long SepGroesse = 3960896,
            DezGroesse = 5226564;
        const string SepSha = "86c8fe6c266b9c3c4690ac84957d2593ffe1a9fe0459c7231b301c74b0b9c120",
            DezSha = "dff8534d818caeb20afaed663c882df2321aef27bf5829a83245b809322a6ab5";
        public const string SepModelle = "c64c71f70cedc4786c89ad51b226a35a95ee7654f77a438a39a0904056ef2410",
            DezModelle = "290d9928c85d9ec5cb3f550f4e0185e43d8c7b197cd405385ff4418f9527912e";

        static readonly KeyValuePair<string, long>[] SepBraucht =  { D(@"PAK\MODELS.PAK", 77807152) },
            DezBraucht =
            {
                D(@"PAK\MODELS.PAK", 53455420),
                D(@"PAK\MODELS.TMP", 375672),
                D(@"PAK\Items.pak", 8782080),
                D(@"PAK\TEXTURE.TMP", 1501024),
                D(@"Scripts\onSector.txt", 0),
                D(@"Scripts\Setting01.txt", 0),
                D(@"Scripts\Setting04.txt", 0),
                D(@"Scripts\Miniquest02.txt", 0),
                D(@"Scripts\us\resource.txt", 0),
                D(@"Scripts\de\resource.txt", 0),
                D(@"PAK\TEXTURE.PAK", 368395663),
                D(@"PAK\Tiles.pak", 1055288),
                D(@"PAK\GFX.PAK", 195686658),
                D(@"PAK\MIXED.PAK", 1760576),
                D(@"World\Sectors.key", 640768),
                D(@"World\Sectors.wld", 165652100),
                D(@"World\Static.PAK", 30910976),
                D(@"World\Floor.PAK", 78204928),
            };

        static KeyValuePair<string, long> D(string p, long g) => new KeyValuePair<string, long>(p, g);

        public static string Name(string id) =>
            id == "sep"
                ? T.X("Fassung vom 20. September 2001", "version of 20 September 2001")
                : T.X("Fassung vom 11. Dezember 2001", "version of 11 December 2001");

        static readonly Dictionary<string, KeyValuePair<string, string>> summen = new Dictionary<string, KeyValuePair<string, string>>(
            StringComparer.OrdinalIgnoreCase
        );

        public static string Sha(byte[] d)
        {
            using (var s = new SHA256Cng())
                return string.Concat(s.ComputeHash(d).Select(b => b.ToString("x2")));
        }

        static string Summe(FileInfo f)
        {
            var stand = f.Length + "|" + f.LastWriteTimeUtc.Ticks;
            lock (summen)
                if (summen.TryGetValue(f.FullName, out var s) && s.Key == stand)
                    return s.Value;
            var neu = Sha(Dateien.Lesen(f.FullName));
            lock (summen)
                summen[f.FullName] = new KeyValuePair<string, string>(stand, neu);
            return neu;
        }

        public static string Art(string ordner)
        {
            try
            {
                var f = new FileInfo(Path.Combine(ordner, Exe));
                if (!f.Exists)
                    return null;
                if (f.Length != SepGroesse && f.Length != DezGroesse)
                    return "fremd";
                var s = Summe(f);
                return s == SepSha ? "sep"
                    : s == DezSha ? "dez"
                    : f.Length == DezGroesse && File.Exists(Path.Combine(ordner, Protokoll)) ? "repariert"
                    : "fremd";
            }
            catch (Exception e)
                when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                return null;
            }
        }

        public static int Nummer(string ordner)
        {
            try
            {
                return int.TryParse(File.ReadAllText(Path.Combine(ordner, Fassungsdatei)).Trim(), out var n) ? n : 0;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return 0;
            }
        }

        static bool Unsere(string p) =>
            p.EndsWith(Neu, StringComparison.OrdinalIgnoreCase) || p.EndsWith(Alt, StringComparison.OrdinalIgnoreCase);

        static IEnumerable<string> Unterordner(string p)
        {
            try
            {
                return new DirectoryInfo(p)
                    .GetDirectories()
                    .Where(d => (d.Attributes & (FileAttributes.ReparsePoint | FileAttributes.System)) == 0 && !Unsere(d.Name))
                    .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(d => d.FullName)
                    .ToList();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return new string[0];
            }
        }

        static List<string> Spielordner(string sammel)
        {
            var l = new List<string>();
            int n = 0;
            foreach (var a in Unterordner(sammel))
            {
                if (++n > 600)
                    break;
                if (File.Exists(Path.Combine(a, Exe)))
                {
                    l.Add(a);
                    continue;
                }
                foreach (var b in Unterordner(a))
                {
                    if (++n > 600)
                        break;
                    if (File.Exists(Path.Combine(b, Exe)))
                        l.Add(b);
                }
            }
            return l;
        }

        internal static List<string> Maengel(string id, string ordner)
        {
            var l = new List<string>();
            if (ordner == null)
            {
                l.Add(T.X("Es fehlt die ", "Missing: the ") + Name(id) + ".");
                return l;
            }
            bool anders = false;
            foreach (var b in id == "sep" ? SepBraucht : DezBraucht)
            {
                var f = new FileInfo(Path.Combine(ordner, b.Key));
                if (!f.Exists)
                    l.Add(T.X("In der ", "In the ") + Name(id) + T.X(" fehlt die Datei ", " this file is missing: ") + b.Key + ".");
                else if (b.Value > 0 && f.Length != b.Value)
                    anders = true;
            }
            if (anders)
                l.Add(
                    T.X(
                        "Die "
                            + Name(id)
                            + " ist nicht so, wie ich sie brauche. Vermutlich fehlt das Reparaturpaket ArmaFIX von Sacred Tribute.",
                        "The " + Name(id) + " is not what I need. Probably the repair package ArmaFIX by Sacred Tribute is missing."
                    )
                );
            return l;
        }

        public static bool Vollstaendig(Armaort o, string id) => Maengel(id, id == "sep" ? o.Sep : o.Dez).Count == 0;

        static Armaort Lesen(string sammel, string gewaehlt)
        {
            var o = new Armaort { Sammel = sammel };
            var alle = Spielordner(sammel).Select(p => new { P = p, Art = Art(p) }).ToList();
            string Beste(string id) =>
                alle.Where(x => x.Art == id)
                    .OrderBy(x => Maengel(id, x.P).Count)
                    .ThenBy(x => Dateien.Gleich(x.P, gewaehlt) ? 0 : 1)
                    .Select(x => x.P)
                    .FirstOrDefault();
            o.Sep = Beste("sep");
            o.Dez = Beste("dez");
            var platz = Path.Combine(sammel, Zielname);
            o.Repariert = alle.Where(x => x.Art == "repariert")
                .OrderBy(x =>
                    Dateien.Gleich(x.P, gewaehlt) ? 0
                    : Dateien.Gleich(x.P, platz) ? 1
                    : 2
                )
                .Select(x => x.P)
                .FirstOrDefault();
            o.Ziel = o.Repariert ?? platz;
            return o;
        }

        public static Armaort Suchen(string gewaehlt, string ziel = null)
        {
            if (string.IsNullOrWhiteSpace(gewaehlt))
                return null;
            string p;
            try
            {
                p = Voll(gewaehlt);
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException)
            {
                return null;
            }
            if (
                !Directory.Exists(p)
                && (!p.EndsWith(Zielname, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(p = Path.GetDirectoryName(p)))
            )
                return null;
            Armaort o;
            if (!File.Exists(Path.Combine(p, Exe)))
                o = Lesen(p, null);
            else
            {
                var a = Path.GetDirectoryName(p);
                if (a == null)
                    return null;
                o = Lesen(a, p);
                var b = Path.GetDirectoryName(a);
                if ((o.Sep == null || o.Dez == null) && b != null)
                {
                    var h = Lesen(b, p);
                    if (h.Sep != null && h.Dez != null)
                        o = h;
                }
            }
            if (ziel != null)
            {
                o.Ziel = Voll(ziel);
                o.Repariert = Art(o.Ziel) == "repariert" ? o.Ziel : null;
            }
            o.Fehlt.AddRange(Maengel("dez", o.Dez));
            o.Fehlt.AddRange(Maengel("sep", o.Sep));
            if (o.Fehlt.Count == 0)
            {
                var w = ImWeg(o);
                if (w != null)
                    o.Fehlt.Add(w);
            }
            return o;
        }

        static string Voll(string p)
        {
            p = Path.GetFullPath(p.Trim().Trim('"'));
            return p.Length <= 3 ? p : p.TrimEnd('\\', '/');
        }

        public static string ImWeg(Armaort o)
        {
            string z = o.Ziel.TrimEnd('\\') + "\\";
            foreach (var q in new[] { o.Sep, o.Dez }.Where(x => x != null))
            {
                var r = q.TrimEnd('\\') + "\\";
                if (z.StartsWith(r, StringComparison.OrdinalIgnoreCase) || r.StartsWith(z, StringComparison.OrdinalIgnoreCase))
                    return T.X(
                        "Die reparierte Fassung darf nicht in den Ordner eines Originals. Die Originale bleiben unberührt.",
                        "The repaired version must not go into the folder of an original. The originals stay untouched."
                    );
            }
            if (File.Exists(o.Ziel))
                return T.X("Statt des Zielordners liegt dort eine Datei: ", "There is a file where the target folder should be: ") + o.Ziel;
            if (!Directory.Exists(o.Ziel))
                return null;
            if ((File.GetAttributes(o.Ziel) & FileAttributes.ReparsePoint) != 0)
                return T.X(
                        "Der Zielordner ist nur eine Verknüpfung. Bitte nimm einen richtigen Ordner: ",
                        "The target folder is only a link. Please use a real folder: "
                    ) + o.Ziel;
            var art = Art(o.Ziel);
            if (art == "sep" || art == "dez")
                return T.X(
                        "In diesem Ordner liegt ein Original, das fasse ich nicht an: ",
                        "This folder holds an original, I will not touch it: "
                    ) + o.Ziel;
            return File.Exists(Path.Combine(o.Ziel, Protokoll)) || !Directory.EnumerateFileSystemEntries(o.Ziel).Any()
                ? null
                : T.X(
                    "In diesem Ordner liegt schon etwas anderes, das lasse ich in Ruhe: ",
                    "This folder already holds something else, I leave it alone: "
                ) + o.Ziel;
        }
    }
}
