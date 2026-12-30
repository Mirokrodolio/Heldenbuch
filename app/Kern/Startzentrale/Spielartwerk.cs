using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ancaria.Kern.Grafikwahl;

namespace Ancaria.Kern.Startzentrale
{
    public static class Spielartwerk
    {
        public const string Bote = "ancaria-start",
            Vorher = @"Ancaria-Grafik\Staende-vorher";
        const string Halb = ".ancaria-neu",
            Zettelkopf = "# Vom Launcher angelegt: zeigt Sacred Gear die Spielstaende dieser Spielart.";
        const int Laufplatz = 96,
            Letzter = 89;

        public static bool Darf(string von, string nach) =>
            von != nach
            && (
                nach == Spielart.Alt ? von == Spielart.AltMods
                : nach == Spielart.AltMods ? von == Spielart.Alt
                : nach == Spielart.Neu ? !Spielart.Tiere(von)
                : nach == Spielart.NeuMods
            );

        public sealed class Kopie
        {
            public string Von,
                Datei,
                Als;
        }

        static int Nummer(string n)
        {
            var m = Regex.Match(n, @"\d+");
            return m.Success && int.TryParse(m.Value, out var i) ? i : -1;
        }

        static bool Partie(FileInfo f) => f.Extension.Equals(".PAK", StringComparison.OrdinalIgnoreCase);

        static string Sha(FileInfo f) => Umschalter.Sha(f.FullName);

