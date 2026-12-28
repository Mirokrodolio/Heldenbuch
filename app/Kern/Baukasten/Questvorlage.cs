using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Baukasten
{
    using Zeile = Dictionary<string, string>;

    static class Questvorlage
    {
        static Feld Id => Feld.T("id", "", "", "", 8);

        static IEnumerable<Feld> Zwei(Feld f)
        {
            yield return f;
            var e =
                f.Art == Feldart.Mehrzeilig
                    ? Feld.M(f.Id + "_en", f.Name, f.Hilfe, "", f.Laenge)
                    : Feld.T(f.Id + "_en", f.Name, f.Hilfe, "", f.Laenge);
            e.Englisch = true;
            e.Bei = f.Bei;
            yield return e;
        }

        static Feld[] Alle(params object[] f) => f.SelectMany(x => x is Feld e ? new[] { e } : (IEnumerable<Feld>)x).ToArray();

        static IEnumerable<Feld> Antwort(int n) =>
            Zwei(
                    Feld.T("a" + n, T.X("Antwort ", "Answer ") + n, T.X("Der Knopf im Gespräch.", "The button in the talk."), "", 40)
                        .NurBei("reden")
                )
                .Concat(Zwei(Feld.M("a" + n + "_sagt", T.X("Darauf sagt die Person", "The person replies"), "", "", 400).NurBei("reden")))
                .Concat(
                    new[]
                    {
                        Feld.T("a" + n + "_dann", T.X("Danach", "Then"), "", "weiter", 8).NurBei("reden"),
                        Feld.Z("a" + n + "_gold", T.X("Gold dafür", "Gold for it"), "", 0, 0, 1000000, 50).NurBei("reden"),
                    }
                );

        public static Vorlage Neu() =>
            new Vorlage
            {
                Id = "quest",
                Gruppe = "leute",
                Bild = "quest",
                Titel = "Quest",
                Lua = QuestLua.Haupt,
                Satz = T.X(
                    "Mehrere Schritte hintereinander: reden, kämpfen, suchen, bringen. Steht im Questbuch und auf der Karte.",
                    "Several steps in a row: talk, fight, search, bring. Shown in the quest book and on the map."
                ),
                Ergebnis = T.X(
                    "Geh zum ersten Schritt. Das Questbuch öffnest du mit L, die Karte mit M.",
                    "Go to the first step. L opens the quest book, M the map."
                ),
                Felder = Alle(
                    Zwei(
                        Feld.T(
                            "titel",
                            T.X("Titel der Quest", "Title of the quest"),
                            T.X("So heißt sie im Questbuch.", "Its name in the quest book."),
                            T.X("Wolfsplage", "Wolf trouble"),
                            30
                        )
                    ),
                    Feld.Z("gold", "Gold", "", 500, 0, 1000000, 100),
                    Feld.Z("erfahrung", T.X("Erfahrung", "Experience"), "", 1000, 0, 100000000, 500),
                    Feld.G("ding", T.X("Gegenstand", "Item"), T.X("Kommt in den Rucksack.", "Goes into the backpack.")),
                    Zwei(
                        Feld.M(
                            "schluss",
                            T.X("Letzter Satz im Questbuch", "Last sentence in the quest book"),
                            T.X("So endet die Geschichte.", "This is how the story ends."),
                            "",
                            400
                        )
                    ),
                    Feld.L(
                        "leute",
                        T.X("Personen", "People"),
                        "",
                        T.X("Person", "Person"),
                        10,
                        Alle(
                            Id,
                            Zwei(Feld.T("name", "Name", T.X("Steht über ihrem Kopf.", "Shown above their head."), "", 40)),
                            Feld.K("aussehen", T.X("Aussehen", "Look"), "", 640, Vorlagen.Leute),
                            Feld.O("ort", T.X("Wo sie steht", "Where they stand"), ""),
                            Zwei(Feld.M("sonst", T.X("Wenn nichts anliegt, sagt sie", "What they say otherwise"), "", "", 300)),
                            Zwei(Feld.M("danach", T.X("Nach der Quest sagt sie", "What they say after the quest"), "", "", 300))
                        )
                    ),
                    Feld.L(
                        "schritte",
                        T.X("Ablauf", "Steps"),
                        "",
                        T.X("Schritt", "Step"),
                        20,
                        Alle(
                            Id,
                            Feld.W(
                                "art",
                                T.X("Art", "Kind"),
                                "",
                                "reden",
                                "reden",
                                T.X("Mit jemandem reden", "Talk to someone"),
                                "besiegen",
                                T.X("Gegner besiegen", "Beat enemies"),
                                "bringen",
                                T.X("Etwas bringen", "Bring something"),
                                "gehen",
                                T.X("An einen Ort gehen", "Go to a place"),
                                "boss",
                                T.X("Einen Boss besiegen", "Beat a boss")
                            ),
                            Feld.T("wer", T.X("Mit wem", "With whom"), "", "", 8).NurBei("reden,bringen"),
                            Feld.G("ding", T.X("Gegenstand", "Item"), "", 0, true).NurBei("bringen"),
                            Feld.K("kreatur", T.X("Kreatur", "Creature"), "", 512, Vorlagen.Gegner).NurBei("besiegen,boss"),
                            Feld.Z("anzahl", T.X("Wie viele", "How many"), "", 1, 1, 200).NurBei("besiegen,bringen"),
                            Feld.W(
                                    "wo",
                                    T.X("Wo", "Where"),
                                    "",
                                    "hier",
                                    "hier",
                                    T.X("an einem Ort", "at one place"),
                                    "ueberall",
                                    T.X("überall in der Welt", "anywhere in the world")
                                )
                                .NurBei("besiegen"),
                            Feld.S(
                                    "liegt",
                                    T.X("Der Gegenstand liegt irgendwo", "The item lies somewhere"),
                                    T.X("Aus: Der Spieler muss ihn selbst auftreiben.", "Off: the player has to get hold of it."),
                                    true
                                )
                                .NurBei("bringen"),
                            Feld.O("ort", T.X("Ort", "Place"), "", false).NurBei("besiegen,bringen,gehen,boss"),
                            Feld.Z("weite", T.X("Wie nah heran", "How close"), T.X("In Schritten.", "In paces."), 8, 2, 60).NurBei("gehen"),
                            Zwei(Feld.T("name", T.X("Name des Bosses", "Name of the boss"), "", "", 40).NurBei("boss")),
                            Feld.Z("stufe", T.X("Stufe", "Level"), T.X("0 = passend zum Helden.", "0 = fits the hero."), 0, 0, 250)
                                .NurBei("besiegen,boss"),
                            Feld.Z("leben", T.X("Leben", "Health"), "", 5, 1, 100, 1, "×").NurBei("boss"),
                            Feld.Z("schaden", T.X("Schaden", "Damage"), "", 1.5, 0.5, 20, 0.5, "×").NurBei("boss"),
                            Feld.Z("groesse", T.X("Größe", "Size"), "", 1.3, 0.5, 3, 0.1, "×").NurBei("boss"),
                            Zwei(Feld.T("ruf", T.X("Kampfruf", "Battle cry"), "", "", 90).NurBei("boss")),
                            Feld.Z("gefolge", T.X("Gefolge", "Guards"), "", 0, 0, 6).NurBei("boss"),
                            Feld.K("gefolge_art", T.X("Gefolge: Kreatur", "Guards: creature"), "", 85, Vorlagen.Gegner).NurBei("boss"),
                            Zwei(Feld.M("text", T.X("Das sagt die Person", "What the person says"), "", "", 400).NurBei("reden,bringen")),
                            Antwort(1),
                            Antwort(2),
                            Antwort(3),
                            Zwei(Feld.T("knopf", T.X("Knopf zum Geben", "Button to hand it over"), "", "", 40).NurBei("bringen")),
                            Zwei(Feld.M("dank", T.X("Dank dafür", "Thanks for it"), "", "", 400).NurBei("bringen")),
                            Zwei(Feld.M("ankunft", T.X("Meldung bei der Ankunft", "Message on arrival"), "", "", 160).NurBei("gehen")),
                            Zwei(
                                Feld.M(
                                    "aufgabe",
                                    T.X("Satz im Questbuch", "Sentence in the quest book"),
                                    T.X("Leer lassen, dann steht dort eine kurze Fassung.", "Leave empty for a short version."),
                                    "",
                                    400
                                )
                            ),
                            Feld.T("danach", T.X("Danach", "Then"), "", "weiter", 8).NurBei("besiegen,bringen,gehen,boss")
                        )
                    )
                ),
                Fuellen = Fuellen,
                Anfang = Anfang,
            };

        static string G(Zeile z, string f) => z.TryGetValue(f, out var s) ? (s ?? "").Trim() : "";

        static string G(Werte w, string f) => w[f].Trim();

        static double Z(Zeile z, string f, double sonst) =>
            double.TryParse(G(z, f).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : sonst;

        static bool Hat(Zeile z, string f) => G(z, f) != "" || G(z, f + "_en") != "";

        static readonly string[] Worte = { "weiter", "bleib", "sieg", "ende" };

        static bool Zielort(Zeile z) =>
            G(z, "art") == "gehen"
            || G(z, "art") == "boss"
            || G(z, "art") == "besiegen" && G(z, "wo") != "ueberall"
            || G(z, "art") == "bringen" && G(z, "liegt") == "1";

        public static void Pruefe(Werte w, List<Hinweis> h)
        {
            var leute = w.Liste("leute");
            var schritte = w.Liste("schritte");
            void M(string feld, string de, string en) => h.Add(new Hinweis { Feld = feld, Text = T.X(de, en) });
            if (G(w, "titel") == "" && G(w, "titel_en") == "")
                M("titel", "Der Titel fehlt.", "The title is missing.");
            if (schritte.Count == 0)
                M("schritte", "Deine Quest braucht mindestens einen Schritt.", "Your quest needs at least one step.");
            int n = 0;
            foreach (var p in leute)
            {
                n++;
                if (!Hat(p, "name"))
                    M("leute#" + n + ".name", "Der Name fehlt.", "The name is missing.");
            }
            n = 0;
            var ids = new HashSet<string>(schritte.Select(s => G(s, "id")));

            for (int i = 0; i < schritte.Count; i++)
            {
                int j = i,
                    weiter = 0;
                while (j >= 0 && j < schritte.Count && G(schritte[j], "art") == "gehen" && weiter++ <= schritte.Count)
                {
                    var z = G(schritte[j], "danach");
                    j = z == "" || z == "weiter" ? j + 1 : schritte.FindIndex(s => G(s, "id") == z);
                }
                if (weiter > schritte.Count)
                {
                    M(
                        "schritte#" + (i + 1) + ".danach",
                        "Diese Wege führen im Kreis, ohne Ende. Wähle bei „Danach“ etwas anderes.",
                        "These walks lead in a circle without an end. Pick something else under “Then”."
                    );
                    break;
                }
            }
            foreach (var s in schritte)
            {
                string wo = "schritte#" + ++n + ".",
                    art = G(s, "art");
                void Ziel(string feld)
                {
                    var z = G(s, feld);
                    if (z != "" && !Worte.Contains(z) && !ids.Contains(z))
                        M(wo + feld, "Dieser Schritt ist nicht mehr da. Wähle einen anderen.", "This step is gone. Pick another one.");
                }
                if ((art == "reden" || art == "bringen") && !leute.Any(p => G(p, "id") == G(s, "wer") && G(p, "id") != ""))
                    M(wo + "wer", "Mit wem?", "With whom?");
                if ((art == "reden" || art == "bringen") && !Hat(s, "text"))
                    M(wo + "text", "Was sagt die Person?", "What does the person say?");
                if (art == "boss" && !Hat(s, "name"))
                    M(wo + "name", "Der Name fehlt.", "The name is missing.");
                if (Zielort(s) && G(s, "ort") == "")
                    M(wo + "ort", "Der Ort fehlt.", "The place is missing.");
                if (art == "besiegen" && G(s, "wo") != "ueberall" && Z(s, "anzahl", 1) > 15)
                    M(wo + "anzahl", "An einem Ort höchstens 15.", "At one place at most 15.");
                if (art != "reden")
                {
                    Ziel("danach");
                    continue;
                }
                var da = new[] { 1, 2, 3 }.Where(i => Hat(s, "a" + i)).ToList();
                double platz = da.Count >= 3 ? 26 : 40;
                foreach (int i in da)
                {
                    Ziel("a" + i + "_dann");
                    foreach (var f in new[] { "a" + i, "a" + i + "_en" })
                        if (Bauer.Breite(G(s, f)) > platz)
                            M(
                                wo + f,
                                "Bei drei Antworten ist diese zu lang. Kürze sie um etwa "
                                    + Math.Ceiling(Bauer.Breite(G(s, f)) - platz)
                                    + " Zeichen.",
                                "With three answers this one is too long. Shorten it by about "
                                    + Math.Ceiling(Bauer.Breite(G(s, f)) - platz)
                                    + " characters."
                            );
                }
                if (da.Count > 0 && da.All(i => G(s, "a" + i + "_dann") == "bleib"))
                    M(wo + "a" + da[0] + "_dann", "Eine Antwort muss weiterführen.", "One answer has to lead on.");
            }
        }

        public static List<int> Nie(Werte w)
        {
            var l = w.Liste("schritte");
            var da = new HashSet<int>();
            void Geh(int i)
            {
                if (i < 0 || i >= l.Count || !da.Add(i))
                    return;
                foreach (var z in Wege(l[i]))
                    if (z == "weiter")
                        Geh(i + 1);
                    else if (!Worte.Contains(z))
                        Geh(l.FindIndex(s => G(s, "id") == z));
            }
            Geh(0);
            return Enumerable.Range(0, l.Count).Where(i => !da.Contains(i)).Select(i => i + 1).ToList();
        }

        static IEnumerable<string> Wege(Zeile s)
        {
            string W(string x) => x == "" ? "weiter" : x;
            if (G(s, "art") != "reden")
                return new[] { W(G(s, "danach")) };
            var a = new[] { 1, 2, 3 }.Where(i => Hat(s, "a" + i)).Select(i => W(G(s, "a" + i + "_dann"))).ToList();
            return a.Count == 0 ? new List<string> { "weiter" } : a;
        }

        public static void Ersatz(Werte k, Hinweis h, Match m)
        {
            var z = k.Liste(m.Groups[1].Value)[int.Parse(m.Groups[2].Value) - 1];
            string f = m.Groups[3].Value;
            bool leute = m.Groups[1].Value == "leute";
            if (f == "ort")
                z[f] = "163749, 152336, 0";
            else if (f == "wer")
            {
                if (k.Liste("leute").Count == 0)
                    k.Liste("leute")
                        .Add(
                            new Zeile
                            {
                                ["id"] = "p0",
                                ["name"] = "...",
                                ["aussehen"] = "640",
                                ["ort"] = "163749, 152336, 0",
                            }
                        );
                z[f] = G(k.Liste("leute")[0], "id");
            }
            else if (f == "ding")
                z[f] = "5145";
            else if (f == "kreatur" || f.EndsWith("_art"))
                z[f] = "38";
            else if (f == "aussehen")
                z[f] = "640";
            else if (f.EndsWith("dann") || f == "danach" && !leute)
                z[f] = "weiter";
            else if (f == "anzahl")
                z[f] = "1";
            else if (f == "art")
                z[f] = "reden";
            else if (Regex.IsMatch(f, "^a[123](_en)?$"))
                z[f] = Kurz(G(z, f), 20);
            else if (new[] { "stufe", "leben", "schaden", "groesse", "gefolge", "weite" }.Contains(f) || f.EndsWith("_gold"))
                z[f] = "1";
            else
                z[f] = "...";
        }

        static string Kurz(string s, int n) => s.Length > n ? s.Substring(0, n) : s;

        static Zeile Person(string id, string name, int aussehen, string sonst, string danach) =>
            new Zeile
            {
                ["id"] = id,
                ["name"] = name,
                ["aussehen"] = aussehen.ToString(),
                ["sonst"] = sonst,
                ["danach"] = danach,
            };

        internal static Zeile Schritt(string id, string art, params string[] paare)
        {
            var z = Bauer.NeueZeile(Neu().Felder.First(f => f.Id == "schritte"));
            z["id"] = id;
            z["art"] = art;
            for (int i = 0; i + 1 < paare.Length; i += 2)
                z[paare[i]] = paare[i + 1];
            return z;
        }

        static void Anfang(Werte w)
        {
            var p = Bauer.NeueZeile(Neu().Felder.First(f => f.Id == "leute"));
            p["id"] = "p1";
            p["name"] = T.X("Bauer Enno", "Farmer Enno");
            p["sonst"] = T.X("Pass auf dich auf.", "Take care.");
            p["danach"] = T.X("Schön, dich zu sehen. Den Schafen geht es gut.", "Good to see you. The sheep are fine.");
            w.Liste("leute").Add(p);
            var l = w.Liste("schritte");
            l.Add(
                Schritt(
                    "s1",
                    "reden",
                    "wer",
                    "p1",
                    "text",
                    T.X("Die Wölfe reißen meine Schafe. Hilfst du mir?", "The wolves take my sheep. Will you help me?"),
                    "a1",
                    T.X("Ich mache das", "I will do it"),
                    "a2",
                    T.X("Später vielleicht", "Maybe later"),
                    "a2_dann",
                    "bleib"
                )
            );
            l.Add(Schritt("s2", "besiegen", "kreatur", "512", "anzahl", "4"));
            l.Add(
                Schritt(
                    "s3",
                    "reden",
                    "wer",
                    "p1",
                    "text",
                    T.X("Endlich Ruhe auf der Weide! Das hast du dir verdient.", "Peace on the pasture at last! You have earned this."),
                    "a1",
                    T.X("Gern geschehen", "You are welcome")
                )
            );
        }

        public static void AusAlt(Bauer.Projekt p)
        {
            var w = p.Werte;
            if (w.Listen.ContainsKey("schritte"))
                return;
            string e = p.Deutsch ? "" : "_en";
            bool de = p.Deutsch;
            string A(string f) => w[f];
            var neu = Bauer.Vorgaben(Neu());
            foreach (var f in new[] { "modname", "autor", "gold", "ding" })
                neu[f] = A(f);
            neu["titel"] = "";
            neu["titel" + e] = A("titel");
            neu["erfahrung"] = "0";
            neu.Liste("leute")
                .Add(
                    new Zeile
                    {
                        ["id"] = "person",
                        ["name" + e] = A("name"),
                        ["aussehen"] = A("aussehen"),
                        ["ort"] = A("ort"),
                        ["danach" + e] = A("danach"),
                    }
                );
            var l = neu.Liste("schritte");
            l.Add(
                Schritt(
                    "s1",
                    "reden",
                    "wer",
                    "person",
                    "text" + e,
                    A("auftrag"),
                    "a1" + e,
                    de ? "Ich mache das" : "I will do it",
                    "a2" + e,
                    de ? "Leb wohl" : "Farewell",
                    "a2_dann",
                    "bleib"
                )
            );
            l.Add(Schritt("s2", "besiegen", "kreatur", A("kreatur"), "anzahl", A("anzahl"), "wo", "ueberall"));
            l.Add(Schritt("s3", "reden", "wer", "person", "text" + e, A("dank"), "a1" + e, de ? "Belohnung nehmen" : "Take the reward"));
            foreach (var z in neu.Liste("leute"))
            foreach (var u in Neu().Felder.First(f => f.Id == "leute").Unterfelder)
                if (!z.ContainsKey(u.Id))
                    z[u.Id] = "";
            p.Werte = neu;
        }

        public static void Kennungen(Werte w)
        {
            foreach (var liste in new[] { "leute", "schritte" })
            {
                var l = w.Liste(liste);
                var neu = new Dictionary<string, string>();
                foreach (var z in l)
                {
                    var id = G(z, "id");
                    if (Regex.IsMatch(id, @"\A[a-z0-9]{1,8}\z") && !Worte.Contains(id))
                        continue;
                    if (id == "" || !neu.TryGetValue(id, out var n))
                    {
                        int i = 1;
                        do n = (liste == "leute" ? "p" : "s") + i++;
                        while (neu.ContainsValue(n) || w.Liste("leute").Concat(w.Liste("schritte")).Any(q => G(q, "id") == n));
                        if (id != "" && !Worte.Contains(id))
                            neu[id] = n;
                    }
                    z["id"] = n;
                }
                if (neu.Count > 0)
                    foreach (var z in w.Liste("schritte"))
                    foreach (var f in liste == "leute" ? new[] { "wer" } : new[] { "danach", "a1_dann", "a2_dann", "a3_dann" })
                        if (neu.TryGetValue(G(z, f), out var n))
                            z[f] = n;
            }
        }

        public static string Satz(Zeile s, Werte w, Spieldaten d, bool de)
        {
            string X(string a, string b) => de ? a : b;
            string N(Zeile z, string f)
            {
                var a = G(z, de ? f : f + "_en");
                return a != "" ? a : G(z, de ? f + "_en" : f);
            }
            string K(string f) =>
                int.TryParse(G(s, f), out int i) && d?.Kreatur(i) is Eintrag e && e.HatName ? e.Name : X("Gegner", "enemy");
            string D() => int.TryParse(G(s, "ding"), out int i) && d?.Gegenstand(i) is Eintrag e ? e.Name : X("den Gegenstand", "the item");
            var p = w.Liste("leute").FirstOrDefault(q => G(q, "id") == G(s, "wer"));
            string wer = p == null ? "…" : N(p, "name");
            int n = (int)Z(s, "anzahl", 1);
            string mal = n > 1 ? n + " × " : "";
            switch (G(s, "art"))
            {
                case "besiegen":
                    return X("Besiege: ", "Beat: ") + mal + K("kreatur");
                case "boss":
                    return X("Besiege: ", "Beat: ") + (Hat(s, "name") ? N(s, "name") : "…");
                case "bringen":
                    return (G(s, "liegt") == "1" ? X("Suche: ", "Find: ") : X("Besorge: ", "Get: "))
                        + mal
                        + D()
                        + X(". Bring es zu: ", ". Take it to: ")
                        + wer;
                case "gehen":
                    return X("Geh zur markierten Stelle", "Go to the marked spot");
                default:
                    return X("Rede mit: ", "Talk to: ") + wer;
            }
        }

        static void Fuellen(Bau b)
        {
            var w = b.W;
            int nr = Skriptsatz.Nummer(b.Id);
            var leute = w.Liste("leute");
            var schritte = w.Liste("schritte");

            bool Voll(string e) =>
                (
                    w
                        .Einzeln.Where(x => x.Key == "titel" + e || x.Key == "schluss" + e)
                        .Select(x => x.Value)
                        .Concat(leute.Select(z => G(z, "name" + e)))
                        .Concat(
                            schritte.SelectMany(z =>
                            {
                                string art = G(z, "art");
                                return new[]
                                {
                                    art == "reden" || art == "bringen" ? G(z, "text" + e) : "",
                                    art == "reden" ? G(z, "a1" + e) : "",
                                    art == "boss" ? G(z, "name" + e) : "",
                                };
                            })
                        )
                ).Any(x => (x ?? "").Trim() != "");
            bool en = Voll("_en"),
                de = Voll("") || !en;
            var sprachen = de && en ? new[] { "de", "en" } : new[] { de ? "de" : "en" };
            string T2(string a, string c)
            {
                a = a ?? "";
                c = c ?? "";
                if (a == "")
                    a = c;
                if (c == "")
                    c = a;
                return !(de && en) || a == c ? Lua.Str(de ? a : c) : "{de = " + Lua.Str(a) + ", en = " + Lua.Str(c) + "}";
            }
            string Te(Zeile z, string f) => T2(G(z, f), G(z, f + "_en"));
            string Tw(string f) => T2(G(w, f), G(w, f + "_en"));
            string Platz(string o)
            {
                var p = Ort.Lies(o);
                return "{x = " + p.X + ", y = " + p.Y + ", layer = " + p.Ebene + "}";
            }
            string Zl(Zeile z, string f, double sonst) => Lua.Zahl(Z(z, f, sonst));
            string Komm(string s) => "    -- " + Lua.Kommentar(s);
            string Aufgabe(Zeile s, bool d)
            {
                var a = G(s, d ? "aufgabe" : "aufgabe_en");
                if (a == "" && !(de && en))
                    a = G(s, d ? "aufgabe_en" : "aufgabe");
                return a != "" ? a : Satz(s, w, b.D, d);
            }

            var q = new StringBuilder();
            void P(string z) => q.Append(z).Append('\n');
            foreach (var p in leute)
            {
                P("{key = " + Lua.Str(G(p, "id")) + ", look = " + Bau.Nr(G(p, "aussehen")) + "," + Komm(b.KreaturName(G(p, "aussehen"))));
                P("    name = " + Te(p, "name") + ",");
                P("    place = " + Platz(G(p, "ort")) + ",");
                if (Hat(p, "sonst"))
                    P("    idle = " + Te(p, "sonst") + ",");
                if (Hat(p, "danach"))
                    P("    after = " + Te(p, "danach") + ",");
                P("},");
            }
            b.E["leute"] = q.ToString().TrimEnd('\n');
            q.Clear();
            int n = 0;
            foreach (var s in schritte)
            {
                string art = G(s, "art"),
                    dann = G(s, "danach");
                P("-- " + b.X("Schritt ", "Step ") + ++n + ": " + Lua.Kommentar(Satz(s, w, b.D, b.De)));
                string kind =
                    art == "besiegen" ? "kill"
                    : art == "bringen" ? "bring"
                    : art == "gehen" ? "go"
                    : art == "boss" ? "boss"
                    : "talk";
                P("{key = " + Lua.Str(G(s, "id")) + ", kind = '" + kind + "',");
                P("    task = " + T2(de ? Aufgabe(s, true) : "", en ? Aufgabe(s, false) : "") + ",");
                if (Hat(s, "aufgabe"))
                    P("    short = " + T2(de ? Satz(s, w, b.D, true) : "", en ? Satz(s, w, b.D, false) : "") + ",");
                if (Zielort(s))
                    P("    place = " + Platz(G(s, "ort")) + ",");
                if (kind == "talk" || kind == "bring")
                {
                    P("    who = " + Lua.Str(G(s, "wer")) + ",");
                    P("    text = " + Te(s, "text") + ",");
                }
                if (kind == "talk")
                {
                    var a = new[] { 1, 2, 3 }.Where(i => Hat(s, "a" + i)).ToList();
                    P("    answers = {");
                    if (a.Count == 0)
                        P("        {text = " + T2(de ? "Weiter" : "", en ? "Go on" : "") + "},");
                    foreach (int i in a)
                    {
                        string z = "        {text = " + Te(s, "a" + i),
                            wo = G(s, "a" + i + "_dann");
                        if (wo != "" && wo != "weiter")
                            z += ", go = " + Lua.Str(Wohin(wo));
                        if (Z(s, "a" + i + "_gold", 0) > 0)
                            z += ", gold = " + Zl(s, "a" + i + "_gold", 0);
                        if (Hat(s, "a" + i + "_sagt"))
                        {
                            P(z + ",");
                            z = "            reply = " + Te(s, "a" + i + "_sagt");
                        }
                        P(z + "},");
                    }
                    P("    },");
                }
                if (kind == "bring")
                {
                    P("    item = " + Bau.Nr(G(s, "ding")) + ", amount = " + Zl(s, "anzahl", 1) + "," + Komm(b.DingName(G(s, "ding"))));
                    P("    button = " + (Hat(s, "knopf") ? Te(s, "knopf") : T2(de ? "Hier, bitte" : "", en ? "Here you are" : "")) + ",");
                    if (Hat(s, "dank"))
                        P("    thanks = " + Te(s, "dank") + ",");
                }
                if (kind == "kill")
                {
                    P(
                        "    creature = "
                            + Bau.Nr(G(s, "kreatur"))
                            + ", amount = "
                            + Zl(s, "anzahl", 1)
                            + ", level = "
                            + Zl(s, "stufe", 0)
                            + ","
                            + Komm(b.KreaturName(G(s, "kreatur")))
                    );
                    if (!Zielort(s))
                        P("    counts = {" + string.Join(", ", b.Arten(G(s, "kreatur")).Select(i => "[" + i + "] = true")) + "},");
                }
                if (kind == "go")
                {
                    P("    range = " + Zl(s, "weite", 8) + ",");
                    if (Hat(s, "ankunft"))
                        P("    text = " + Te(s, "ankunft") + ",");
                }
                if (kind == "boss")
                {
                    P(
                        "    creature = "
                            + Bau.Nr(G(s, "kreatur"))
                            + ", level = "
                            + Zl(s, "stufe", 0)
                            + ", health = "
                            + Zl(s, "leben", 5)
                            + ", damage = "
                            + Zl(s, "schaden", 1.5)
                            + ", size = "
                            + Zl(s, "groesse", 1)
                            + ","
                            + Komm(b.KreaturName(G(s, "kreatur")))
                    );
                    P("    name = " + Te(s, "name") + ",");
                    if (Hat(s, "ruf"))
                        P("    shout = " + Te(s, "ruf") + ",");
                    if (Z(s, "gefolge", 0) > 0)
                        P(
                            "    guards = {creature = "
                                + Bau.Nr(G(s, "gefolge_art"))
                                + ", amount = "
                                + Zl(s, "gefolge", 0)
                                + "},"
                                + Komm(b.KreaturName(G(s, "gefolge_art")))
                        );
                }
                if (kind != "talk" && dann != "" && dann != "weiter")
                    P("    go = " + Lua.Str(Wohin(dann)) + ",");
                P("},");
            }
            b.E["schritte"] = q.ToString().TrimEnd('\n');
            b.E["nummer"] = nr.ToString();
            b.E["titel"] = Tw("titel");
            b.E["sprache"] =
                de && en ? "'auto'"
                : de ? "'de'"
                : "'en'";
            b.Zahl("gold", "gold");
            b.Zahl("erfahrung", "erfahrung");
            b.Ding("ding", "ding");
            var titel = G(w, "titel") != "" ? G(w, "titel") : G(w, "titel_en");
            b.E["kopf"] = b.X("Eine Quest: ", "A quest: ") + Lua.Kommentar(titel);
            b.Dateien["schnellladen.lua"] = Platzvorlage.Schnellladen();
            b.Dateien["ablauf.lua"] = Lua.Baue(QuestLua.Ablauf, b.E, VorlagenLua.Teile, b.De);
            b.Einstellungen =
                "    settings = {\n        {id = 'line', type = 'bool', label = "
                + Lua.Str(b.X("Aufgabe am linken Rand zeigen", "Show the task at the left edge"))
                + ", default = true},\n    },\n";

            string V = "bk" + nr + "_",
                X = "BK" + nr + "_";
            var fn = new List<KeyValuePair<string, byte[][]>>();
            var texte = new Dictionary<string, string>();
            void F(string name, params byte[][] befehle) => fn.Add(new KeyValuePair<string, byte[][]>(name, befehle));
            Ort Person(Zeile s)
            {
                if (G(s, "art") != "reden" && G(s, "art") != "bringen")
                    return null;
                var p = leute.FirstOrDefault(z => G(z, "id") == G(s, "wer"));
                return p == null ? null : Ort.Lies(G(p, "ort"));
            }
            F("QIS_OnSetUp" + nr, Skriptsatz.Nichts());
            F("QIS_Trigger" + nr, Skriptsatz.Nichts());
            F("QIS_OnEnter" + nr, Skriptsatz.Nebenquest(), Skriptsatz.Meldung("17642"));
            F("QIS_OnExit" + nr, Skriptsatz.Meldung("17643"));
            F("QIS_OnLose" + nr, Skriptsatz.Nichts());
            F(V + "an", Skriptsatz.Einrichten(nr));
            foreach (var sp in sprachen)
            {
                bool d = sp == "de";
                string Nimm(string f)
                {
                    var a = G(w, d ? f : f + "_en");
                    return a != "" ? a : G(w, d ? f + "_en" : f);
                }
                void Text(string k, string t) => texte[X + k + "_" + sp.ToUpperInvariant()] = t;
                string R(string k) => X + k + "_" + sp.ToUpperInvariant();
                Text("TITEL", Nimm("titel"));
                F(V + "titel_" + sp, Skriptsatz.Buch(nr, 0, R("TITEL")));
                foreach (var s in schritte)
                {
                    var k = G(s, "id").ToUpperInvariant();
                    Text(k, Aufgabe(s, d));
                    F(
                        V + G(s, "id") + "_" + sp,
                        Skriptsatz.Buch(nr, 1, R(k)),
                        Skriptsatz.Pfeil(nr, Zielort(s) ? Ort.Lies(G(s, "ort")) : Person(s))
                    );
                }
                Text(
                    "SIEG",
                    Nimm("schluss") != "" ? Nimm("schluss")
                        : d ? "Geschafft."
                        : "Done."
                );
                F(V + "sieg_" + sp, Skriptsatz.Pfeil(nr, null), Skriptsatz.Buch(nr, 1, R("SIEG")), Skriptsatz.Erledigt());
                Text("ENDE", d ? "Daraus ist nichts geworden." : "Nothing came of it.");
                F(V + "ende_" + sp, Skriptsatz.Pfeil(nr, null), Skriptsatz.Buch(nr, 1, R("ENDE")), Skriptsatz.Verloren());
            }
            foreach (var s in schritte.Where(s => G(s, "art") == "bringen" && Zielort(s)))
                F(V + G(s, "id") + "_hin", Skriptsatz.Pfeil(nr, Person(s)));
            b.Binaer = Skriptsatz.Dateien(nr, titel, fn, texte);
        }

        static string Wohin(string s) =>
            s == "bleib" ? "stay"
            : s == "sieg" ? "win"
            : s == "ende" ? "lose"
            : s;
    }
}
