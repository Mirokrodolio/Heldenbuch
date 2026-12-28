using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Werkbank
{
    public enum Stufe
    {
        Gut,
        Hinweis,
        Achtung,
        Fehler,
    }

    public sealed class Befund
    {
        public Stufe Stufe;
        public string Art,
            Titel,
            Rat;
        public List<string> Stellen = new List<string>();
    }

    public sealed class Weggelassen
    {
        public string Pfad,
            Grund;
    }

    public sealed class ModPaket
    {
        public ModInfo Mod;
        public LuaTafel Tafel;
        public string Ordner;
        public long Groesse;
        public string LetzteVersion;
        public List<KeyValuePair<string, string>> Drin = new List<KeyValuePair<string, string>>();
        public List<Weggelassen> Draussen = new List<Weggelassen>();
        public List<Befund> Befunde = new List<Befund>();
        public bool Geht => Befunde.All(b => b.Stufe != Stufe.Fehler);

        public string Vorschlag
        {
            get
            {
                var v = LetzteVersion != null && ModListe.Vergleiche(LetzteVersion, Mod.Version) > 0 ? LetzteVersion : Mod.Version;
                var m = Regex.Match(v, @"^(.*?)(\d+)\D*$");
                return m.Success && m.Groups[2].Length < 9 ? m.Groups[1].Value + (int.Parse(m.Groups[2].Value) + 1) : "1.0.0";
            }
        }
    }

    public static class ModPruefung
    {
        static readonly HashSet<string> Programme = new HashSet<string>(
            ".exe .com .scr .msi .msp .bat .cmd .ps1 .psm1 .psd1 .vbs .vbe .js .jse .wsf .wsh .hta .lnk .reg .cpl .jar .sh .pif .gadget .inf .url .dll .asi".Split(
                ' '
            ),
            StringComparer.OrdinalIgnoreCase
        );
        static readonly HashSet<string> Texte = new HashSet<string>(
            ".lua .txt .md .json .rml .rcss .css .html .htm .xml .ini .cfg .csv .toml .yml .yaml .svg".Split(' '),
            StringComparer.OrdinalIgnoreCase
        );
        static readonly HashSet<string> Muell = new HashSet<string>(
            ".bak .tmp .temp .orig .old .swp .log .dmp .pdb .psd .kra .xcf .blend .blend1 .zip .7z .rar .gz".Split(' '),
            StringComparer.OrdinalIgnoreCase
        );
        static readonly HashSet<string> Werkordner = new HashSet<string>(
            "node_modules __pycache__ bin obj backup backups".Split(' '),
            StringComparer.OrdinalIgnoreCase
        );
        static readonly string[] Allerwelt =
        {
            "user",
            "users",
            "admin",
            "administrator",
            "benutzer",
            "besitzer",
            "owner",
            "gast",
            "guest",
            "test",
            "public",
            "default",
            "name",
            "computer",
            "home",
            "sacred",
            "game",
            "gamer",
            "player",
            "spieler",
        };
        public const int BrowserGrenze = 25;

        public static string NichtDabei(string pfad, ICollection<string> gespeichert = null, bool configGebraucht = false)
        {
            var t = pfad.Split('/');
            var n = t[t.Length - 1];
            var e = Path.GetExtension(n);

            if (
                t.Take(t.Length - 1)
                    .Where(
                        (x, i) =>
                            i > 0
                            || !(
                                x.Equals("bin", StringComparison.OrdinalIgnoreCase) && e.Equals(".bin", StringComparison.OrdinalIgnoreCase)
                            )
                    )
                    .Any(x => x.StartsWith(".") || Werkordner.Contains(x))
            )
                return T.X("Arbeitsordner", "Working folder");
            if (t.Length > 1 && t[0].Equals("cache", StringComparison.OrdinalIgnoreCase))
                return T.X("Vom Spiel erzeugt, kann Spieldaten enthalten", "Made by the game, may contain game data");
            if (t.Length > 1 && (t[0] == "saves" || t[0] == "save") || t.Length == 1 && gespeichert != null && gespeichert.Contains(n))
                return T.X("Beim Spielen entstanden", "Created while playing");
            if (pfad == "config.lua" && !configGebraucht)
                return T.X("Deine eigenen Einstellungen", "Your own settings");
            if (
                n.StartsWith(".")
                || n.EndsWith("~")
                || n.EndsWith(Dateien.Neu)
                || n.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase)
                || n.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)
            )
                return T.X("Hilfsdatei", "Helper file");
            if (Muell.Contains(e) || Regex.IsMatch(n, @" - (Kopie|Copy)( \(\d+\))?\.|\((\d)\)\.\w+$"))
                return T.X("Arbeitsdatei oder Kopie", "Working file or copy");
            return null;
        }

        public static ModPaket Einlesen(string ordner)
        {
            ordner = Dateien.Normal(ordner);
            if (!Directory.Exists(ordner))
                throw new HinweisFehler(T.X("Diesen Ordner gibt es nicht: ", "This folder does not exist: ") + ordner);
            if (!File.Exists(Path.Combine(ordner, "mod.lua")))
                throw new HinweisFehler(
                    T.X(
                        "In diesem Ordner liegt keine mod.lua. Ein Mod ist ein Ordner mit mod.lua und main.lua: ",
                        "There is no mod.lua in this folder. A mod is a folder with mod.lua and main.lua: "
                    ) + ordner
                );
            var p = new ModPaket { Ordner = ordner, Mod = ModListe.Einer(ordner) };
            try
            {
                p.Tafel = LuaTafel.Lesen(Dateien.TextLesen(Path.Combine(ordner, "mod.lua")));
            }
            catch (Exception e) when (e is FormatException || e is IOException) { }
            var alle = Dateien.Alle(ordner).OrderBy(x => x.Key, StringComparer.Ordinal).ToList();
            var gespeichert = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool config = false;
            foreach (var x in alle.Where(x => x.Key.EndsWith(".lua", StringComparison.OrdinalIgnoreCase) && NichtDabei(x.Key) == null))
            {
                var q = Text(x.Value);
                foreach (Match m in Regex.Matches(q, @"\bsave\s*\(\s*['""]([^'""/\\]+)['""]"))
                    gespeichert.Add(m.Groups[1].Value);
                if (Regex.IsMatch(q, @"\brequire\s*\(?\s*['""]config['""]"))
                    config = true;
            }
            foreach (var x in alle)
            {
                var g = NichtDabei(x.Key, gespeichert, config);
                if (g == null)
                {
                    p.Drin.Add(x);
                    p.Groesse += new FileInfo(x.Value).Length;
                }
                else
                    p.Draussen.Add(new Weggelassen { Pfad = x.Key, Grund = g });
            }
            return p;
        }

        static string Text(string pfad)
        {
            try
            {
                return Dateien.TextLesen(pfad);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return "";
            }
        }

        public static ModPaket Pruefen(string ordner, string spiel, string letzte, IEnumerable<string> inDerListe = null)
        {
            var p = Einlesen(ordner);
            p.LetzteVersion = letzte;
            var m = p.Mod;
            Befund B(Stufe s, string art, string titel, string rat = null, IEnumerable<string> stellen = null)
            {
                var b = new Befund
                {
                    Stufe = s,
                    Art = art,
                    Titel = titel,
                    Rat = rat,
                };
                if (stellen != null)
                    b.Stellen.AddRange(stellen);
                p.Befunde.Add(b);
                return b;
            }
            if (m.Kaputt || p.Tafel == null)
            {
                B(
                    Stufe.Fehler,
                    "modlua",
                    T.X("mod.lua ist nicht in Ordnung", "mod.lua is not right"),
                    m.Fehler ?? T.X("Die Datei lässt sich nicht lesen.", "The file cannot be read.")
                );
                return p;
            }

            var f = p.Tafel.Felder;
            if (!f.TryGetValue("version", out var v) || !(v is string))
                B(
                    Stufe.Fehler,
                    "version",
                    T.X("Die Version fehlt oder steht ohne Anführungszeichen", "The version is missing or not in quotes"),
                    T.X("Schreib in mod.lua: version = '0.1.0',", "Write in mod.lua: version = '0.1.0',")
                );
            else if (letzte == null)
                B(Stufe.Gut, "version", T.X("Erste Veröffentlichung, Version ", "First release, version ") + m.Version);
            else if (ModListe.Vergleiche(m.Version, letzte) > 0)
                B(Stufe.Gut, "version", T.X("Version ", "Version ") + m.Version + T.X(" ist neuer als ", " is newer than ") + letzte);
            else
                B(
                    Stufe.Fehler,
                    "version-alt",
                    m.Version == letzte
                        ? T.X("Version ", "Version ") + letzte + T.X(" ist schon veröffentlicht", " is already published")
                        : T.X("Version ", "Version ")
                            + m.Version
                            + T.X(" ist älter als die letzte (", " is older than the last one (")
                            + letzte
                            + ")",
                    T.X(
                        "Ohne höhere Nummer merkt niemand, dass es etwas Neues gibt.",
                        "Without a higher number nobody notices that there is something new."
                    )
                );
            foreach (var x in new[] { "requires", "settings", "keys", "config" })
                if (f.TryGetValue(x, out var w) && w != null && !(w is LuaTafel))
                    B(Stufe.Fehler, "modlua", "mod.lua: " + x + T.X(" muss eine Liste in { } sein", " must be a list in { }"));
            if (!p.Drin.Any(x => x.Key == "main.lua"))
                B(
                    Stufe.Fehler,
                    "mainlua",
                    T.X("main.lua fehlt", "main.lua is missing"),
                    T.X("Ohne diese Datei lädt das Spiel den Mod nicht.", "Without this file the game does not load the mod.")
                );
            var luecken = new List<string>();
            if (string.IsNullOrWhiteSpace(p.Tafel.Text("name")))
                luecken.Add("name");
            if (m.Text.Length < 15)
                luecken.Add("description");
            if (m.Autor.Length == 0 || m.Autor == "Me" || m.Autor == "You")
                luecken.Add("author");
            if (luecken.Count > 0)
                B(
                    Stufe.Achtung,
                    "texte",
                    T.X("In mod.lua fehlt noch: ", "Still missing in mod.lua: ") + string.Join(", ", luecken),
                    T.X(
                        "Das sehen Spieler zuerst: Name, ein Satz zum Inhalt und wer es gemacht hat.",
                        "Players see this first: the name, one sentence about it and who made it."
                    )
                );
            else
                B(Stufe.Gut, "texte", T.X("Name, Beschreibung und Autor sind da", "Name, description and author are there"));
            var fremderName = m.Id.StartsWith("ancaria-") ? null : ModTexte.Name(m.Id);
            if (fremderName != null)
                B(
                    Stufe.Achtung,
                    "kennung",
                    T.X("Die Kennung „", "The id “")
                        + m.Id
                        + T.X("“ benutzt schon der Mod ", "” is already used by the mod ")
                        + fremderName,
                    T.X(
                        "Beide zusammen gehen nicht. Nimm in mod.lua eine eigene, zum Beispiel mit deinem Namen davor.",
                        "They cannot be used together. Choose your own in mod.lua, for example with your name in front."
                    )
                );
            if (m.Automatik || m.Id.EndsWith("-test", StringComparison.OrdinalIgnoreCase))
                B(
                    Stufe.Achtung,
                    "test",
                    T.X("Das sieht nach einem Testmod aus", "This looks like a test mod"),
                    T.X(
                        "Für Spieler gehört „automation = true“ nicht in die mod.lua.",
                        "For players, “automation = true” does not belong in mod.lua."
                    )
                );
            var kennt = new HashSet<string>(inDerListe ?? new string[0]) { "sacred-gear", "sacred-bild" };
            var unbekannt = m.Braucht.Where(x => !kennt.Contains(x) && ModTexte.Name(x) == null).ToList();
            if (unbekannt.Count > 0)
                B(
                    Stufe.Achtung,
                    "braucht",
                    T.X("Braucht einen Mod, der in keiner bekannten Liste steht", "Needs a mod that is in no known list"),
                    T.X(
                        "Spieler bekommen ihn nicht von allein. Schreib dazu, woher er kommt, oder veröffentliche ihn in derselben Liste.",
                        "Players will not get it by themselves. Say where it comes from, or publish it in the same list."
                    ),
                    unbekannt
                );

            if (p.Draussen.Count > 0)
                B(
                    Stufe.Hinweis,
                    "draussen",
                    p.Draussen.Count == 1
                        ? T.X("1 Datei bleibt draußen", "1 file is left out")
                        : p.Draussen.Count + T.X(" Dateien bleiben draußen", " files are left out"),
                    T.X(
                        "Spieler brauchen sie nicht. In deinem Ordner bleiben sie liegen.",
                        "Players do not need them. They stay in your folder."
                    ),
                    p.Draussen.Select(x => x.Pfad + "  (" + x.Grund + ")")
                );
            var prog = p.Drin.Where(x => Programme.Contains(Path.GetExtension(x.Key))).Select(x => x.Key).ToList();
            if (prog.Count > 0)
                B(
                    Stufe.Fehler,
                    "programme",
                    T.X("Programme und Skripte dürfen nicht in einen Mod", "Programs and scripts must not be in a mod"),
                    T.X(
                        "Ein Gear-Mod besteht aus Lua, Bildern und Daten. Alles andere macht Spielern zu Recht Angst.",
                        "A Gear mod is made of Lua, pictures and data. Anything else rightly scares players."
                    ),
                    prog
                );
            var luas = p.Drin.Where(x => x.Key.EndsWith(".lua", StringComparison.OrdinalIgnoreCase)).ToList();
            var quelltext = string.Join(
                "\n",
                p.Drin.Where(x => Texte.Contains(Path.GetExtension(x.Key)) && new FileInfo(x.Value).Length < 4 << 20)
                    .Select(x => Text(x.Value))
            );
            var verdacht = p
                .Drin.Where(x =>
                    Regex.IsMatch(
                        x.Key,
                        @"(^|[/_\-.])(test|tests|alt|old|kopie|copy|probe|debug|wip|todo)([/_\-.]|\d*\.)",
                        RegexOptions.IgnoreCase
                    ) && !quelltext.Contains(Path.GetFileNameWithoutExtension(x.Key))
                )
                .Select(x => x.Key)
                .ToList();

            verdacht.AddRange(
                luas.Where(x =>
                        x.Key != "main.lua"
                        && x.Key != "mod.lua"
                        && x.Key != "config.lua"
                        && !Regex.IsMatch(x.Key, @"^(constants|patches|data|bin|pak|scripts|world)/", RegexOptions.IgnoreCase)
                        && !verdacht.Contains(x.Key)
                        && !quelltext.Contains(Path.GetFileNameWithoutExtension(x.Key))
                    )
                    .Select(x => x.Key)
            );
            if (verdacht.Count > 0)
                B(
                    Stufe.Achtung,
                    "vergessen",
                    T.X("Vielleicht vergessen: Diese Dateien benutzt der Mod nicht", "Maybe forgotten: the mod does not use these files"),
                    T.X("Wenn du sie nicht brauchst, nimm sie aus dem Ordner.", "If you do not need them, take them out of the folder."),
                    verdacht
                );
            Spieldateien(p, spiel, B);
            Fremdes(p, spiel, B);
            Privates(p, B);
            var kaputt = p.Drin.Where(x => Texte.Contains(Path.GetExtension(x.Key))).Where(x => !Utf8(x.Value)).Select(x => x.Key).ToList();
            if (kaputt.Count > 0)
                B(
                    Stufe.Achtung,
                    "umlaute",
                    T.X("Umlaute kommen im Spiel falsch an", "Special characters will look wrong in the game"),
                    T.X("Speicher diese Dateien im Editor als „UTF-8“.", "Save these files as “UTF-8” in your editor."),
                    kaputt
                );

            var gross = p.Drin.Select(x => new { x.Key, L = new FileInfo(x.Value).Length }).OrderByDescending(x => x.L).ToList();
            var was =
                Dateien.Groesse(p.Groesse)
                + T.X(" in ", " in ")
                + p.Drin.Count
                + (p.Drin.Count == 1 ? T.X(" Datei", " file") : T.X(" Dateien", " files"));
            if (gross.Any(x => x.L > 200L << 20) || p.Groesse > 600L << 20 || p.Drin.Count > 20000)
                B(
                    Stufe.Fehler,
                    "groesse",
                    T.X("Zu groß für die Mod-Manager: ", "Too large for the mod managers: ") + was,
                    T.X("Grenzen: 200 MB je Datei, 600 MB je Mod.", "Limits: 200 MB per file, 600 MB per mod."),
                    gross.Take(3).Select(x => x.Key + "  " + Dateien.Groesse(x.L))
                );
            else
                B(
                    p.Groesse > 100L << 20 ? Stufe.Achtung : Stufe.Gut,
                    "groesse",
                    T.X("Größe: ", "Size: ") + was,
                    p.Groesse > 100L << 20
                        ? T.X(
                            "Das dauert beim Herunterladen. Lassen sich Bilder oder Töne verkleinern?",
                            "This takes a while to download. Can pictures or sounds be made smaller?"
                        )
                        : null
                );

            if (spiel != null)
                Gelaufen(p, spiel, B);
            p.Befunde = p.Befunde.OrderByDescending(x => x.Stufe).ToList();
            return p;
        }

        static void Spieldateien(ModPaket p, string spiel, Func<Stufe, string, string, string, IEnumerable<string>, Befund> B)
        {
            var geheim = p
                .Drin.Where(x =>
                    Regex.IsMatch(
                        Path.GetFileName(x.Key),
                        @"^(settings(NL)?\.cfg|gear_mods\.json|gear_realms\.json|hero\d+\.pa[xk]|game\d+\.pak)$",
                        RegexOptions.IgnoreCase
                    )
                )
                .Select(x => x.Key)
                .ToList();
            if (geheim.Count > 0)
                B(
                    Stufe.Fehler,
                    "privat",
                    T.X("Das sind deine eigenen Spieldaten", "These are your own game data"),
                    T.X(
                        "In settings.cfg stehen deine CD-Keys, die anderen sind Spielstände oder deine Mod-Liste. Nimm sie aus dem Ordner.",
                        "settings.cfg holds your CD keys, the others are saves or your mod list. Take them out of the folder."
                    ),
                    geheim
                );

            var ganz = new List<string>();
            var aehnlich = new List<string>();
            var nachGroesse = new Dictionary<long, List<FileInfo>>();
            var nachName = new Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase);
            if (spiel != null)
                foreach (var o in new[] { "", "PAK", "bin", "World", "scripts", "Templates", "font", "mp3", "movie" })
                {
                    var d = new DirectoryInfo(Path.Combine(spiel, o));
                    if (!d.Exists)
                        continue;
                    foreach (var i in d.EnumerateFiles("*", o == "" ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories))
                    {
                        if (i.Length < 64)
                            continue;
                        if (!nachGroesse.TryGetValue(i.Length, out var l))
                            nachGroesse[i.Length] = l = new List<FileInfo>();
                        l.Add(i);
                        if (!nachName.TryGetValue(i.Name, out var g) || g.Length < i.Length)
                            nachName[i.Name] = i;
                    }
                }
            foreach (var x in p.Drin)
            {
                var i = new FileInfo(x.Value);
                var e = Path.GetExtension(x.Key).ToLowerInvariant();
                if (nachGroesse.TryGetValue(i.Length, out var l) && l.Take(40).Any(o => Gleich(o.FullName, x.Value)))
                    ganz.Add(x.Key);
                else if (
                    (e == ".pak" || e == ".bin" || e == ".res" || e == ".wldx" || e == ".keyx")
                    && nachName.TryGetValue(i.Name, out var s)
                    && i.Length > s.Length / 2
                )
                    aehnlich.Add(x.Key);
            }
            if (ganz.Count > 0)
                B(
                    Stufe.Fehler,
                    "spieldatei",
                    T.X("Hier liegen Dateien aus dem Spiel", "There are files from the game in here"),
                    T.X(
                        "Die gehören den Rechteinhabern und dürfen nicht weitergegeben werden. Der Mod kann sie beim Spieler aus dem Spielordner lesen.",
                        "They belong to the rights holders and must not be passed on. The mod can read them from the player's game folder."
                    ),
                    ganz
                );
            if (aehnlich.Count > 0)
                B(
                    Stufe.Fehler,
                    "spieldatei",
                    T.X("Ganze Spieldateien mit deinen Änderungen darin", "Whole game files with your changes in them"),
                    T.X(
                        "Sie enthalten das Original. „Geänderte Dateien packen“ macht daraus einen kleinen Mod nur mit deinen Änderungen.",
                        "They contain the original. “Pack changed files” turns them into a small mod with only your changes."
                    ),
                    aehnlich
                );
        }

        static bool Gleich(string a, string b)
        {
            try
            {
                using (var x = new FileStream(a, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16))
                using (var y = new FileStream(b, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16))
                {
                    if (x.Length != y.Length)
                        return false;
                    var p = new byte[1 << 16];
                    var q = new byte[1 << 16];
                    int n;
                    while ((n = Voll(x, p)) > 0)
                    {
                        if (Voll(y, q) != n)
                            return false;
                        for (int i = 0; i < n; i++)
                            if (p[i] != q[i])
                                return false;
                    }
                    return true;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        static int Voll(Stream s, byte[] b)
        {
            int n = 0,
                k;
            while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0)
                n += k;
            return n;
        }

        static bool VomBaukasten(string datei) =>
            datei.EndsWith(".lua", StringComparison.OrdinalIgnoreCase)
            && Regex.IsMatch(
                Dateien.TextLesen(datei),
                "Mehrere Mods tragen dieselbe Datei|Mod-Baukasten der Ancaria-Werkstatt|mod builder of the Ancaria-Werkstatt"
            );

        static void Fremdes(ModPaket p, string spiel, Func<Stufe, string, string, string, IEnumerable<string>, Befund> B)
        {
            if (spiel == null)
                return;
            var hier = p
                .Drin.Select(x => new { x, L = new FileInfo(x.Value).Length })
                .Where(x => x.L > 300)
                .GroupBy(x => x.L)
                .ToDictionary(x => x.Key, x => x.Select(y => y.x).ToList());
            var gleich = new List<string>();
            foreach (var m in ModListe.VomSpiel(spiel))
            {
                if (m.Id == p.Mod.Id || Dateien.Gleich(m.Pfad, p.Ordner) || m.Autor.Length > 0 && m.Autor == p.Mod.Autor)
                    continue;
                foreach (var d in Dateien.Alle(m.Pfad))
                    if (hier.TryGetValue(new FileInfo(d.Value).Length, out var l))
                        foreach (var x in l)
                            if (Gleich(x.Value, d.Value) && !VomBaukasten(x.Value))
                                gleich.Add(x.Key + T.X("  aus ", "  from ") + m.Id + (m.Autor.Length > 0 ? " (" + m.Autor + ")" : ""));
            }
            if (gleich.Count > 0)
                B(
                    Stufe.Achtung,
                    "fremd",
                    T.X("Das steckt genauso in einem anderen Mod", "This is exactly the same in another mod"),
                    T.X(
                        "Hast du die Erlaubnis? Dann nenn den Autor in der Beschreibung. Sonst nimm es heraus.",
                        "Do you have permission? Then name the author in the description. Otherwise take it out."
                    ),
                    gleich.Distinct()
                );
        }

        static void Privates(ModPaket p, Func<Stufe, string, string, string, IEnumerable<string>, Befund> B)
        {
            var pfade = new List<string>();
            var geheim = new List<string>();
            var ich = new List<string>();
            var post = new List<string>();
            string Kurz(string s) => (s = s.Trim()).Length > 90 ? s.Substring(0, 90) + "…" : s;
            var namen = new[] { Environment.UserName, Environment.MachineName }
                .Where(n =>
                    n.Length >= 4 && !Allerwelt.Contains(n.ToLowerInvariant()) && !p.Mod.Autor.Equals(n, StringComparison.OrdinalIgnoreCase)
                )
                .Distinct()
                .ToList();
            var ichR =
                namen.Count == 0
                    ? null
                    : new Regex(@"(?<![\w])(" + string.Join("|", namen.Select(Regex.Escape)) + @")(?![\w])", RegexOptions.IgnoreCase);
            var pfadR = new Regex(
                @"(?<![A-Za-z%])[A-Za-z]:(\\{1,2}|/)(?!/)[\w .\-()]+(\\{1,2}|/)[^\s""'<>|]*|/(home|Users)/[\w.\-]+/",
                RegexOptions.CultureInvariant
            );
            var geheimR = new Regex(
                @"gh[pousr]_[A-Za-z0-9]{20,}|github_pat_\w{20,}|discord(app)?\.com/api/webhooks/|xox[abprs]-[\w-]{10,}|AKIA[0-9A-Z]{16}|-----BEGIN [A-Z ]*PRIVATE KEY"
            );
            var postR = new Regex(@"[\w.+\-]+@[\w\-]+(\.[\w\-]+)*\.[A-Za-z]{2,}");
            foreach (var x in p.Drin)
            {
                var i = new FileInfo(x.Value);
                if (i.Length > 32 << 20)
                    continue;
                byte[] d;
                try
                {
                    d = Dateien.Lesen(x.Value);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    continue;
                }
                if (!Texte.Contains(Path.GetExtension(x.Key)))
                {
                    var roh = Encoding.GetEncoding(28591).GetString(d).Replace("\0", "");
                    var m = Regex.Match(roh, @"[A-Za-z]:[\\/]{1,2}Users[\\/]{1,2}[^\\/\x00-\x1f""<>|]{1,40}[\\/]");
                    if (m.Success)
                        pfade.Add(x.Key + ": " + Kurz(m.Value));
                    continue;
                }
                int nr = 0;
                foreach (var z in Dateien.Klartext(d).Split('\n'))
                {
                    nr++;
                    if (z.Length > 20000)
                        continue;
                    var ort = x.Key + ":" + nr + "  ";
                    Match m;
                    if (geheimR.IsMatch(z))
                        geheim.Add(x.Key + ":" + nr);
                    if ((m = pfadR.Match(z)).Success)
                        pfade.Add(ort + Kurz(m.Value));
                    else if (ichR != null && (m = ichR.Match(z)).Success)
                        ich.Add(ort + Kurz(z));
                    if ((m = postR.Match(z)).Success)
                        post.Add(ort + m.Value);
                }
            }
            if (geheim.Count > 0)
                B(
                    Stufe.Fehler,
                    "geheim",
                    T.X("Hier steht ein geheimer Zugangsschlüssel", "There is a secret access key in here"),
                    T.X(
                        "Lösch ihn aus der Datei und mach ihn dort ungültig, wo du ihn bekommen hast.",
                        "Delete it from the file and revoke it where you got it."
                    ),
                    geheim
                );
            if (pfade.Count > 0)
                B(
                    Stufe.Achtung,
                    "pfade",
                    T.X("Pfade von deinem PC", "Paths from your PC"),
                    T.X(
                        "Bei anderen gibt es sie nicht, und oft steht dein Name darin.",
                        "They do not exist for others, and they often contain your name."
                    ),
                    pfade
                );
            if (ich.Count > 0)
                B(
                    Stufe.Achtung,
                    "name",
                    T.X("Dein Windows- oder PC-Name steht im Text", "Your Windows or PC name is in the text"),
                    T.X("Wenn das keine Absicht ist, nimm ihn heraus.", "If this is not on purpose, remove it."),
                    ich
                );
            if (post.Count > 0)
                B(
                    Stufe.Achtung,
                    "post",
                    T.X("Eine E-Mail-Adresse steht im Text", "There is an e-mail address in the text"),
                    T.X("Im Netz bleibt sie für immer lesbar.", "On the internet it stays readable forever."),
                    post
                );
            if (geheim.Count + pfade.Count + ich.Count + post.Count == 0)
                B(
                    Stufe.Gut,
                    "privat",
                    T.X("Keine privaten Pfade, Namen oder Schlüssel gefunden", "No private paths, names or keys found"),
                    null,
                    null
                );
        }

        static bool Utf8(string pfad)
        {
            try
            {
                var t = new UTF8Encoding(false, true).GetString(Dateien.Lesen(pfad));
                return !t.Contains("Ã¤") && !t.Contains("Ã¼") && !t.Contains("Ã¶") && !t.Contains("\uFFFD");
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return true;
            }
        }

        static void Gelaufen(ModPaket p, string spiel, Func<Stufe, string, string, string, IEnumerable<string>, Befund> B)
        {
            foreach (var n in new[] { "SacredGear.log", "SacredGear.prev.log", "SacredGear.prev2.log" })
            {
                var pfad = Path.Combine(spiel, n);
                if (!File.Exists(pfad))
                    continue;
                var da = ModListe.VomSpiel(spiel).FirstOrDefault(m => m.Id == p.Mod.Id);
                var l = new ModLog(pfad, p.Mod.Id, da?.Ordner ?? p.Mod.Id).Neues();
                int i = l.FindLastIndex(e => e.Art == LogArt.Geladen && e.Version == p.Mod.Version);
                if (i < 0)
                    continue;
                var fehler = l.Skip(i).Where(e => e.Art == LogArt.Fehler).ToList();
                var wann = Dateien.Wann(File.GetLastWriteTime(pfad));
                if (fehler.Count > 0)
                    B(
                        Stufe.Achtung,
                        "spiel",
                        T.X("Diese Version hat im Spiel Fehler gemeldet", "This version reported errors in the game") + " (" + wann + ")",
                        T.X("Die Live-Werkstatt zeigt sie dir mit Erklärung.", "The live workshop shows them with an explanation."),
                        fehler
                            .Select(e => e.Datei != null ? e.Datei + ":" + e.Zeile + "  " + ModLog.Kern(e.Text) : e.Text)
                            .Distinct()
                            .Take(4)
                    );
                else
                    B(
                        Stufe.Gut,
                        "spiel",
                        T.X("Diese Version lief im Spiel ohne Fehlermeldung", "This version ran in the game without errors")
                            + " ("
                            + wann
                            + ")",
                        null,
                        null
                    );
                return;
            }
            B(
                Stufe.Achtung,
                "spiel",
                T.X("Diese Version lief hier noch nicht im Spiel", "This version has not run in the game here yet"),
                T.X(
                    "Probier sie einmal aus, bevor andere sie bekommen. Ob die Skripte laufen, zeigt nur das Spiel.",
                    "Try it once before others get it. Only the game shows whether the scripts work."
                ),
                null
            );
        }

        public static void VersionSetzen(string ordner, string neu)
        {
            var pfad = Path.Combine(ordner, "mod.lua");
            var d = Dateien.Lesen(pfad);
            var alt = ModListe.Einer(ordner).Version;
            bool bom = d.Length > 2 && d[0] == 0xEF;
            if (!Utf8(pfad))
                throw new HinweisFehler(
                    T.X(
                        "mod.lua ist nicht als UTF-8 gespeichert. Ändere die Version bitte im Editor.",
                        "mod.lua is not saved as UTF-8. Please change the version in your editor."
                    )
                );
            var q = Dateien.Klartext(d);
            var r = new Regex(@"(?<=^|[\s,{])(version\s*=\s*)(['""])" + Regex.Escape(alt) + @"\2");
            var t = r.Matches(q);
            if (t.Count != 1 || !Regex.IsMatch(neu, @"\A[\w.\-+]+\z"))
                throw new HinweisFehler(
                    T.X(
                        "Die Version ließ sich nicht eintragen. Ändere sie in mod.lua von Hand.",
                        "The version could not be set. Change it by hand in mod.lua."
                    )
                );
            q = r.Replace(q, x => x.Groups[1].Value + x.Groups[2].Value + neu + x.Groups[2].Value);
            if (LuaTafel.Lesen(q).Text("version") != neu)
                throw new HinweisFehler(
                    T.X(
                        "Die Version ließ sich nicht eintragen. Ändere sie in mod.lua von Hand.",
                        "The version could not be set. Change it by hand in mod.lua."
                    )
                );
            Dateien.Schreiben(pfad, new UTF8Encoding(bom).GetPreamble().Concat(new UTF8Encoding(false).GetBytes(q)).ToArray());
        }
    }
}