        public static List<FileInfo> Andere(string spiel, string von, string nach, bool nurNeuere)
        {
            var ziel = Path.Combine(spiel, Spielart.Rel(nach));
            if (Spielart.Gleich(spiel, von, nach) || Directory.Exists(ziel) && !Spielart.Offen(ziel))
                return new List<FileInfo>();
            var hier = Spielart.Dateien1(ziel);
            var dort = Spielart
                .Dateien1(Path.Combine(spiel, Spielart.Rel(von)))
                .Where(f => f.Length > 0 && !(Partie(f) && Nummer(f.Name) == Laufplatz))
                .ToList();
            var partien = dort.Where(Partie).ToList();
            var selbst = partien
                .Where(f => Nummer(f.Name) >= 97 && Nummer(f.Name) <= 99)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .ToList();
            var hand = partien.Except(selbst).Select(f => f.LastWriteTimeUtc).DefaultIfEmpty().Max();
            foreach (var f in selbst.Where((f, i) => i > 0 || f.LastWriteTimeUtc <= hand))
                dort.Remove(f);
            if (nurNeuere)
                foreach (var pak in new[] { true, false })
                {
                    var grenze = hier.Where(f => Partie(f) == pak && !(pak && Nummer(f.Name) == Laufplatz))
                        .Select(f => f.LastWriteTimeUtc)
                        .DefaultIfEmpty()
                        .Max();
                    dort.RemoveAll(f => Partie(f) == pak && f.LastWriteTimeUtc <= grenze);
                }
            if (dort.Count == 0)
                return dort;
            return dort.Where(f => Derselbe(hier, f) == null)
                .OrderBy(f => f.LastWriteTimeUtc)
                .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        static FileInfo Derselbe(List<FileInfo> hier, FileInfo f) =>
            hier.Where(h => h.Length == f.Length)
                .OrderByDescending(h => h.Name.Equals(f.Name, StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault(h => Sha(h) == Sha(f));

        public static int Dort(string spiel, string von, string nach, string datei)
        {
            var f = new FileInfo(Path.Combine(spiel, Spielart.Rel(von), datei));
            if (!f.Exists)
                return -1;
            var h = Derselbe(Spielart.Dateien1(Path.Combine(spiel, Spielart.Rel(nach))), f);
            if (h != null)
                return Nummer(h.Name);
            using (Umschalter.Allein(spiel))
                return Nummer(Kopieren(spiel, von, nach, new List<FileInfo> { f })[0].Als);
        }

        static string Frei(string ordner, FileInfo f)
        {
            bool Da(string n) => File.Exists(Path.Combine(ordner, n));
            int nr = Nummer(f.Name);
            bool pak = Partie(f);
            if ((!pak || nr >= 0 && nr <= Letzter) && !Da(f.Name))
                return f.Name;
            for (int i = pak ? 1 : 0; i <= (pak ? Letzter : 99); i++)
            {
                var n = (pak ? "GAME" : "HERO") + i.ToString("00") + (pak ? ".PAK" : ".PAX");
                if (!Da(n))
                    return n;
            }
            return null;
        }

        static void Hinein(FileInfo von, string ziel)
        {
            var roh = Dateien.Lesen(von.FullName);
            var t = ziel + Dateien.Neu;
            try
            {
                Dateien.Daneben(t, roh);
                if (Dateien.Sha(File.ReadAllBytes(t)) != Dateien.Sha(roh))
                    throw new IOException(T.X("Die Kopie stimmt nicht: ", "The copy is wrong: ") + von.Name);
                File.SetLastWriteTimeUtc(t, von.LastWriteTimeUtc);
                Dateien.Schritt?.Invoke("kopie");
                Dateien.Schieben(t, ziel);
            }
            finally
            {
                try
                {
                    if (File.Exists(t))
                        File.Delete(t);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
        }

        static void Platz(string spiel, long bedarf)
        {
            try
            {
                var d = new DriveInfo(Path.GetPathRoot(Dateien.Normal(spiel)));
                if (d.AvailableFreeSpace < bedarf + (100L << 20))
                    throw new HinweisFehler(
                        T.X("Auf Laufwerk ", "There is not enough free space on drive ")
                            + d.Name
                            + T.X(" ist zu wenig Platz für die Spielstände.", " for the saves.")
                    );
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException) { }
        }

        static List<Kopie> Kopieren(string spiel, string von, string nach, List<FileInfo> was)
        {
            var l = new List<Kopie>();
            if (was.Count == 0)
                return l;
            Platz(spiel, was.Sum(f => f.Length));
            var o = Path.Combine(spiel, Spielart.Rel(nach));
            Directory.CreateDirectory(o);
            foreach (var f in was)
            {
                var n = Frei(o, f);
                if (n == null)
                    throw new HinweisFehler(
                        T.X(
                            "Es ist kein Platz für Spielstände mehr frei. Lösch erst einen alten.",
                            "There is no free slot for saves left. Delete an old one first."
                        )
                    );
                Moddaten(spiel, Spielart.Kennung(spiel, von, f.Name), Spielart.Kennung(spiel, nach, n));
                Hinein(f, Path.Combine(o, n));
                l.Add(
                    new Kopie
                    {
                        Von = von,
                        Datei = f.Name,
                        Als = n,
                    }
                );
            }
            return l;
        }

        static void Moddaten(string spiel, string von, string nach)
        {
            var m = Path.Combine(spiel, "mods");
            if (von == nach || !Directory.Exists(m))
                return;
            foreach (var d in Directory.GetDirectories(m))
            {
                if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0)
                    continue;
                var q = Path.Combine(d, "saves", von);
                if (!Directory.Exists(q))
                    continue;
                var z = Path.Combine(d, "saves", nach);
                if (Directory.Exists(z))
                    Directory.Delete(z, true);
                foreach (var x in Dateien.Alle(q).ToList())
                {
                    var p = Path.Combine(z, x.Key.Replace('/', '\\'));
                    Directory.CreateDirectory(Path.GetDirectoryName(p));
                    File.Copy(x.Value, p, false);
                }
            }
        }

        public static List<Kopie> Mitnehmen(string spiel, string von, string nach, bool nurNeuere)
        {
            if (!Darf(von, nach))
                return new List<Kopie>();
            Spiel.MussAusSein(spiel);
            using (Umschalter.Allein(spiel))
                return Kopieren(spiel, von, nach, Andere(spiel, von, nach, nurNeuere));
        }

        public static List<KeyValuePair<string, int>> Anderswo(string spiel)
        {
            var hier = Spielart.Haupt(spiel, Spielart.Aktiv(spiel));
            return Spielart
                .Vorhandene(spiel)
                .Where(a => Darf(a, hier))
                .Select(a => new KeyValuePair<string, int>(a, Andere(spiel, a, hier, false).Count(Partie)))
                .Where(x => x.Value > 0)
                .ToList();
        }

        static void Weg(string ordner)
        {
            if (Verknuepfung.Ist(ordner))
            {
                Verknuepfung.Weg(ordner);
                return;
            }
            if (!Directory.Exists(ordner))
                return;
            foreach (var f in Directory.GetFiles(ordner))
            {
                File.SetAttributes(f, FileAttributes.Normal);
                File.Delete(f);
            }
            foreach (var o in Directory.GetDirectories(ordner))
                Weg(o);
            Directory.Delete(ordner, false);
        }

        static void Umbenennen(string von, string nach)
        {
            Dateien.Schritt?.Invoke("umbenennen");
            for (int i = 0; ; i++)
                try
                {
                    Directory.Move(von, nach);
                    return;
                }
                catch (Exception e)
                    when (i < 20
                        && (e is IOException || e is UnauthorizedAccessException)
                        && Directory.Exists(von)
                        && !Directory.Exists(nach)
                    )
                {
                    System.Threading.Thread.Sleep(100);
                }
        }

        static HinweisFehler KeinVerweis(Exception e) =>
            new HinweisFehler(
                T.X(
                    "Auf diesem Laufwerk gehen Sacra Ancaria und Mods nicht sicher zusammen, weil Mods sonst die falschen Spielstände ändern. Schalte zum Spielen mit Mods SacredBild ein.",
                    "On this drive Sacra Ancaria and mods do not work together safely, because mods would change the wrong saves. Switch on SacredBild to play with mods."
                ),
                e
            );

        static void Bereiten(string spiel, string a)
        {
            var o = Path.Combine(spiel, "remaster", a);
            if (!Spielart.ModArt(a))
            {
                if (a != Spielart.Alt)
                    Directory.CreateDirectory(Path.Combine(o, "save"));
                return;
            }
            if (Directory.Exists(o))
            {
                if (a == Spielart.NeuMods)
                    Directory.CreateDirectory(Path.Combine(o, "save"));
                return;
            }
            var tmp = o + Halb;
            Weg(tmp);
            var zwilling = Spielart.Zwilling(a);
            var staende = a == Spielart.NeuMods ? Spielart.Dateien1(Path.Combine(spiel, Spielart.Rel(zwilling))) : new List<FileInfo>();
            Platz(spiel, staende.Sum(f => f.Length));
            Dateien.Schritt?.Invoke("anlegen");
            try
            {
                Directory.CreateDirectory(Path.Combine(tmp, "Pak"));
                var save = Path.Combine(tmp, "save");
                if (a == Spielart.AltMods)
                    try
                    {
                        Directory.CreateDirectory(Path.Combine(spiel, "save"));
                        Verknuepfung.Anlegen(save, Path.Combine(spiel, "save"));
                    }
                    catch (IOException e)
                    {
                        throw KeinVerweis(e);
                    }
                else
                {
                    Directory.CreateDirectory(save);
                    foreach (var f in staende)
                    {
                        Moddaten(spiel, Spielart.Kennung(spiel, zwilling, f.Name), Spielart.Kennung(spiel, a, f.Name));
                        Hinein(f, Path.Combine(save, f.Name));
                    }
                }
                var pak = Path.Combine(spiel, "remaster", a == Spielart.AltMods ? "Pak" : Spielart.Neu + @"\Pak");
                foreach (var n in new[] { "Texture.TMP", "Texture.lst", "Models.tmp" })
                {
                    var q = Path.Combine(pak, n);
                    if (File.Exists(q))
                        File.Copy(q, Path.Combine(tmp, "Pak", n), true);
                }
                Umbenennen(tmp, o);
            }
            catch
            {
                try
                {
                    Weg(tmp);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                throw;
            }
        }

        static List<Kopie> Zusammenlegen(string spiel, bool heim = false)
        {
            var l = new List<Kopie>();
            var o = Path.Combine(spiel, "remaster", Spielart.AltMods);
            if (!Spielart.Vier(spiel) || !Directory.Exists(o))
                return l;
            var save = Path.Combine(o, "save");
            var neu = save + Halb;
            bool verweis = Verknuepfung.Ist(save);
            if (Spielart.Gleich(spiel, Spielart.Alt, Spielart.AltMods) && Directory.Exists(save))
            {
                if (verweis)
                    Directory.CreateDirectory(Path.Combine(spiel, "save"));
                return l;
            }
            if (verweis && !heim && !Umgezogen(save))
                return l;
            Weg(neu);
            Directory.CreateDirectory(Path.Combine(spiel, "save"));
            try
            {
                Verknuepfung.Anlegen(neu, Path.Combine(spiel, "save"));
            }
            catch (IOException e)
            {
                throw KeinVerweis(e);
            }
            try
            {
                if (verweis)
                    Verknuepfung.Weg(save);
                else if (Directory.Exists(save))
                {
                    l = Kopieren(spiel, Spielart.AltMods, Spielart.Alt, Andere(spiel, Spielart.AltMods, Spielart.Alt, false));
                    if (Directory.EnumerateFileSystemEntries(save).Any())
                    {
                        var ab = Path.Combine(spiel, Vorher);
                        Directory.CreateDirectory(ab);
                        var name = Path.Combine(ab, Spielart.AltMods + "_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                        var z = name;
                        for (int i = 2; Directory.Exists(z); i++)
                            z = name + "_" + i;
                        Umbenennen(save, z);
                    }
                    else
                        Directory.Delete(save, false);
                }
                Umbenennen(neu, save);
                return l;
            }
            catch
            {
                try
                {
                    Weg(neu);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                throw;
            }
        }

        static bool Umgezogen(string verweis)
        {
            var z = Verknuepfung.Ziel(verweis)?.TrimEnd('\\');
            return z != null
                && z.EndsWith(@"\save", StringComparison.OrdinalIgnoreCase)
                && !Directory.Exists(z)
                && Directory.Exists(Path.GetPathRoot(z));
        }

        public static string Woanders(string spiel)
        {
            var z =
                Spielart.Aktiv(spiel) == Spielart.AltMods ? Verknuepfung.Ziel(Path.Combine(spiel, Spielart.Rel(Spielart.AltMods))) : null;
            return z == null || Dateien.Gleich(z, Path.Combine(spiel, "save")) ? null : z;
        }

        public static void Heim(string spiel)
        {
            Spiel.MussAusSein(spiel);
            using (Umschalter.Allein(spiel))
                if (Woanders(spiel) != null)
                    Zusammenlegen(spiel, true);
        }

        public static bool Umlenken(string spiel)
        {
            var a = Spielart.Aktiv(spiel);
            bool noetig = Spielart.BrauchtUmlenkung(spiel, a);
            var b = Path.Combine(spiel, "mods", Bote);
            if (!File.Exists(Path.Combine(b, "mod.lua")))
                return !noetig;
            var zettel = Path.Combine(b, "overlay.txt");
            var texte = Reborn.Textregel(spiel, b);
            var soll =
                Zettelkopf
                + (noetig ? "\r\nsaves = " + a : "")
                + (texte == null ? "" : "\r\n# Texte von ReBorn HD fuer eine Fassung, die ihre Sprache unter scripts\\us hat\r\n" + texte)
                + "\r\n";
            if (noetig)
            {
                Directory.CreateDirectory(Spielart.Grund(spiel));
                var v = Path.Combine(b, a);
                var z = Verknuepfung.Ziel(v);
                if (z == null || !Dateien.Gleich(z, Spielart.Grund(spiel)))
                {
                    if (Directory.Exists(v))
                    {
                        if (!Verknuepfung.Ist(v))
                            throw new HinweisFehler(
                                T.X(
                                    "Im Ordner des Mods „Verbindung zum Launcher“ liegt etwas, das dort nicht hingehört: ",
                                    "The folder of the mod “Link to the launcher” contains something that does not belong there: "
                                ) + a
                            );
                        Verknuepfung.Weg(v);
                    }
                    try
                    {
                        Verknuepfung.Anlegen(v, Spielart.Grund(spiel));
                    }
                    catch (IOException e)
                    {
                        throw KeinVerweis(e);
                    }
                }
            }
            if (noetig || texte != null)
            {
                if (!File.Exists(zettel) || Dateien.TextLesen(zettel) != soll)
                    Dateien.Schreiben(zettel, soll);
            }
            else if (File.Exists(zettel) && Dateien.TextLesen(zettel).StartsWith(Zettelkopf))
                File.Delete(zettel);
            foreach (var x in new[] { Spielart.Neu, Spielart.NeuMods }.Where(x => !noetig || x != a))
                Verknuepfung.Weg(Path.Combine(b, x));
            return true;
        }

        public static bool Umgelenkt(string spiel)
        {
            var a = Spielart.Aktiv(spiel);
            if (!Spielart.BrauchtUmlenkung(spiel, a))
                return true;
            var b = Path.Combine(spiel, "mods", Bote);
            var z = Verknuepfung.Ziel(Path.Combine(b, a));
            return z != null && Dateien.Gleich(z, Spielart.Grund(spiel)) && File.Exists(Path.Combine(b, "overlay.txt"));
        }

        public static void Loslassen(string spiel)
        {
            foreach (var x in new[] { Spielart.Neu, Spielart.NeuMods })
                Verknuepfung.Weg(Path.Combine(spiel, "mods", Bote, x));
        }

        public static List<Kopie> Abgleichen(string spiel)
        {
            if (!Spielart.Da(spiel))
            {
                Umlenken(spiel);
                return new List<Kopie>();
            }
            Spiel.MussAusSein(spiel);
            using (Umschalter.Allein(spiel))
            {
                foreach (var a in new[] { Spielart.AltMods, Spielart.NeuMods })
                    Weg(Path.Combine(spiel, "remaster", a) + Halb);
                var l = Zusammenlegen(spiel);
                Umlenken(spiel);
                return l;
            }
        }

        public static void Setzen(string spiel, string a)
        {
            if (!Spielart.Da(spiel))
                throw new HinweisFehler(
                    T.X("Sacra Ancaria ist gerade nicht eingeschaltet.", "Sacra Ancaria is not switched on right now.")
                );
            if (!Spielart.Hat(spiel, a))
                throw new HinweisFehler(
                    T.X("Das kann diese Fassung von Sacra Ancaria nicht.", "This version of Sacra Ancaria cannot do that.")
                );
            Spiel.MussAusSein(spiel);
            using (Umschalter.Allein(spiel))
            {
                Bereiten(spiel, a);
                if (Spielart.Gewaehlt(spiel) != a)
                {
                    var p = Path.Combine(spiel, Spielart.Ini);
                    var i = IniDatei.Lesen(p);
                    i.Setzen("motore", "modalita", a);
                    Dateien.Schreiben(p, i.Inhalt());
                }
                Zusammenlegen(spiel);
                Umlenken(spiel);
            }
        }

        public static string Passend(string spiel, bool mods, bool gear)
        {
            var a = Spielart.Aktiv(spiel);
            return Spielart.Vier(spiel) && !Spielart.ModArt(a) && gear && (mods || a == Spielart.Alt) ? Spielart.Zwilling(a) : a;
        }

        public static void VorEntfernen(string spiel)
        {
            using (Umschalter.Allein(spiel))
            {
                var s = Path.Combine(spiel, Spielart.Rel(Spielart.AltMods));
                if (Verknuepfung.Ist(s) && Spielart.Gleich(spiel, Spielart.Alt, Spielart.AltMods))
                    Verknuepfung.Weg(s);
            }
        }
    }
}

namespace Ancaria.Kern.Startzentrale
{
    public sealed class SpielartBefehl : IBefehl
    {
        public string Name => "spielart";
        public string Hilfe =>
            T.X(
                "spielart --spiel ORDNER [--setzen ART] [--mitnehmen ART] [--abgleichen]  Spielart von Sacra Ancaria und ihre Spielstände",
                "spielart --spiel FOLDER [--setzen MODE] [--mitnehmen MODE] [--abgleichen]  way to play of Sacra Ancaria and its saves"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string N(string n)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
            var o = N("--spiel");
            if (o == null)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            if (N("--tot") != null)
            {
                int k = 0,
                    bei = int.Parse(N("--tot"));
                Dateien.Schritt = x =>
                {
                    if (++k == bei)
                    {
                        System.Diagnostics.Process.GetCurrentProcess().Kill();
                        System.Threading.Thread.Sleep(5000);
                    }
                };
            }
            void Kopien(List<Spielartwerk.Kopie> l)
            {
                foreach (var k in l)
                    aus.WriteLine(k.Datei + " -> " + k.Als);
            }
            if (a.Contains("--abgleichen"))
                Kopien(Spielartwerk.Abgleichen(o));
            if (N("--setzen") != null)
                Spielartwerk.Setzen(o, N("--setzen"));
            if (N("--mitnehmen") != null)
                Kopien(Spielartwerk.Mitnehmen(o, N("--mitnehmen"), Spielart.Haupt(o, Spielart.Aktiv(o)), !a.Contains("--alle")));
            aus.WriteLine(T.X("Gilt: ", "Active: ") + Spielart.Aktiv(o) + ", " + Spielart.Ordner(o));
            foreach (var x in Spielart.Vorhandene(o))
                aus.WriteLine(x + ": " + Spielart.Dateien1(Path.Combine(o, Spielart.Rel(x))).Count);
            return 0;
        }
    }
}
