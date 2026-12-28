using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Spielstand
{
    static class Zeile
    {
        public static string Nach(string[] a, string n)
        {
            int i = Array.IndexOf(a, n);
            if (i < 0)
                return null;
            if (i + 1 >= a.Length || a[i + 1].StartsWith("--"))
                throw new LeseFehler(T.X("Nach ", "Missing value after ") + n + T.X(" fehlt eine Angabe.", "."));
            return a[i + 1];
        }

        public static bool Hat(string[] a, string n) => Array.IndexOf(a, n) >= 0;

        public static void Pruefen(string[] a, string[] mitWert, string[] ohne)
        {
            for (int i = 0; i < a.Length; i++)
            {
                if (mitWert.Contains(a[i]))
                {
                    i++;
                    continue;
                }
                if (!ohne.Contains(a[i]))
                    throw new LeseFehler(T.X("Das kenne ich nicht: ", "Unknown option: ") + a[i]);
            }
        }

        public static string Spielordner(string[] a)
        {
            var s = Nach(a, "--spiel");
            if (s != null)
            {
                if (!Directory.Exists(s))
                    throw new LeseFehler(T.X("Den Ordner gibt es nicht: ", "The folder does not exist: ") + s);
                if (!File.Exists(Path.Combine(s, "PAK", "Weapon.pak")))
                    throw new LeseFehler(T.X("In diesem Ordner liegt kein Sacred Gold: ", "There is no Sacred Gold in this folder: ") + s);
                return s;
            }
            foreach (
                var o in new[]
                {
                    Environment.GetEnvironmentVariable("ANCARIA_SPIEL"),
                    Directory.GetCurrentDirectory(),
                    AppDomain.CurrentDomain.BaseDirectory,
                }
            )
                for (var d = string.IsNullOrEmpty(o) ? null : new DirectoryInfo(o); d != null; d = d.Parent)
                    if (File.Exists(Path.Combine(d.FullName, "PAK", "Weapon.pak")))
                        return d.FullName;
            throw new LeseFehler(
                T.X(
                    "Ich finde das Spiel nicht. Gib den Ordner an: --spiel \"C:\\Spiele\\Sacred Gold\"",
                    "I cannot find the game. Name its folder: --spiel \"C:\\Games\\Sacred Gold\""
                )
            );
        }

        public static void Sprache(string[] a)
        {
            var s = Nach(a, "--sprache");
            if (s == null)
                return;
            if (s != "de" && s != "en")
                throw new LeseFehler(T.X("--sprache kennt nur de und en.", "--sprache only knows de and en."));
            T.Deutsch = s == "de";
        }

        public static string Json(object o) => new JavaScriptSerializer { MaxJsonLength = 64 << 20 }.Serialize(o);
    }

    public sealed class QuestsBefehl : IBefehl
    {
        public string Name => "quests";
        public string Hilfe =>
            T.X(
                "Quests eines Spielstands. --spiel ORDNER --stand N --lage laeuft|erledigt|gescheitert|wartet|fern|zufall|alle --suche TEXT --nr N --sprache de|en --json",
                "Quests of a save. --spiel FOLDER --stand N --lage laeuft|erledigt|gescheitert|wartet|fern|zufall|alle --suche TEXT --nr N --sprache de|en --json"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            Zeile.Sprache(a);
            Zeile.Pruefen(a, new[] { "--spiel", "--stand", "--lage", "--suche", "--nr", "--sprache" }, new[] { "--json" });
            var ordner = Zeile.Spielordner(a);
            var staende = Stand.Alle(ordner, false);
            var wahl = Zeile.Nach(a, "--stand");
            bool json = Zeile.Hat(a, "--json");
            if (wahl == null)
            {
                if (new[] { "--lage", "--suche", "--nr" }.Any(n => Zeile.Hat(a, n)))
                    throw new LeseFehler(
                        T.X("Dafür fehlt der Spielstand, zum Beispiel: --stand 1", "Which save? Add for example: --stand 1")
                    );
                if (json)
                {
                    aus.WriteLine(Zeile.Json(staende.Select(Kurz)));
                    return 0;
                }
                if (staende.Count == 0)
                {
                    aus.WriteLine(T.X("In diesem Ordner gibt es noch keine Spielstände.", "There are no saves in this folder yet."));
                    return 0;
                }
                foreach (var s in staende)
                    aus.WriteLine(
                        s.Titel.PadRight(20)
                            + (
                                s.Fehler
                                ?? $"{s.Held.Name}, {s.Held.Klassenname}, {T.X("Stufe", "level")} {s.Held.Stufe}, {s.Zeit:dd.MM.yyyy HH:mm}"
                                    + (s.EigenerName.Length > 0 ? " \"" + s.EigenerName + "\"" : "")
                                    + (s.Warnung != null ? "\n  ! " + s.Warnung : "")
                            )
                    );
                aus.WriteLine(T.X("Einen Stand ansehen: ancaria quests --stand N", "Show one save: ancaria quests --stand N"));
                return 0;
            }
            if (!int.TryParse(wahl, out var nr))
                throw new LeseFehler(T.X("Nach --stand gehört eine Zahl.", "--stand needs a number."));
            var st = staende.FirstOrDefault(s => s.Nummer == nr)
                ?? throw new LeseFehler(T.X("Diesen Spielstand gibt es nicht: ", "There is no such save: ") + nr);
            if (st.Fehler != null)
                throw new LeseFehler(st.Datei + ": " + st.Fehler);
            var b = st.QuestsLesen(new Spieltexte(ordner));
            IEnumerable<Quest> l = b.Quests;
            var lage = Zeile.Nach(a, "--lage");
            var suche = Zeile.Nach(a, "--suche");
            var einzeln = Zeile.Nach(a, "--nr");
            if (einzeln != null)
            {
                if (!int.TryParse(einzeln, out var qn))
                    throw new LeseFehler(T.X("Nach --nr gehört eine Zahl.", "--nr needs a number."));
                l = l.Where(q => q.Nummer == qn);
            }
            else if (lage != null && lage != "alle")
            {
                var erlaubt = lage.Split(',')
                    .Select(n =>
                        Enum.TryParse<Lage>(n, true, out var w) && Enum.IsDefined(typeof(Lage), w) && !char.IsDigit(n.Trim()[0])
                            ? w
                            : throw new LeseFehler(T.X("Diese Lage kenne ich nicht: ", "Unknown state: ") + n)
                    )
                    .ToList();
                l = l.Where(q => erlaubt.Contains(q.Lage));
            }
            else if (lage == null && suche == null && !json)
                l = l.Where(q => q.ImBuch || q.Lage == Lage.Laeuft);
            if (suche != null)
                l = l.Where(q => Passt(q, suche));
            var liste = l.ToList();
            if (json)
            {
                aus.WriteLine(
                    Zeile.Json(
                        new
                        {
                            stand = Kurz(st),
                            quests = liste.Select(q => new
                            {
                                nr = q.Nummer,
                                lage = q.Lage.ToString().ToLowerInvariant(),
                                zustand = q.Bits,
                                titel = q.Titel,
                                ziel = q.Ziel,
                                haupt = q.Haupt,
                                verfolgt = q.Verfolgt,
                                x = q.KarteX,
                                y = q.KarteY,
                                buch = q.Buch,
                                problem = q.Problem?.Id,
                                befund = q.Befund,
                            }),
                        }
                    )
                );
                return 0;
            }
            aus.WriteLine($"{st.Titel}: {st.Held.Name}, {st.Held.Klassenname}, {T.X("Stufe", "level")} {st.Held.Stufe}");
            if (st.Warnung != null)
                aus.WriteLine("! " + st.Warnung);
            foreach (var g in liste.GroupBy(q => q.Lage))
            {
                aus.WriteLine();
                aus.WriteLine(Quest.Text(g.Key).ToUpper() + " (" + g.Count() + ")");
                foreach (var q in g)
                {
                    aus.WriteLine("  " + q.Titel + "  [" + q.Nummer + "]");
                    if (q.Ziel.Length > 0)
                        aus.WriteLine("      " + q.Ziel.Replace("\n", " "));
                    if (q.Problem != null && (Problem.Wichtig(q) || einzeln != null))
                    {
                        aus.WriteLine("      ! " + q.Problem.Titel + ": " + (q.Befund ?? q.Problem.Rat));
                        aus.WriteLine("        " + q.Problem.Bugfixtext + ". " + q.Problem.Fixtext);
                    }
                    if (einzeln != null)
                        foreach (var z in q.Buch)
                            aus.WriteLine("      - " + z.Replace("\n", " "));
                    if (einzeln != null && q.Problem?.Id == "elemente")
                        foreach (var z in q.Weitere)
                            aus.WriteLine("      . " + z.Replace("\n", " "));
                }
            }
            if (liste.Count == 0)
                aus.WriteLine(T.X("Nichts gefunden.", "Nothing found."));
            return 0;
        }

        public static bool Passt(Quest q, string suche)
        {
            var t = q.Titel + "\n" + q.Ziel + "\n" + string.Join("\n", q.Buch) + "\n" + q.InternerName;
            return suche
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .All(w => w == q.Nummer.ToString() || t.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0);
        }

        static object Kurz(Stand s) =>
            new
            {
                datei = s.Datei,
                nummer = s.Nummer,
                name = s.EigenerName,
                held = s.Held.Name,
                klasse = s.Held.Klassenname,
                stufe = s.Held.Stufe,
                zeit = s.Zeit.ToString("yyyy-MM-dd HH:mm:ss"),
                netz = s.Netz,
                fehler = s.Fehler,
                warnung = s.Warnung,
            };
    }

    public sealed class SchaetzeBefehl : IBefehl
    {
        public string Name => "schaetze";
        public string Hilfe =>
            T.X(
                "Gegenstände aller Helden und Truhen. --spiel ORDNER --suche TEXT --held NAME --sets --doppelt --alle-staende --boden --sprache de|en --json",
                "Items of all heroes and chests. --spiel FOLDER --suche TEXT --held NAME --sets --doppelt --alle-staende --boden --sprache de|en --json"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            Zeile.Sprache(a);
            Zeile.Pruefen(
                a,
                new[] { "--spiel", "--suche", "--held", "--sprache" },
                new[] { "--sets", "--doppelt", "--alle-staende", "--boden", "--json" }
            );
            var suche = Zeile.Nach(a, "--suche");
            var held = Zeile.Nach(a, "--held");
            var s = Schatzkammer.Lesen(Zeile.Spielordner(a), Zeile.Hat(a, "--boden"));
            IEnumerable<Fund> l = s.Funde;
            if (!Zeile.Hat(a, "--alle-staende"))
                l = l.Where(s.Aktuell);
            if (held != null)
                l = l.Where(f => f.Held.IndexOf(held, StringComparison.CurrentCultureIgnoreCase) >= 0);
            var basis = l.ToList();
            var liste = basis.Where(f => Schatzkammer.Passt(f, suche)).ToList();
            if (Zeile.Hat(a, "--doppelt"))
            {
                var mehrfach = new HashSet<Fund>(Schatzkammer.Doppelte(liste).SelectMany(g => g));
                liste = liste.Where(mehrfach.Contains).ToList();
            }
            if (Zeile.Hat(a, "--json") && Zeile.Hat(a, "--sets"))
            {
                aus.WriteLine(
                    Zeile.Json(
                        new
                        {
                            fehler = s.Fehler,
                            sets = s.Setliste(basis)
                                .Where(e => Schatzkammer.Passt(e, suche))
                                .Select(e => new
                                {
                                    nr = e.Set.Nr,
                                    name = e.Set.Name,
                                    klassen = e.Klassen,
                                    vorhanden = e.Vorhanden,
                                    alle = e.Alle,
                                    teile = e.Teile.Select(t => new
                                    {
                                        typ = t.Key.Typ,
                                        name = t.Key.Name,
                                        wo = t.Value.Select(Wo),
                                    }),
                                }),
                        }
                    )
                );
                return 0;
            }
            if (Zeile.Hat(a, "--json"))
            {
                aus.WriteLine(
                    Zeile.Json(
                        new
                        {
                            fehler = s.Fehler,
                            gegenstaende = liste.Select(f => new
                            {
                                typ = f.G.Typ,
                                nummer = f.G.Nummer,
                                name = f.G.Name,
                                set = f.G.Setname,
                                art = f.G.ArtText,
                                guete = f.G.Guete.ToString().ToLowerInvariant(),
                                seltenheit = f.G.Seltenheit,
                                stufe = f.G.Stufe,
                                abstufe = f.G.Mindeststufe,
                                klassen = f.G.Klassentext,
                                fassungen = f.G.Fassungen,
                                gefuellt = f.G.Gefuellt,
                                held = f.Held,
                                wo = f.Ort.ToString().ToLowerInvariant(),
                                platz = f.Platz,
                                spalte = f.Spalte,
                                zeile = f.Zeile,
                                datei = f.Stand?.Datei ?? "stash.json",
                            }),
                        }
                    )
                );
                return 0;
            }
            if (Zeile.Hat(a, "--sets"))
            {
                var sets = s.Setliste(basis).Where(e => Schatzkammer.Passt(e, suche)).ToList();
                foreach (var e in sets)
                {
                    aus.WriteLine($"{e.Set.Name} ({e.Klassen}): {e.Vorhanden}/{e.Alle}");
                    foreach (var t in e.Teile)
                        aus.WriteLine(
                            "  "
                                + (t.Value.Count > 0 ? "+ " : "- ")
                                + t.Key.Name
                                + (t.Value.Count > 0 ? "  (" + string.Join("; ", t.Value.Select(Wo)) + ")" : T.X("  fehlt", "  missing"))
                        );
                }
                aus.WriteLine(
                    T.X(
                        $"{sets.Count} angefangene Sets, davon {sets.Count(e => e.Vollstaendig)} vollständig.",
                        $"{sets.Count} sets started, {sets.Count(e => e.Vollstaendig)} of them complete."
                    )
                );
            }
            else if (Zeile.Hat(a, "--doppelt"))
            {
                var d = Schatzkammer.Doppelte(liste);
                foreach (var g in d)
                {
                    aus.WriteLine(g[0].G.Name + "  x" + g.Count);
                    foreach (var f in g)
                        aus.WriteLine("  " + Wo(f));
                }
                aus.WriteLine(
                    T.X(
                        $"{d.Count} Set-Teile und Einzelstücke mehrfach vorhanden.",
                        $"{d.Count} set pieces and uniques owned more than once."
                    )
                );
            }
            else
            {
                foreach (
                    var g in liste
                        .GroupBy(f => f.G.Gruppe == Gruppe.Sonstiges ? f.G.Name + "|" + Wo(f) : (object)f)
                        .Select(g => g.ToList())
                        .OrderBy(g => g[0].G.Gruppe)
                        .ThenByDescending(g => g[0].G.Guete)
                        .ThenBy(g => g[0].G.Name, StringComparer.CurrentCultureIgnoreCase)
                )
                {
                    var f = g[0];
                    aus.WriteLine(
                        (g.Count > 1 ? g.Count + " x " : "")
                            + f.G.Name
                            + "  ["
                            + (
                                f.G.Gruppe == Gruppe.Sonstiges
                                    ? f.G.ArtText
                                    : $"{f.G.Gueteltext}, {f.G.ArtText}, {T.X("ab Stufe", "from level")} {Math.Max(1, f.G.Mindeststufe)}"
                            )
                            + "]  "
                            + Wo(f)
                    );
                }
                aus.WriteLine(
                    T.X(
                        $"{liste.Count} Gegenstände, {s.Staende.Count} Dateien gelesen.",
                        $"{liste.Count} items, {s.Staende.Count} files read."
                    )
                );
            }
            foreach (var f in s.Fehler)
                aus.WriteLine("! " + f);
            return 0;
        }

        static string Wo(Fund f) => (f.Held.Length > 0 ? f.Held + ", " : "") + f.Ortstext + (f.Stand != null ? " (" + f.Quelle + ")" : "");
    }
}
