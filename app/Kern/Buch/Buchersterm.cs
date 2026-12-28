using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Baukasten;
using Ancaria.Kern.Startzentrale;
using Ort = Ancaria.Kern.Baukasten.Ort;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        sealed class Entwurf
        {
            public int Blatt = 1;
            public string Ordner;
            public string Abdruck;
            public Werte Werte;
            public bool Fremd;
            public bool Neu;
        }

        static string Entwurfsdatei => Path.Combine(Ablage.Einstellungen, "erstermod.json");
        readonly object entwurfsperre = new object();

        static string Abdruck(Werte x)
        {
            var w = Werte3(x);
            return Dateien.Sha(System.Text.Encoding.UTF8.GetBytes(Gleichheit(w))).Substring(0, 16);
        }

        static string Gleichheit(Werte w) =>
            string.Join(
                "\n",
                w.Einzeln.Where(p => !string.IsNullOrEmpty(p.Value))
                    .OrderBy(p => p.Key, StringComparer.Ordinal)
                    .Select(p => p.Key + "=" + p.Value.Trim())
            )
            + "\n"
            + string.Join(
                "\n",
                w.Listen.OrderBy(l => l.Key, StringComparer.Ordinal)
                    .SelectMany(l =>
                        l.Value.Select(
                            (z, i) =>
                                l.Key
                                + i
                                + ":"
                                + string.Join(
                                    "|",
                                    z.Where(p => !string.IsNullOrEmpty(p.Value))
                                        .OrderBy(p => p.Key, StringComparer.Ordinal)
                                        .Select(p => p.Key + "=" + p.Value.Trim())
                                )
                        )
                    )
            );

        Entwurf EntwurfLesen()
        {
            var e = new Entwurf { Neu = true };
            if (File.Exists(Entwurfsdatei))
                try
                {
                    var j = Js.Lesen(Dateien.TextLesen(Entwurfsdatei));
                    e.Werte = Werte2(T1("vorlage", "quest", "werte", j["werte"]), out _);
                    e.Blatt = Math.Max(1, Math.Min(8, Z(j, "blatt", 1)));
                    e.Ordner = S(j, "ordner");
                    e.Abdruck = S(j, "abdruck");
                    e.Neu = false;
                    if (e.Ordner != null)
                    {
                        var p = Bauer.Lies(Path.Combine(Bauer.Ziel, e.Ordner));
                        if (p == null || p.Vorlage != "quest")
                        {
                            e.Ordner = null;
                            e.Blatt = Math.Min(e.Blatt, 6);
                        }
                        else if (Abdruck(p.Werte) != e.Abdruck)
                        {
                            if (Abdruck(e.Werte) == e.Abdruck)
                            {
                                e.Werte = p.Werte;
                                e.Fremd = true;
                                e.Blatt = 8;
                            }
                            else
                            {
                                e.Ordner = null;
                                e.Blatt = Math.Min(e.Blatt, 6);
                            }
                        }
                    }
                    if (!e.Fremd && !Einstieg.Passt(e.Werte))
                    {
                        e = new Entwurf { Neu = true };
                    }
                }
                catch (Exception x)
                    when (x is IOException
                        || x is UnauthorizedAccessException
                        || x is FormatException
                        || x is ArgumentException
                        || x is KeyNotFoundException
                        || x is InvalidOperationException
                    )
                {
                    e = new Entwurf { Neu = true };
                }
            if (e.Werte == null)
                e.Werte = Einstieg.Neu();
            return e;
        }

        void EntwurfSchreiben(Entwurf e)
        {
            Directory.CreateDirectory(Ablage.Einstellungen);
            Dateien.Schreiben(
                Entwurfsdatei,
                Js.Schreiben(T1("blatt", e.Blatt, "ordner", e.Ordner, "abdruck", e.Abdruck, "werte", Werte1(e.Werte)))
            );
        }

        static Werte Werte3(Werte w)
        {
            var r = Bauer.Vorgaben(Bauer.Vorlage("quest"));
            foreach (var p in w.Einzeln)
                r[p.Key] = p.Value;
            foreach (var l in w.Listen)
            {
                var f = Bauer.Vorlage("quest").Felder.FirstOrDefault(x => x.Id == l.Key);
                if (f == null)
                    continue;
                r.Liste(l.Key).Clear();
                foreach (var z in l.Value)
                    r.Liste(l.Key).Add(f.Unterfelder.ToDictionary(u => u.Id, u => z.TryGetValue(u.Id, out var s) ? s ?? "" : u.Vorgabe));
            }
            return r;
        }

        string Kreaturname(string nr) => int.TryParse(nr, out int i) ? Baudaten()?.Kreatur(i)?.Name : null;

        string Dingname(string nr) => int.TryParse(nr, out int i) ? Baudaten()?.Gegenstand(i)?.Name : null;

        string Stellenname(string ort) => Einstieg.WelcherPlatz(ort)?.Name.Hier ?? (Ort.Lies(ort) is Ort o ? Ortsname(o) : "");

        void Ersterm()
        {
            werkzeuge["erster"] = d =>
            {
                lock (entwurfsperre)
                    return Blaetter(EntwurfLesen());
            };
            werkzeuge["ersterkurz"] = d =>
            {
                lock (entwurfsperre)
                {
                    var e = EntwurfLesen();
                    return T1(
                        "neu",
                        e.Neu,
                        "blatt",
                        e.Blatt,
                        "fertig",
                        e.Ordner != null,
                        "titel",
                        Einstieg.Lies(e.Werte, "titel"),
                        "t",
                        Seitenworte()
                    );
                }
            };
            werkzeuge["erstertun"] = d =>
            {
                lock (entwurfsperre)
                    return Erstertun(d);
            };
            werkzeuge["ersterdazu"] = d =>
            {
                lock (entwurfsperre)
                {
                    var e = EntwurfLesen();
                    var w = e.Werte;
                    return T1(
                        "ordner",
                        e.Ordner,
                        "wahl",
                        Einstieg.Dazu(w, S(d, "art") == "boss" ? "boss" : "besiegen"),
                        "werte",
                        Werte1(w)
                    );
                }
            };
        }

        object Erstertun(Dictionary<string, object> d)
        {
            var e = EntwurfLesen();
            var w = e.Werte;
            string was = S(d, "was"),
                x = S(d, "wert") ?? "";
            int.TryParse(x, out int n);
            if (was == "neu")
            {
                e = new Entwurf { Werte = Einstieg.Neu() };
                EntwurfSchreiben(e);
                return Blaetter(e);
            }
            if (was == "blatt")
            {
                if (!e.Fremd)
                    e.Blatt = Math.Max(1, Math.Min(e.Ordner == null ? 6 : 8, n));
            }
            else if (was == "gebaut")
            {
                e.Ordner = Path.GetFileName(x.TrimEnd('\\'));
                e.Abdruck = Abdruck((Bauer.Lies(Path.Combine(Bauer.Ziel, e.Ordner)) ?? throw new HinweisFehler("?")).Werte);
                e.Blatt = 7;
            }
            else if (e.Fremd)
                throw new HinweisFehler(
                    T.X(
                        "Diese Quest hast du im Baukasten weitergebaut. Ändere sie dort.",
                        "You went on with this quest in the builder. Change it there."
                    )
                );
            else
                switch (was)
                {
                    case "wer":
                        Einstieg.Wer(w, x, Kreaturname(Einstieg.G(Einstieg.Geber(w), "aussehen")));
                        break;
                    case "aussehen":
                        Einstieg.Aussehen(w, n, Kreaturname(x) ?? "", Kreaturname(Einstieg.G(Einstieg.Geber(w), "aussehen")));
                        break;
                    case "wo":
                        Einstieg.Wo(w, x);
                        break;
                    case "stelle":
                    case "tatort":
                        Einstieg.Stelle(
                            w,
                            was == "stelle",
                            Ort.Lies(x)
                                ?? throw new HinweisFehler(T.X("Das sieht nicht wie ein Ort aus.", "This does not look like a place."))
                        );
                        break;
                    case "was":
                        Einstieg.Was(w, x);
                        break;
                    case "kreatur":
                        Einstieg.Kreatur(w, n);
                        break;
                    case "ding":
                        Einstieg.Ding(w, n);
                        break;
                    case "anzahl":
                        Einstieg.Anzahl(w, n);
                        break;
                    case "wen":
                        Einstieg.Wen(w, n, Kreaturname(x) ?? "");
                        break;
                    case "sage":
                        Einstieg.Sage(w, n);
                        break;
                    case "lohn":
                        Einstieg.Belohne(w, x);
                        break;
                    case "gold":
                        w["gold"] = Math.Max(0, Math.Min(1000000, n)).ToString();
                        break;
                    case "erfahrung":
                        w["erfahrung"] = Math.Max(0, Math.Min(1000000, n)).ToString();
                        break;
                    case "lohnding":
                        w["ding"] = n > 0 ? n.ToString() : "";
                        break;
                    case "titel":
                        Einstieg.Titel(w, n);
                        break;
                    case "text":
                        Einstieg.Schreib(w, S(d, "feld"), x);
                        break;
                    default:
                        throw new HinweisFehler("Unbekannt: " + was);
                }
            EntwurfSchreiben(e);
            return Blaetter(e);
        }

        object Blaetter(Entwurf e)
        {
            var w = e.Werte;
            bool passt = !e.Fremd;
            var p = Einstieg.Geber(w) ?? w.Liste("leute").FirstOrDefault();
            string P(string f)
            {
                var a = Einstieg.G(p, T.Deutsch ? f : f + "_en");
                return a != "" ? a : Einstieg.G(p, T.Deutsch ? f + "_en" : f);
            }
            object Platz1(Einstieg.Platz q) => T1("id", q.Id, "n", q.Name.Hier, "ort", q.Ort);
            var s = passt ? Einstieg.Aufgabe(w) : null;
            string art = Einstieg.G(s, "art");
            var tat = passt ? Einstieg.Welche(w) : null;
            var zwei = passt && art == "reden" ? Einstieg.Zweiter(w) : null;
            string tatort = passt ? Einstieg.Tatort(w) : "";
            string zweiter = zwei == null ? "" : (T.Deutsch ? Einstieg.G(zwei, "name") : Einstieg.G(zwei, "name_en"));
            if (zweiter == "" && zwei != null)
                zweiter = Einstieg.G(zwei, "name");
            string kr = Einstieg.G(s, "kreatur"),
                ding = Einstieg.G(s, "ding"),
                lohnding = w["ding"];
            int zahl = int.TryParse(Einstieg.G(s, "anzahl"), out int k) ? k : 1;
            string Mal(string n) => zahl > 1 ? zahl + " × " + n : n;
            string boss = art == "boss" ? Einstieg.Lies(w, "boss") : "";
            string kurz =
                !passt ? ""
                : art == "besiegen" ? T.X("Besiege: ", "Beat: ") + Mal(Kreaturname(kr) ?? "?")
                : art == "boss" ? T.X("Besiege: ", "Beat: ") + boss
                : art == "bringen" ? T.X("Suche: ", "Find: ") + (Dingname(ding) ?? "?")
                : T.X("Bring eine Nachricht zu: ", "Take a message to: ") + zweiter;
            var lohn = new[]
            {
                w.Zahl("gold", 0) > 0
                    ? w.Zahl("gold", 0)
                        .ToString(
                            "N0",
                            T.Deutsch
                                ? System.Globalization.CultureInfo.GetCultureInfo("de-DE")
                                : System.Globalization.CultureInfo.InvariantCulture
                        ) + " Gold"
                    : "",
                w.Zahl("erfahrung", 0) > 0
                    ? w.Zahl("erfahrung", 0)
                        .ToString(
                            "N0",
                            T.Deutsch
                                ? System.Globalization.CultureInfo.GetCultureInfo("de-DE")
                                : System.Globalization.CultureInfo.InvariantCulture
                        ) + T.X(" Erfahrung", " experience")
                    : "",
                lohnding != "" ? Dingname(lohnding) ?? "" : "",
            }.Where(x => x != "");
            int titel = passt ? Array.FindIndex(tat.Reden, r => r.Titel.De == w["titel"].Trim()) : -1;
            return T1(
                "blatt",
                e.Blatt,
                "neu",
                e.Neu,
                "ordner",
                e.Ordner == null ? null : Path.Combine(Bauer.Ziel, e.Ordner),
                "fremd",
                e.Fremd,
                "werte",
                Werte1(w),
                "deutsch",
                T.Deutsch,
                "t",
                Seitenworte(),
                "leute",
                Einstieg.Leute.Select(l => T1("id", l.Id, "n", l.Name.Hier, "b", l.Bild)).ToArray(),
                "plaetze",
                Einstieg.Plaetze.Where(q => !q.Ziel).Select(Platz1).ToArray(),
                "taten",
                Einstieg
                    .Taten.Where(t => t.Platz != null)
                    .Select(t => T1("id", t.Id, "n", t.Name.Hier, "art", t.Art, "b", t.Art == "reden" ? Zweitbild(w) : t.Bild))
                    .ToArray(),
                "toene",
                passt
                    ? tat.Reden.Select(r => T1("bitte", r.Bitte.Hier, "dank", r.Dank.Hier, "titel", r.Titel.Hier)).ToArray()
                    : new object[0],
                "loehne",
                Einstieg.Loehne.Select(l => T1("id", l.Id, "n", l.Name.Hier, "b", l.Bild)).ToArray(),
                "leicht",
                art == "boss" ? Einstieg.Bosse
                    : art == "bringen" ? Einstieg.Fundstuecke
                    : Einstieg.Leichte,
                "figuren",
                Vorlagen.Leute,
                "lohndinge",
                new[] { 5145, 5140, 7906, 2770, 7297, 7329, 7280, 1732, 1201, 7900 },
                "person",
                T1(
                    "n",
                    P("name"),
                    "b",
                    Einstieg.G(p, "aussehen"),
                    "ort",
                    Einstieg.G(p, "ort"),
                    "wo",
                    Stellenname(Einstieg.G(p, "ort")),
                    "wer",
                    Einstieg.WelcherMensch(p)?.Id,
                    "platz",
                    Einstieg.WelcherPlatz(Einstieg.G(p, "ort"))?.Id
                ),
                "tat",
                passt
                    ? T1(
                        "id",
                        tat.Platz == null ? null : tat.Id,
                        "art",
                        art,
                        "kurz",
                        kurz,
                        "b",
                        art == "reden" ? Einstieg.G(zwei, "aussehen")
                            : art == "bringen" ? ding
                            : kr,
                        "wen",
                        art == "boss" ? Kreaturname(kr)
                            : art == "bringen" ? Dingname(ding)
                            : art == "reden" ? zweiter
                            : Kreaturname(kr),
                        "anzahl",
                        zahl,
                        "schwer",
                        Einstieg.Schwer(w),
                        "ort",
                        tatort,
                        "wo",
                        Stellenname(tatort),
                        "boss",
                        boss,
                        "platz",
                        Einstieg.WelcherPlatz(tatort)?.Id
                    )
                    : null,
                "buch",
                passt
                    ? Einstieg.Lies(w, "buch") is string bu && bu != ""
                        ? bu
                        : kurz
                    : "",
                "bitte",
                passt ? Einstieg.Lies(w, "bitte") : "",
                "dank",
                passt ? Einstieg.Lies(w, "dank") : "",
                "antwort",
                art == "reden" ? Einstieg.Lies(w, "antwort") : null,
                "ton",
                passt ? Einstieg.Ton(w) : -1,
                "titel",
                passt ? Einstieg.Lies(w, "titel") : Bauer.Modname(Bauer.Vorlage("quest"), w),
                "titelwahl",
                titel,
                "gold",
                w["gold"],
                "erfahrung",
                w["erfahrung"],
                "lohnding",
                lohnding,
                "lohnname",
                lohnding == "" ? "" : Dingname(lohnding) ?? "",
                "lohn",
                string.Join(", ", lohn),
                "lohnwahl",
                Einstieg.WelcherLohn(w)?.Id
            );
        }

        static object Zweitbild(Werte w) =>
            Einstieg.Zweiter(w) is Dictionary<string, string> z && int.TryParse(Einstieg.G(z, "aussehen"), out int b) ? b
            : Einstieg.G(Einstieg.Geber(w), "aussehen") == "677" ? 672
            : 677;

        static object Seitenworte() =>
            T1(
                "titel",
                T.X("Dein erster Mod", "Your first mod"),
                "werbung",
                T.X(
                    "Noch nie einen Mod gebaut? Beantworte sechs kurze Fragen, dann spielst du deine eigene Quest. Zu jeder Frage gibt es schon einen Vorschlag.",
                    "Never built a mod before? Answer six short questions and play your own quest. Every question comes with a suggestion."
                ),
                "anfangen",
                T.X("Ersten Mod bauen", "Build your first mod"),
                "weitermachen",
                T.X("Weitermachen", "Continue"),
                "auch",
                T.X(
                    "Eigene Ideen? Unter „Im Buch bauen“ gibt es Quests, Händler, Gegner und mehr. Dein Spiel bleibt, wie es ist. Den Mod kannst du jederzeit ausschalten.",
                    "Ideas of your own? “Build in the book” has quests, merchants, enemies and more. Your game stays as it is. You can switch the mod off at any time."
                ),
                "weiterda",
                T.X("Du warst bei Frage {0} von 6. Es geht genau dort weiter.", "You were at question {0} of 6. You carry on right there."),
                "fertigda",
                T.X(
                    "Deine Quest „{0}“ ist gebaut. Du kannst sie spielen oder ausbauen.",
                    "Your quest “{0}” is built. You can play it or extend it."
                ),
                "w1",
                T.X("Wer gibt die Quest?", "Who gives the quest?"),
                "w2",
                T.X("Wo steht die Person?", "Where is this person?"),
                "w3",
                T.X("Was soll der Held tun?", "What should the hero do?"),
                "w4",
                T.X("Was sagt die Person?", "What do they say?"),
                "w5",
                T.X("Was gibt es dafür?", "What is the reward?"),
                "w6",
                T.X("Wie heißt deine Quest?", "What is your quest called?"),
                "w7",
                T.X("Deine Quest ist fertig", "Your quest is ready"),
                "w8",
                T.X("Und jetzt?", "What next?"),
                "weiter",
                T.X("Weiter", "Next"),
                "zurueck",
                T.X("Zurück", "Back"),
                "spaeter",
                T.X("Später weiter", "Later"),
                "belohnung",
                T.X("Belohnung", "Reward"),
                "imbuch",
                T.X("So steht sie im Questbuch", "In the quest book"),
                "schliessen",
                T.X("Zuklappen", "Close"),
                "fertig",
                T.X("Fertig", "Done"),
                "frage",
                T.X("Frage {0} von 6", "Question {0} of 6"),
                "name",
                T.X("Name", "Name"),
                "andere",
                T.X("Jemand anderes", "Someone else"),
                "stelle",
                T.X("Eine andere Stelle", "Another spot"),
                "suchen",
                T.X("Name", "Name"),
                "nichts",
                T.X("Nichts gefunden. Versuch ein kürzeres Wort.", "Nothing found. Try a shorter word."),
                "keins",
                T.X("Kein Gegenstand", "No item"),
                "gegner",
                T.X("Andere Gegner", "Other enemies"),
                "anderding",
                T.X("Etwas anderes", "Something else"),
                "andersboss",
                T.X("Ein anderer Boss", "Another boss"),
                "empfang",
                T.X("Jemand anderes", "Someone else"),
                "wieviele",
                T.X("Wie viele", "How many"),
                "bossname",
                T.X("Name", "Name"),
                "schwer",
                T.X("Für einen neuen Helden kann das zu schwer sein.", "This may be too hard for a new hero."),
                "karte",
                T.X("Klick auf einen Weg oder eine Wiese.", "Click on a path or a meadow."),
                "bitte",
                T.X("Zuerst", "At first"),
                "antwort",
                T.X("Darauf sagt {0}", "{0} replies"),
                "dank",
                T.X("Zum Schluss", "In the end"),
                "gold",
                "Gold",
                "stufe",
                T.X("Stufe", "level"),
                "mehr",
                T.X("Mehr", "More"),
                "weniger",
                T.X("Weniger", "Less"),
                "erfahrung",
                T.X("Erfahrung", "Experience"),
                "ding",
                T.X("Gegenstand", "Item"),
                "eigenertitel",
                T.X("Oder dein eigener Titel", "Or a title of your own"),
                "titelhilfe",
                T.X("So heißt auch dein Mod.", "Your mod gets the same name."),
                "ja",
                T.X("Ich mache das", "I will do it"),
                "nein",
                T.X("Später vielleicht", "Maybe later"),
                "gern",
                T.X("Gern geschehen", "You are welcome"),
                "leer",
                T.X("Hier fehlt noch etwas.", "Something is missing here."),
                "mit",
                T.X("Mit", "With"),
                "menue",
                T.X("Neuen Helden anfangen", "Start a new hero"),
                "los",
                T.X("Ausprobieren", "Try it"),
                "neuladen",
                T.X("Im Spiel neu laden", "Reload in the game"),
                "daneben",
                T.X(
                    "Sacred startet, und dein Held steht gleich neben {0}. Klick auf die Figur mit dem Zeichen über dem Kopf.",
                    "Sacred starts, and your hero stands right next to {0}. Click on the figure with the sign above its head."
                ),
                "sicher",
                T.X("Deine Spielstände werden vorher gesichert.", "Your saves are backed up first."),
                "ohneheld",
                T.X(
                    "Du hast noch keinen Helden. Fang im Spiel einen neuen an, dann bringe ich ihn zu {0}.",
                    "You have no hero yet. Start a new one in the game and I will take him to {0}."
                ),
                "imspiel",
                T.X(
                    "Sacred läuft gerade. Speichere und beende es, dann kannst du deine Quest hier starten.",
                    "Sacred is running. Save and quit, then you can start your quest here."
                ),
                "imspielda",
                T.X("Sacred läuft schon. Deine Änderungen kommen sofort hinein.", "Sacred is already running. Your changes go in at once."),
                "startet",
                T.X("Sacred startet gleich mit deinem Helden.", "Sacred starts with your hero."),
                "startetmenue",
                T.X(
                    "Sacred startet. Fang einen neuen Helden an oder lade einen Spielstand.",
                    "Sacred starts. Begin a new hero or load a save."
                ),
                "geht",
                T.X("Der Mod kommt ins Spiel, Sacred startet …", "The mod goes into the game, Sacred starts …"),
                "d1",
                T.X("Noch eine Aufgabe", "One more task"),
                "d1t",
                T.X("Vor dem Ende sind noch Gegner im Weg.", "More enemies stand in the way before the end."),
                "d2",
                T.X("Ein Boss dazu", "Add a boss"),
                "d2t",
                T.X("Ein großer Gegner mit eigenem Namen.", "A big enemy with a name of his own."),
                "d3",
                T.X("An Freunde weitergeben", "Share with friends"),
                "d3t",
                T.X("Als Text für Discord oder als Datei.", "As text for Discord or as a file."),
                "d4",
                T.X("Alles selbst ändern", "Change everything yourself"),
                "d4t",
                T.X("Öffnet deine Quest im Mod-Baukasten.", "Opens your quest in the mod builder."),
                "nochmal",
                T.X("Noch einmal spielen", "Play again"),
                "neue",
                T.X("Noch eine Quest", "Another quest"),
                "fremd",
                T.X("Du hast sie im Baukasten weitergebaut.", "You went on with it in the builder."),
                "ansehen",
                T.X("Seiten noch einmal durchgehen", "Go through the pages again")
            );
    }
}
