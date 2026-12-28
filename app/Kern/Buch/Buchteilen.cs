using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Baukasten;
using Ancaria.Kern.Startzentrale;
using Bkspiel = Ancaria.Kern.Baukasten.Spiel;
using Ort = Ancaria.Kern.Baukasten.Ort;
using Spiel = Ancaria.Kern.Startzentrale.Spiel;
using Spieldaten = Ancaria.Kern.Baukasten.Spieldaten;
using Zeile = System.Collections.Generic.Dictionary<string, string>;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        const int Nachrichtmax = 1900;
        const string Endung = ".ancaria";
        string codetext;
        string codenr;

        Teilstueck codegast;

        static string Wasist(Vorlage v, Werte w)
        {
            switch (v.Id)
            {
                case "haendler":
                    return w["art"] == "schmied" ? T.X("ein Schmied", "a blacksmith")
                        : w["art"] == "kampfkunst" ? T.X("ein Kombomeister", "a Combo Master")
                        : T.X("ein Händler", "a merchant");
                case "gespraech":
                    return T.X("eine Person zum Reden", "a person to talk to");
                case "boss":
                    return T.X("ein Boss", "a boss");
                case "quest":
                    return T.X("eine Quest", "a quest");
                case "gegenstand":
                    return w.An("set") ? T.X("ein eigenes Set", "a new set")
                        : w.Liste("teile").Count > 1 ? T.X("eigene Gegenstände", "new items")
                        : T.X("ein eigener Gegenstand", "a new item");
                case "beute":
                    return T.X("andere Beute", "different loot");
                case "gegnerwerte":
                    return T.X("andere Gegnerwerte", "different enemy values");
                case "text":
                    return T.X("andere Texte im Spiel", "different texts in the game");
                case "fenster":
                    return T.X("ein Fenster mit Knöpfen", "a window with buttons");
                case "reisepunkt":
                    return T.X("Reiseziele", "travel destinations");
                default:
                    return T.X("Figuren für die Welt", "figures for the world");
            }
        }

        static string Schlicht(string s) => Regex.Replace(Regex.Replace(s ?? "", @"[*_~|`<>@#\[\]()\\]|://", " "), @"\s+", " ").Trim();

        static string Nachricht2(Teilstueck s, string code) =>
            T.X("„", "“")
            + Schlicht(Bauer.Modname(s.V, s.W))
            + T.X("“, ", "”, ")
            + Wasist(s.V, s.W)
            + T.X(" für Sacred Gold", " for Sacred Gold")
            + (s.Von == "" ? "" : T.X(", gebaut von ", ", built by ") + Schlicht(s.Von))
            + (s.Ideen.Count == 0 ? "" : ", " + Herkunft.Ideenzeile(s.Ideen.Select(Schlicht).ToList(), T.Deutsch))
            + ".\n"
            + T.X(
                "Zum Spielen brauchst du das Programm Ancaria. Kopier diese ganze Nachricht und klick dort unter „Mods holen“ auf „Code einfügen“.",
                "To play it you need the program Ancaria. Copy this whole message and click “Paste code” under “Get mods” there."
            )
            + "\n\n"
            + code;

        static string Meinname() => Gemerkt.Lesen().Wort("teilname", null);

        static void Meinname(string n)
        {
            var g = Gemerkt.Lesen();
            g.Programm["teilname"] = Teilcode.Name(n);
            g.Schreiben();
        }

        Teilstueck Verschickbar(string b, Spieldaten s)
        {
            var p = Bauer.Lies(b) ?? throw new HinweisFehler("?");
            if (!Teilcode.Verschickbar(p.Vorlage))
                throw new HinweisFehler(
                    T.X(
                        "In diesem Mod steckt eigener Code. Den gibt es nur als Datei.",
                        "This mod contains code of its own. It can only be sent as a file."
                    )
                );
            if (Bauer.VonHandGeaendert(p))
                throw new HinweisFehler(
                    T.X(
                        "Du hast an den Dateien dieses Mods selbst etwas geändert. Darum gibt es ihn nur als Datei.",
                        "You changed files of this mod yourself. That is why it can only be sent as a file."
                    )
                );
            var t = Herkunft.Stueck(p, Bauer.Ziel, Spieldaten.IstSpielordner(Spielordner) ? Path.Combine(Spielordner, "mods") : null);
            t.Ordner = b;
            foreach (var x in t.Dabei)
            {
                var q = Bauer.Lies(x.Ordner);
                if (q == null || Bauer.VonHandGeaendert(q))
                    throw new HinweisFehler(
                        T.X(
                            "Ein Gegenstand darin wurde von Hand geändert. Darum gibt es diesen Mod nur als Datei.",
                            "An item in it was changed by hand. That is why this mod can only be sent as a file."
                        )
                    );
            }
            var h = Bauer.Pruefe(t.V, t.W, s);
            if (h.Count > 0)
                throw new HinweisFehler(T.X("Es fehlt noch etwas: ", "Something is still missing: ") + h[0].Text);
            return t;
        }

        object Codeschau(Dictionary<string, object> d)
        {
            var b = Bauordner(d) ?? throw new HinweisFehler("?");
            var s = Baudaten();
            if (s == null)
                return T1(
                    "geht",
                    false,
                    "warum",
                    T.X("Zum Verschicken als Text brauche ich deinen Spielordner.", "Sending it as text needs your game folder.")
                );
            try
            {
                var t = Verschickbar(b, s);
                bool fremd = Herkunft.Fremd(t.W),
                    anders = Herkunft.Geaendert(t, s);
                string von = Teilcode.Name(fremd ? t.W[Herkunft.Von] : t.W["autor"]);
                var ideen = t.Ideen;
                var ich = Meinname() ?? "";
                foreach (var x in t.Dabei.Concat(new[] { t }))
                    Herkunft.Vorbereiten(x, ich, s);
                int n = Nachricht2(t, Teilcode.Packen(t, s)).Length;
                return T1(
                    "geht",
                    true,
                    "laenge",
                    n,
                    "passt",
                    n <= Nachrichtmax,
                    "fremd",
                    fremd,
                    "anders",
                    anders,
                    "ich",
                    ich,
                    "von",
                    von,
                    "ideen",
                    Herkunft.Reihe(ideen, T.Deutsch),
                    "dabei",
                    t.Dabei.Select(x => Bauer.Modname(x.V, x.W)).ToArray()
                );
            }
            catch (HinweisFehler e)
            {
                return T1("geht", false, "warum", e.Message);
            }
        }

        static string Namefragen(Arbeitsgang g)
        {
            var satz = T.X(
                "Der Name steht bei deinen Mods, wenn du sie verschickst. Du kannst das Feld auch leer lassen.",
                "The name is shown with your mods when you send them. You may also leave the field empty."
            );
            while (true)
            {
                var n = g.Eingabe(T.X("Von wem ist der Mod?", "Who made the mod?"), satz, "", T.X("Weiter", "Continue"), true);
                if (n == null)
                    return null;
                if (!Teilcode.Vergeben(n))
                {
                    Meinname(n);
                    return Teilcode.Name(n);
                }
                satz = Namevergeben;
            }
        }

        static string Namevergeben =>
            T.X(
                "Diesen Namen kannst du nicht nehmen, weil andere dich sonst für jemand anderen halten. Nimm einen anderen.",
                "You cannot use this name, because others would take you for someone else. Pick another one."
            );

        bool Vorzip(Arbeitsgang g, string b)
        {
            var p = Bauer.Lies(b);
            var s = Baudaten();
            if (p == null || s == null || !Herkunft.Fremd(p.Werte) || Bauer.VonHandGeaendert(p))
                return true;
            Teilstueck t;
            try
            {
                t = Verschickbar(b, s);
                if (!Herkunft.Geaendert(t, s))
                    return true;
            }
            catch (HinweisFehler)
            {
                return true;
            }
            var ich = Meinname() ?? Namefragen(g);
            if (ich == null)
                return false;
            if (Herkunft.Vorbereiten(t, ich, s))
                Neuschreiben(t, s);
            return true;
        }

        object Codemachen(Arbeitsgang g, Dictionary<string, object> d)
        {
            var b = Bauordner(d) ?? throw new HinweisFehler("?");
            var s = Baudaten()
                ?? throw new HinweisFehler(
                    T.X("Zum Verschicken als Text brauche ich deinen Spielordner.", "Sending it as text needs your game folder.")
                );
            var t = Verschickbar(b, s);
            string ich = Meinname();
            if (ich == null && new[] { t }.Concat(t.Dabei).Any(x => Herkunft.BrauchtNamen(x, s)))
            {
                ich = Namefragen(g);
                if (ich == null)
                    return null;
            }
            else if (ich == null && !Herkunft.Fremd(t.W))
                Meinname(ich = t.W["autor"]);
            foreach (var x in t.Dabei.Concat(new[] { t }))
                if (Herkunft.Vorbereiten(x, ich ?? "", s))
                    Neuschreiben(x, s);
            var code = Nachricht2(t, Teilcode.Packen(t, s));
            bool passt = code.Length <= Nachrichtmax;
            string datei = null;
            if (B(d, "datei") || !passt)
            {
                var z = Path.Combine(Path.GetDirectoryName(Bauer.Ziel.TrimEnd('\\')), T.X("Verschicken", "To send"));
                Directory.CreateDirectory(z);
                datei = Path.Combine(z, Path.GetFileName(b) + Endung);
                Dateien.Schreiben(datei, new UTF8Encoding(false).GetBytes(code.Replace("\n", "\r\n") + "\r\n"));
                Oeffnen(z);
            }
            else if (!AblageSetzen(code))
                throw new HinweisFehler(
                    T.X("Die Zwischenablage ist gerade belegt. Versuch es noch einmal.", "The clipboard is busy. Try again.")
                );
            return T1("laenge", code.Length, "datei", datei == null ? null : Path.GetFileName(datei), "werte", Werte1(t.W));
        }

        void Neuschreiben(Teilstueck t, Spieldaten s)
        {
            string id = Path.GetFileName(t.Ordner.TrimEnd('\\')),
                im = Spieldaten.IstSpielordner(Spielordner) ? Path.Combine(Spielordner, "mods", id) : null;
            bool eigen = string.Equals(
                    Path.GetDirectoryName(t.Ordner.TrimEnd('\\')),
                    Bauer.Ziel.TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase
                ),
                gleich = im != null && eigen && Directory.Exists(im) && Imspielgleich(t.Ordner, im) && !Spiel.Laeuft(Spielordner);
            Bauweg(() =>
            {
                var o = Bauer.Schreibe(
                    Path.GetDirectoryName(t.Ordner.TrimEnd('\\')),
                    t.V,
                    t.W,
                    Bauer.Erzeuge(t.V, t.W, s, t.Deutsch, id),
                    t.Deutsch
                );
                if (gleich)
                    Bkspiel.Kopiere(o, Spielordner);
            });
        }

        object Codelesen(Dictionary<string, object> d)
        {
            var text = S(d, "text");
            if (B(d, "waehlen") || S(d, "pfad") != null)
            {
                var p = S(d, "pfad")
                    ?? DateiFragen(
                        T.X("Datei mit einem Mod auswählen", "Select a file with a mod"),
                        T.X("Mods aus dem Baukasten", "Mods from the builder") + "|*" + Endung + ";*.txt",
                        null
                    );
                if (p == null)
                    return null;
                var f = new FileInfo(p);
                if (
                    !f.Exists
                    || !f.Extension.Equals(Endung, StringComparison.OrdinalIgnoreCase)
                        && !f.Extension.Equals(".txt", StringComparison.OrdinalIgnoreCase)
                )
                    throw new HinweisFehler(
                        T.X("Das ist keine Datei mit einem Mod aus dem Baukasten.", "This is not a file with a mod from the builder.")
                    );
                if (f.Length > 4 * Teilcode.HoechstensCode)
                    throw new HinweisFehler(
                        T.X(
                            "Diese Datei ist zu groß für einen Mod aus dem Baukasten.",
                            "This file is too large for a mod from the builder."
                        )
                    );
                try
                {
                    text = Dateien.TextLesen(p);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    throw new HinweisFehler(T.X("Die Datei ließ sich nicht lesen: ", "The file could not be read: ") + e.Message, e);
                }
            }
            text = text ?? "";
            if (text.Trim() == "")
                throw new HinweisFehler(
                    T.X(
                        "Die Zwischenablage ist leer. Kopier zuerst die Nachricht mit dem Code.",
                        "The clipboard is empty. Copy the message with the code first."
                    )
                );
            if (text.Length > 4 * Teilcode.HoechstensCode)
                throw new HinweisFehler(T.X("Das ist zu viel Text für einen Code.", "This is too much text for a code."));
            if (!Teilcode.SiehtSoAus(text))
            {
                if (Paketcode.SiehtSoAus(text))
                    return T1("art", "mods", "text", text.Trim());
                if (Ancaria.Kern.Netz.Code.Finden(text, out var c) == Ancaria.Kern.Netz.Code.Ergebnis.Gut)
                    return T1("art", c.Antwort ? "antwort" : "einladung", "text", text.Trim());
                var l = Regex.Match(text, @"https://\S+");
                if (l.Success && text.Trim().Length < 400)
                    return T1("art", "link", "text", l.Value);
            }
            var s = Baudaten()
                ?? throw new HinweisFehler(
                    T.X(
                        "Wähle zuerst deinen Spielordner. Dann kann ich prüfen, ob der Mod zu deinem Spiel passt.",
                        "Choose your game folder first. Then I can check whether the mod fits your game."
                    )
                );
            var t = Teilcode.Auspacken(text, s);
            codetext = text;
            codenr = Guid.NewGuid().ToString("N");
            try
            {
                codegast = t;
                return Codevorschau(t, s);
            }
            finally
            {
                codegast = null;
            }
        }

        object Codeablage()
        {
            var t = AblageLesen() ?? "";
            return t.Length < 4 * Teilcode.HoechstensCode
                && (
                    Teilcode.SiehtSoAus(t)
                    || Paketcode.SiehtSoAus(t)
                    || Ancaria.Kern.Netz.Code.Finden(t, out _) == Ancaria.Kern.Netz.Code.Ergebnis.Gut
                );
        }

        Teilstueck Codestand(Dictionary<string, object> d, Spieldaten s)
        {
            if (codetext == null || S(d, "nr") != codenr)
                throw new HinweisFehler(T.X("Füg den Code bitte noch einmal ein.", "Please paste the code again."));
            return Teilcode.Auspacken(codetext, s);
        }

        static string Kurz1(string s, int n)
        {
            s = Regex.Replace(s ?? "", @"\s+", " ").Trim();
            if (s.Length <= n)
                return s;
            int i = s.LastIndexOf(' ', n);
            return s.Substring(0, i > n / 2 ? i : n).TrimEnd(',', ';', ':', '.', ' ') + " …";
        }

        object Codevorschau(Teilstueck t, Spieldaten s)
        {
            var w = t.W;
            var v = t.V;
            string G(Zeile z, string f) => z.TryGetValue(f, out var x) ? (x ?? "").Trim() : "";
            string Ding(string id) => int.TryParse(id, out int i) && i > 0 ? s.Gegenstand(i)?.Name : null;
            string Kreatur(string id) => int.TryParse(id, out int i) && i > 0 ? s.Kreatur(i)?.Name : null;
            double N(string x) =>
                double.TryParse(x, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n)
                    ? n
                    : 0;
            var marken = new List<object>();
            void Marke(string ort, string n, string kr = null)
            {
                if (Ort.Lies(ort) is Ort o)
                    marken.Add(T1("ort", o.ToString(), "n", n, "k", kr, "wo", Ortsname(o)));
            }
            var tut = Tut(v, w, s).ToList();
            var gibt = new List<string>();
            void Gold(double n)
            {
                if (n > 0)
                    gibt.Add(Zahl1(n) + T.X(" Gold", " gold"));
            }
            switch (v.Id)
            {
                case "haendler":
                case "gespraech":
                case "boss":
                    Marke(w["ort"], w["name"], v.Id == "boss" ? w["kreatur"] : w["aussehen"]);
                    if (v.Id == "gespraech" && w["begruessung"].Trim() != "")
                        tut.Insert(1, T.X("„", "“") + Kurz1(w["begruessung"], 130) + T.X("“", "”"));
                    if (v.Id != "haendler")
                    {
                        Gold(N(w["gold"]));
                        if (Ding(w["ding"]) is string b1)
                            gibt.Add(b1);
                    }
                    break;
                case "reisepunkt":
                    foreach (var z in w.Liste("orte"))
                        Marke(G(z, "ort"), G(z, "name"));
                    tut.Insert(
                        1,
                        T.X("Ziele: ", "Destinations: ") + Reihe(w.Liste("orte").Select(z => G(z, "name")).Where(x => x != "")) + "."
                    );
                    break;
                case "fenster":
                    tut.Insert(
                        1,
                        T.X("Knöpfe: ", "Buttons: ")
                            + Reihe(w.Liste("knoepfe").Select(z => T.X("„", "“") + G(z, "name") + T.X("“", "”")))
                            + "."
                    );
                    break;
                case "beute":
                    if (Ding(w["ding"]) is string b3)
                        tut.Insert(0, T.X("Zusätzlich fällt: ", "Extra drop: ") + b3 + ".");
                    break;
                case "text":
                    tut.Clear();
                    foreach (var z in w.Liste("texte").Take(5))
                        tut.Add(
                            T.X("„", "“")
                                + Kurz1(Text1(s, G(z, "text"))?.Text, 60)
                                + T.X("“ heißt dann „", "” becomes “")
                                + Kurz1(G(z, "neu"), 60)
                                + T.X("“.", "”.")
                        );
                    if (w.Liste("texte").Count > 5)
                        tut.Add(T.X("Dazu ", "And ") + (w.Liste("texte").Count - 5) + T.X(" weitere Texte.", " more texts."));
                    break;
                case "aufstellen":
                    foreach (var z in w.Liste("figuren"))
                        Marke(G(z, "ort"), G(z, "name") != "" ? G(z, "name") : Kreatur(G(z, "kreatur")) ?? "", G(z, "kreatur"));
                    tut.Clear();
                    void Wer1(string de, string en, IEnumerable<Zeile> l)
                    {
                        var a = l.GroupBy(z => G(z, "name") != "" ? G(z, "name") : Kreatur(G(z, "kreatur")) ?? "?")
                            .Select(x => x.Count() == 1 ? x.Key : x.Count() + " × " + x.Key)
                            .ToList();
                        if (a.Count > 0)
                            tut.Add(T.X(de, en) + Reihe(a.Count > 6 ? a.Take(6).Concat(new[] { T.X("andere", "others") }) : a) + ".");
                    }
                    Wer1("In der Welt stehen dann: ", "The world gets: ", w.Liste("figuren").Where(z => G(z, "art") != "gegner"));
                    Wer1("Gegner: ", "Enemies: ", w.Liste("figuren").Where(z => G(z, "art") == "gegner"));
                    break;
                case "quest":

                    var schritte = w.Liste("schritte");
                    var e = schritte[0];
                    bool redet = G(e, "art") == "reden" || G(e, "art") == "bringen";
                    var p = redet ? w.Liste("leute").FirstOrDefault(x => G(x, "id") == G(e, "wer")) : null;
                    string S1(Zeile z, string f) =>
                        !T.Deutsch && G(z, f + "_en") != "" ? G(z, f + "_en")
                        : G(z, f) != "" ? G(z, f)
                        : G(z, f + "_en");
                    if (p != null)
                    {
                        Marke(G(p, "ort"), S1(p, "name"), G(p, "aussehen"));
                        if (marken.Count > 0)
                        {
                            var o = Ort.Lies(G(p, "ort"));
                            var wo = Ortsname(o);
                            tut.Add(
                                T.X("Los geht es bei ", "It starts with ")
                                    + S1(p, "name")
                                    + ", "
                                    + char.ToLower(wo[0])
                                    + wo.Substring(1)
                                    + "."
                            );
                        }
                        if (G(e, "art") == "reden" && S1(e, "text") != "")
                            tut.Add(T.X("„", "“") + Kurz1(S1(e, "text"), 130) + T.X("“", "”"));
                    }
                    else if (G(e, "ort") != "")
                    {
                        Marke(G(e, "ort"), T.X("Hier geht es los", "It starts here"));
                    }
                    tut.Add(
                        schritte.Count == 1
                            ? T.X("Die Quest hat einen Schritt.", "The quest has one step.")
                            : T.X("Die Quest hat bis zu ", "The quest has up to ")
                                + schritte.Count
                                + T.X(" Schritte. Mehr verrate ich nicht.", " steps. I will not tell more.")
                    );
                    Gold(N(w["gold"]));
                    if (N(w["erfahrung"]) > 0)
                        gibt.Add(Zahl1(N(w["erfahrung"])) + T.X(" Erfahrung", " experience"));
                    if (Ding(w["ding"]) is string b2)
                        gibt.Add(b2);
                    break;
                case "gegenstand":
                    tut.Clear();
                    tut.Add(
                        w["bekommen"] == "rucksack"
                            ? w.Liste("teile").Count == 1
                                ? T.X(
                                    "Der Gegenstand liegt beim nächsten Spielen im Rucksack deines Helden.",
                                    "The next time you play, the item is in your hero's backpack."
                                )
                                : T.X(
                                    "Alles liegt beim nächsten Spielen einmal im Rucksack deines Helden.",
                                    "The next time you play, one of each is in your hero's backpack."
                                )
                            : T.X(
                                "Von allein bekommt dein Held davon nichts. Andere Mods können es verkaufen oder verschenken.",
                                "Your hero gets nothing by itself. Other mods can sell it or give it away."
                            )
                    );
                    if (w.An("set"))
                        tut.Add(T.X("Zusammen getragen wirken die Teile als Set.", "Worn together the pieces work as a set."));
                    if (w["bekommen"] == "rucksack")
                        gibt.AddRange(w.Liste("teile").Select(z => Eigenstueck.Name(z, T.Deutsch)));
                    break;
            }
            foreach (var x in t.Dabei)
                tut.Add(
                    T.X("Eigene Gegenstände, die gleich mit eingebaut werden: ", "New items that are installed along with it: ")
                        + Reihe(x.W.Liste("teile").Select(z => Eigenstueck.Name(z, T.Deutsch)))
                        + (x.Von != "" && x.Von != t.Von ? T.X(", von ", ", by ") + x.Von : "")
                        + "."
                );
            var schon = Bauer
                .Projekte(Bauer.Ziel)
                .Where(x => x.Vorlage == v.Id && x.Werte[Herkunft.Id] == t.Id)
                .Select(x =>
                {
                    string a = null;
                    bool anders = false;
                    try
                    {
                        var q = Herkunft.Stueck(x, Bauer.Ziel);
                        a = Teilcode.Abdruck(q, s);
                        anders = Herkunft.Geaendert(q, s) || Bauer.VonHandGeaendert(x);
                    }
                    catch (HinweisFehler) { }
                    return T1(
                        "ordner",
                        x.Ordner,
                        "n",
                        x.Name,
                        "eigen",
                        !Herkunft.Fremd(x.Werte),
                        "gleich",
                        a != null && a == Teilcode.Abdruck(t, s),
                        "anders",
                        anders
                    );
                })
                .OrderBy(x => (bool)x["gleich"] ? 0 : 1)
                .ToArray();
            return T1(
                "art",
                "bau",
                "nr",
                codenr,
                "v",
                v.Id,
                "n",
                Bauer.Modname(v, w),
                "was",
                Wasist(v, w),
                "von",
                t.Von,
                "ideen",
                Herkunft.Reihe(t.Ideen, T.Deutsch),
                "marken",
                marken.ToArray(),
                "tut",
                tut.ToArray(),
                "gibt",
                gibt.ToArray(),
                "stark",
                Stark(t, s),
                "schon",
                schon,
                "schau",
                v.Id == "beute" || v.Id == "gegnerwerte" || v.Id == "text" || v.Id == "fenster"
                    ? T1(
                        "w",
                        Werte1(w),
                        "namen",
                        w.Liste("gegner")
                            .Select((z, i) => new KeyValuePair<string, string>("gegner#" + (i + 1) + ".kreatur", Kreatur(G(z, "kreatur"))))
                            .Concat(
                                w.Liste("texte")
                                    .Select(
                                        (z, i) =>
                                            new KeyValuePair<string, string>("texte#" + (i + 1) + ".text", Text1(s, G(z, "text"))?.Text)
                                    )
                            )
                            .ToDictionary(x => x.Key, x => T1("n", x.Value ?? ""))
                    )
                    : null,
                "teile",
                new[] { t }
                    .Concat(t.Dabei)
                    .Where(x => x.V.Id == "gegenstand")
                    .SelectMany(x => x.W.Liste("teile"))
                    .Select(z =>
                        T1(
                            "ding",
                            Z1(z, "ding"),
                            "n",
                            Eigenstueck.Name(z, T.Deutsch),
                            "stueck",
                            Stueck1(z, s),
                            "boni",
                            Eigenstueck.LiesBoni(G(z, "boni")).Select(x => x.Key.Name + " +" + x.Value + x.Key.Einheit).ToArray()
                        )
                    )
                    .ToArray()
            );
        }

        static int Z1(Zeile z, string f) => z.TryGetValue(f, out var s) && int.TryParse(s, out int n) ? n : 0;

        static string Stark(Teilstueck t, Spieldaten s)
        {
            var r = new List<string>();
            void Sag(bool ja, string de, string en)
            {
                if (ja && !r.Contains(T.X(de, en)))
                    r.Add(T.X(de, en));
            }
            var w = t.W;
            double N(string f) => w.Zahl(f, 0);
            double N1(Zeile z, string f) =>
                z.TryGetValue(f, out var x)
                && double.TryParse(x, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n)
                    ? n
                    : 0;
            double gold = 0;
            switch (t.V.Id)
            {
                case "gespraech":
                case "boss":
                    gold = N("gold");
                    Sag(
                        t.V.Id == "boss" && (N("leben") >= 20 || N("schaden") >= 6),
                        "bringt einen sehr starken Boss",
                        "brings a very strong boss"
                    );
                    break;
                case "quest":
                    gold =
                        N("gold")
                        + w.Liste("schritte")
                            .Sum(z => Math.Max(0, Math.Max(N1(z, "a1_gold"), Math.Max(N1(z, "a2_gold"), N1(z, "a3_gold")))));
                    Sag(N("erfahrung") >= 100000, "gibt sehr viel Erfahrung", "gives a lot of experience");
                    Sag(
                        w.Liste("schritte").Any(z => z["art"] == "boss" && (N1(z, "leben") >= 20 || N1(z, "schaden") >= 6)),
                        "bringt einen sehr starken Boss",
                        "brings a very strong boss"
                    );
                    break;
                case "fenster":
                    foreach (var z in w.Liste("knoepfe"))
                    {
                        string was = z["was"];
                        Sag(was == "heilen", "heilt deinen Helden per Knopf", "heals your hero at the push of a button");
                        Sag(was == "gold", "gibt Gold per Knopf", "gives gold at the push of a button");
                        Sag(was == "tempo" && N1(z, "wert") >= 50, "macht deinen Helden viel schneller", "makes your hero much faster");
                    }
                    break;
                case "gegnerwerte":
                {
                    var l = w.Liste("gegner")
                        .SelectMany(z => new[] { N1(z, "leben"), N1(z, "schaden") })
                        .Concat(new[] { N("alle_leben"), N("alle_schaden") })
                        .ToList();
                    Sag(l.Any(x => x >= 3), "macht Gegner viel stärker", "makes enemies much stronger");
                    Sag(l.Any(x => x <= 0.4), "macht Gegner viel schwächer", "makes enemies much weaker");
                    break;
                }
                case "beute":
                    Sag(
                        N("menge") >= 3 || N("selten") >= 5,
                        "lässt viel mehr oder viel bessere Beute fallen",
                        "drops much more or much better loot"
                    );
                    Sag(N("menge") == 0, "nimmt Gegnern ihre normale Beute", "takes away the normal loot");
                    break;
                case "aufstellen":
                    Sag(
                        w.Liste("figuren").Count(z => z["art"] == "gegner" && z["staerke"] == "riese") > 0,
                        "stellt sehr starke Gegner in die Welt",
                        "puts very strong enemies into the world"
                    );
                    break;
            }
            Sag(gold >= 50000, "gibt sehr viel Gold", "gives a lot of gold");
            int teile = new[] { t }.Concat(t.Dabei).Where(x => x.V.Id == "gegenstand").Sum(x => x.W.Liste("teile").Count);
            Sag(
                teile >= 12,
                "bringt " + teile + " eigene Gegenstände mit, und dein Spiel hat nur Platz für 50",
                "brings " + teile + " new items, and your game only has room for 50"
            );
            foreach (var x in new[] { t }.Concat(t.Dabei).Where(x => x.V.Id == "gegenstand"))
            {
                foreach (var z in x.W.Liste("teile"))
                {
                    var satz = s.Satz(Z1(z, "ding"));
                    if (satz == null)
                        continue;
                    var vor = new Zeile();
                    Eigenstueck.AusVorbild(vor, satz);
                    double Summe(Zeile y) => Enumerable.Range(0, 4).Sum(i => N1(y, "bis" + i) + N1(y, "schutz" + i));
                    Sag(
                        Summe(z) >= 3 * Summe(vor) + 100
                            || Eigenstueck.LiesBoni(z["boni"]).Any(b => b.Key.Vor > 0 && b.Value >= 4 * b.Key.Vor),
                        "bringt sehr starke Gegenstände mit",
                        "comes with very strong items"
                    );
                }
                Sag(
                    x.W.An("set") && x.W.Liste("setboni").Any(z => N1(z, "wert") >= 100),
                    "bringt sehr starke Gegenstände mit",
                    "comes with very strong items"
                );
            }
            return r.Count == 0 ? null : T.X("Der Mod ", "The mod ") + Reihe(r) + ".";
        }

        sealed class Rueckweg
        {
            readonly List<KeyValuePair<string, Dictionary<string, byte[]>>> war =
                new List<KeyValuePair<string, Dictionary<string, byte[]>>>();

            static IEnumerable<string> Dateien1(string o) =>
                Directory
                    .GetFiles(o, "*", SearchOption.AllDirectories)
                    .Where(f =>
                    {
                        var r = f.Substring(o.Length + 1);
                        return !r.StartsWith("saves\\", StringComparison.OrdinalIgnoreCase)
                            && !r.StartsWith("cache\\", StringComparison.OrdinalIgnoreCase);
                    });

            public void Merke(string ordner)
            {
                ordner = ordner.TrimEnd('\\');
                if (war.All(x => !x.Key.Equals(ordner, StringComparison.OrdinalIgnoreCase)))
                    war.Add(
                        new KeyValuePair<string, Dictionary<string, byte[]>>(
                            ordner,
                            Directory.Exists(ordner) ? Dateien1(ordner).ToDictionary(f => f, File.ReadAllBytes) : null
                        )
                    );
            }

            public void Zurueck()
            {
                foreach (var x in Enumerable.Reverse(war))
                    for (int versuch = 0; versuch < 5; versuch++)
                        try
                        {
                            if (x.Value == null)
                            {
                                if (Directory.Exists(x.Key))
                                    Directory.Delete(x.Key, true);
                                break;
                            }
                            foreach (var f in Dateien1(x.Key).Where(f => !x.Value.ContainsKey(f)))
                                File.Delete(f);
                            foreach (var f in x.Value)
                                if (!File.Exists(f.Key) || !File.ReadAllBytes(f.Key).SequenceEqual(f.Value))
                                    File.WriteAllBytes(f.Key, f.Value);
                            break;
                        }
                        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                        {
                            System.Threading.Thread.Sleep(200);
                        }
            }
        }

        object Ganzodergarnicht(Func<Rueckweg, object> tu)
        {
            var z = new Rueckweg();
            try
            {
                return tu(z);
            }
            catch (Exception e)
            {
                z.Zurueck();
                if (e is HinweisFehler || e is OperationCanceledException)
                    throw;
                var grund = e is IOException || e is UnauthorizedAccessException ? Dateigrund(e) : null;
                if (grund == null || grund.Contains(e.Message))
                    grund = T.X(
                        "Eine Datei ließ sich nicht schreiben. Versuch es noch einmal. Klappt es wieder nicht, starte den PC neu.",
                        "A file could not be written. Try again. If it fails again, restart your PC."
                    );
                throw new HinweisFehler(
                    T.X(
                        "Der Mod ließ sich nicht einbauen, es ist alles wie vorher. ",
                        "The mod could not be installed, everything is as before. "
                    ) + grund,
                    e
                );
            }
        }

        List<string> Beigaben(Rueckweg zurueck, Teilstueck t, ref Spieldaten daten)
        {
            var s = daten;
            var ordner = new List<string>();
            var nr = new Dictionary<string, string>();
            var alle = Bauer.Projekte(Bauer.Ziel).Where(p => p.Vorlage == "gegenstand").ToList();
            for (int i = 0; i < t.Dabei.Count; i++)
            {
                var x = t.Dabei[i];
                var soll = Teilcode.Abdruck(x, s);
                var da = alle.FirstOrDefault(p =>
                    p.Werte[Herkunft.Id] == x.Id
                    && p.Werte.Liste("teile").Count == x.W.Liste("teile").Count
                    && p.Werte.Liste("teile").All(z => Eigenstueck.Eigen(Z1(z, "nr")))
                    && Teilcode.Abdruck(Herkunft.Stueck(p), s) == soll
                );
                if (da != null)
                    x.W = da.Werte;
                ordner.Add(da != null ? da.Ordner : Neubauen(zurueck, x, s, null));
                int k = 0;
                foreach (var z in x.W.Liste("teile"))
                    nr[(Teilcode.Leih + 8 * i + k++).ToString()] = z["nr"];
            }
            foreach (var (_, w) in Teilcode.Dinge(t))
                if (nr.TryGetValue(w(null) ?? "", out var n))
                    w(n);
            if (t.Dabei.Count > 0)
                daten = Baudaten();
            return ordner;
        }

        string Neubauen(Rueckweg zurueck, Teilstueck t, Spieldaten s, Bauer.Projekt alt)
        {
            var w = t.W;
            var v = t.V;
            string id;
            if (alt != null)
            {
                id = Path.GetFileName(alt.Ordner);
                if (w.Einzeln.ContainsKey("taste") && alt.Werte["taste"] != "")
                    w["taste"] = alt.Werte["taste"];
                var a = alt.Werte.Liste("teile");
                var n = w.Liste("teile");
                for (int i = 0; i < n.Count && i < a.Count; i++)
                    if (a[i].TryGetValue("nr", out var x))
                        n[i]["nr"] = x;
            }
            else
            {
                id = Bauer.FreieKennung(Bauer.Ziel, Fremdname(Bauer.Modname(v, w)), Spielordner, v.Id == "quest", true, t.Id);
                if (w.Einzeln.ContainsKey("taste"))
                    w["taste"] = Bauer.FreieTaste(w["taste"], Bauer.Ziel, Spielordner);
                Zweitname(v, w, id);
            }
            if (alt != null && !Herkunft.Fremd(alt.Werte))
            {
                w["autor"] = alt.Werte["autor"];
                w[Herkunft.Id] = t.Id;
                w[Herkunft.Ideen] = string.Join("\n", t.Ideen);
            }
            else
                Herkunft.Eintragen(t, s);
            var h = Bauer.Pruefe(v, w, s);
            if (h.Count > 0)
                throw new HinweisFehler(h[0].Text);
            string o = null;
            zurueck.Merke(Path.Combine(Bauer.Ziel, id));
            if (alt != null)
                Platzsichern(alt.Ordner);
            Bauweg(() =>
            {
                Eigenstueck.Vergib(v, w, id, Bauer.Ziel, Spielordner);
                o = Bauer.Schreibe(Bauer.Ziel, v, w, Bauer.Erzeuge(v, w, s, t.Deutsch, id), t.Deutsch);
            });
            if (v.Id == Platzvorlage.Id)
                Platzveraltet(id);
            return o;
        }

        static string Zweitname(Vorlage v, Werte w, string id)
        {
            var n = Bauer.Modname(v, w);
            var m = Regex.Match(id, "-(\\d+)$");
            if (!m.Success || id == Bauer.Kennung(n) || n.EndsWith(" " + m.Groups[1].Value))
                return null;
            return w["modname"] = (n.Length > 36 ? n.Substring(0, 36).Trim() : n) + " " + m.Groups[1].Value;
        }

        static string Fremdname(string n)
        {
            var k = Bauer.Kennung(n);
            return k.StartsWith("ancaria-") || k.StartsWith("gear-") || k.StartsWith("sacred-") || ModTexte.Name(k) != null || Gearmod(k)
                ? "mod " + n
                : n;
        }

        object Codeeinbauen(Arbeitsgang g, Dictionary<string, object> d) =>
            Ganzodergarnicht(zurueck =>
            {
                var o = O;
                var s = Baudaten() ?? throw new HinweisFehler("?");
                var t = Codestand(d, s);
                string wie = S(d, "ordner");
                Bauer.Projekt alt = null;
                if (wie != null)
                {
                    alt = Bauer.Lies(Bauordner(d));
                    if (alt == null || alt.Vorlage != t.V.Id || alt.Werte[Herkunft.Id] != t.Id)
                        throw new HinweisFehler(T.X("Füg den Code bitte noch einmal ein.", "Please paste the code again."));
                }
                var alle = Beigaben(zurueck, t, ref s);
                var b = Neubauen(zurueck, t, s, alt);
                alle.Add(b);
                foreach (var x in alle)
                {
                    zurueck.Merke(Path.Combine(o, "mods", Path.GetFileName(x)));
                    Bauweg(() => Bkspiel.Kopiere(x, o));
                }
                foreach (var x in alle)
                    Anschalten(x, o);
                return T1("ordner", b, "n", Bauer.Modname(t.V, t.W), "stand", Baustand(b), "id", Path.GetFileName(b));
            });

        object Codeansehen(Arbeitsgang g, Dictionary<string, object> d) =>
            Ganzodergarnicht(zurueck =>
            {
                var s = Baudaten() ?? throw new HinweisFehler("?");
                var t = Codestand(d, s);
                int n = Beigaben(zurueck, t, ref s).Count;
                if (t.W.Einzeln.ContainsKey("taste"))
                    t.W["taste"] = Bauer.FreieTaste(t.W["taste"], Bauer.Ziel, Spielordner);
                Herkunft.Eintragen(t, s);
                return T1("vorlage", t.V.Id, "werte", Werte1(t.W), "ordner", null, "deutsch", t.Deutsch, "quelle", null, "dabei", n);
            });

        void Codewerkzeuge()
        {
            string lesen() => T.X("Der Code wird geprüft …", "Checking the code …");
            werkzeuge["codeschau"] = d => Gang(T.X("Dein Mod wird verpackt …", "Packing your mod …"), g => Codeschau(d));
            werkzeuge["codemachen"] = d => Gang(T.X("Dein Mod wird verpackt …", "Packing your mod …"), g => Codemachen(g, d));
            werkzeuge["codelesen"] = d => Gang(lesen(), g => Codelesen(d));
            werkzeuge["codeablage"] = d => Codeablage();
            werkzeuge["codename"] = d =>
            {
                if (Teilcode.Vergeben(S(d, "name")))
                    throw new HinweisFehler(Namevergeben);
                Meinname(S(d, "name") ?? "");
                return Meinname();
            };
            werkzeuge["codeeinbauen"] = d => Gang(T.X("Der Mod wird gebaut …", "Building the mod …"), g => Codeeinbauen(g, d));
            werkzeuge["codeansehen"] = d => Gang(T.X("Der Mod wird geöffnet …", "Opening the mod …"), g => Codeansehen(g, d));
        }
    }
}
