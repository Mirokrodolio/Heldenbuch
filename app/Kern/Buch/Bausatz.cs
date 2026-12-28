using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Ancaria.Kern.Baukasten;
using Ort = Ancaria.Kern.Baukasten.Ort;
using Spieldaten = Ancaria.Kern.Baukasten.Spieldaten;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        static string Zahl1(double z) => z.ToString("#,##0.##", CultureInfo.GetCultureInfo(T.Deutsch ? "de-DE" : "en-US"));

        static string Mal(double z) =>
            z == 1 ? T.X("so viel wie sonst", "as much as usual")
            : z == 2 ? T.X("doppelt so viel", "twice as much")
            : z == 3 ? T.X("dreimal so viel", "three times as much")
            : z == 0.5 ? T.X("halb so viel", "half as much")
            : z == 0 ? T.X("gar keinen", "none at all")
            : Zahl1(z) + T.X("-mal so viel", " times as much");

        static string Aus(double z) => z == 1 ? "so viel aus wie sonst" : Mal(z) + " aus";

        static string Schaden(double z) => z == 1 ? T.X("normalen Schaden", "normal damage") : Mal(z) + T.X(" Schaden", " damage");

        static string Reihe(IEnumerable<string> l)
        {
            var a = l.ToArray();
            return a.Length < 2 ? string.Concat(a) : string.Join(", ", a.Take(a.Length - 1)) + T.X(" und ", " and ") + a[a.Length - 1];
        }

        static string Dauer(double m) =>
            m == 1 ? T.X("einer Minute", "one minute")
            : m == 60 ? T.X("einer Stunde", "one hour")
            : m > 60 && m % 60 == 0 ? Zahl1(m / 60) + T.X(" Stunden", " hours")
            : Zahl1(m) + T.X(" Minuten", " minutes");

        string[] Tut(Vorlage v, Werte w, Spieldaten s)
        {
            var r = new List<string>();
            void Sag(string de, string en) => r.Add(T.X(de, en));
            double N(string f, double sonst = 0) => w.Zahl(f, sonst);
            string Wer(string id) => int.TryParse(id, out int i) ? s?.Kreatur(i)?.Name : null;
            string Was(string id) => int.TryParse(id, out int i) ? s?.Gegenstand(i)?.Name : null;
            string Taste() => Vorlagen.TastenName(w["taste"]);
            string G(Dictionary<string, string> z, string f) => z.TryGetValue(f, out var x) ? (x ?? "").Trim() : "";
            double Z1(Dictionary<string, string> z, string f) =>
                double.TryParse(G(z, f).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 1;
            var o = Ort.Lies(w["ort"]);
            string wo = o == null ? null : Ortsname(o);
            if (wo != null)
                wo = char.ToLower(wo[0]) + wo.Substring(1);
            string name = w["name"].Trim();
            void Steht()
            {
                if (name == "")
                    return;
                if (wo == null)
                    Sag(name + " hat noch keinen Platz. Klick auf die Karte.", name + " has no place yet. Click the map.");
                else
                    Sag(name + " steht " + wo + ".", name + " stands " + wo + ".");
            }
            switch (v.Id)
            {
                case "haendler":
                    Steht();
                    var ware = w.Liste("ware").Select(z => Was(G(z, "ding"))).Where(x => x != null).ToList();
                    if (w["art"] == "schmied")
                        Sag(
                            "Ein Klick auf die Figur öffnet das Fenster des Schmieds.",
                            "A click on the figure opens the blacksmith's window."
                        );
                    else if (w["art"] == "kampfkunst")
                        Sag(
                            "Ein Klick auf die Figur öffnet das Fenster des Kombomeisters.",
                            "A click on the figure opens the combo master's window."
                        );
                    else if (ware.Count == 0)
                        Sag(
                            "Ein Klick auf die Figur öffnet den Handel. Dort gibt es das, was Händler sonst haben.",
                            "A click on the figure opens the trade window with what merchants usually have."
                        );
                    else
                        Sag(
                            "Ein Klick auf die Figur öffnet den Handel. Dort gibt es: "
                                + Reihe(ware)
                                + (w.An("nur_eigene") ? "." : " und das, was Händler sonst haben."),
                            "A click on the figure opens the trade window. On sale: "
                                + Reihe(ware)
                                + (w.An("nur_eigene") ? "." : " and what traders usually have.")
                        );
                    break;
                case "gespraech":
                    Steht();
                    int fragen = w.Liste("fragen").Count(z => G(z, "frage") != "");
                    if (fragen == 0)
                        Sag("Ein Klick auf die Figur öffnet das Gespräch.", "A click on the figure opens the talk.");
                    else
                        Sag(
                            "Ein Klick auf die Figur öffnet das Gespräch. Dein Held kann "
                                + (fragen == 1 ? "eine Frage" : fragen + " Fragen")
                                + " stellen.",
                            "A click on the figure opens the talk. Your hero can ask "
                                + (fragen == 1 ? "one question" : fragen + " questions")
                                + "."
                        );
                    var gibt = new[] { N("gold") > 0 ? Zahl1(N("gold")) + " Gold" : null, Was(w["ding"]) }.Where(x => x != null).ToList();
                    if (gibt.Count > 0)
                        Sag("Jeder Held bekommt einmal geschenkt: " + Reihe(gibt) + ".", "Every hero gets this once: " + Reihe(gibt) + ".");
                    break;
                case "boss":
                    var art = Wer(w["kreatur"]);
                    if (name != "" && art != null)
                    {
                        if (wo == null)
                            Sag(
                                name + " (" + art + ", Stufe " + Zahl1(N("stufe")) + ") hat noch keinen Platz. Klick auf die Karte.",
                                name + " (" + art + ", level " + Zahl1(N("stufe")) + ") has no place yet. Click the map."
                            );
                        else
                            Sag(
                                name + " (" + art + ", Stufe " + Zahl1(N("stufe")) + ") wartet " + wo + ".",
                                name + " (" + art + ", level " + Zahl1(N("stufe")) + ") waits " + wo + "."
                            );
                    }
                    Sag(
                        "Er hält "
                            + Aus(N("leben", 1))
                            + " und macht "
                            + Schaden(N("schaden", 1))
                            + (N("leben", 1) != 1 || N("schaden", 1) != 1 ? ", verglichen mit einem normalen Gegner dieser Art." : "."),
                        "He can take "
                            + Mal(N("leben", 1))
                            + " and deals "
                            + Schaden(N("schaden", 1))
                            + (N("leben", 1) != 1 || N("schaden", 1) != 1 ? ", compared with a normal enemy of this kind." : ".")
                    );
                    if (N("gefolge") > 0 && Wer(w["gefolge_art"]) is string g)
                        Sag(
                            "Bei ihm stehen " + Zahl1(N("gefolge")) + " × " + g + ".",
                            "With him: " + Zahl1(N("gefolge")) + " × " + g + "."
                        );
                    var lohn = new[] { N("gold") > 0 ? Zahl1(N("gold")) + " Gold" : null, Was(w["ding"]) }.Where(x => x != null).ToList();
                    if (lohn.Count > 0)
                        Sag("Wer ihn besiegt, bekommt " + Reihe(lohn) + ".", "Whoever beats him gets " + Reihe(lohn) + ".");
                    if (N("wiederkehr") > 0)
                        Sag("Nach " + Dauer(N("wiederkehr")) + " ist er wieder da.", "He is back after " + Dauer(N("wiederkehr")) + ".");
                    else
                        Sag("Ist er besiegt, bleibt er weg.", "Once beaten he stays away.");
                    break;
                case "beute":
                    if (Was(w["ding"]) is string ding)
                    {
                        double c = N("chance");
                        var l =
                            w["wer"] == "bestimmte"
                                ? w.Liste("gegner").Select(z => Wer(G(z, "kreatur"))).Where(x => x != null).ToList()
                                : null;
                        string von =
                            l == null ? T.X("Alle Gegner", "All enemies")
                            : l.Count == 0 ? T.X("Noch niemand", "Nobody yet")
                            : Reihe(l);
                        if (c >= 100)
                            Sag("Wer es fallen lässt: " + von + ", und zwar jedes Mal.", "Who drops it: " + von + ", every time.");
                        else if (c > 0)
                            Sag(
                                "Wer es fallen lässt: " + von + ", im Schnitt einmal bei " + Zahl1(Math.Round(100 / c)) + " Siegen.",
                                "Who drops it: " + von + ", once in " + Zahl1(Math.Round(100 / c)) + " kills on average."
                            );
                    }
                    if (N("menge", 1) == 0)
                        Sag("Sonst lassen Gegner gar nichts mehr fallen.", "Otherwise enemies no longer drop anything.");
                    else if (N("menge", 1) != 1)
                        Sag(
                            "Alle Gegner lassen " + Mal(N("menge", 1)) + " Beute fallen.",
                            "All enemies drop " + Mal(N("menge", 1)) + " loot."
                        );
                    if (N("selten", 1) != 1)
                        Sag(
                            "Seltene Stücke fallen " + Zahl1(N("selten", 1)) + "-mal so oft.",
                            "Rare pieces drop " + Zahl1(N("selten", 1)) + " times as often."
                        );
                    if (r.Count > 0 && N("menge", 1) == 1 && N("selten", 1) == 1)
                        Sag("Die normale Beute bleibt, wie sie ist.", "The normal loot stays as it is.");
                    break;
                case "gegnerwerte":
                    foreach (var z in w.Liste("gegner"))
                        if (Wer(G(z, "kreatur")) is string n)
                            Sag(
                                n + " hält " + Aus(Z1(z, "leben")) + " und macht " + Schaden(Z1(z, "schaden")) + ".",
                                n + " takes " + Mal(Z1(z, "leben")) + " and deals " + Schaden(Z1(z, "schaden")) + "."
                            );
                    if (N("alle_leben", 1) != 1 || N("alle_schaden", 1) != 1)
                        Sag(
                            "Alle anderen Gegner halten " + Aus(N("alle_leben", 1)) + " und machen " + Schaden(N("alle_schaden", 1)) + ".",
                            "All other enemies take " + Mal(N("alle_leben", 1)) + " and deal " + Schaden(N("alle_schaden", 1)) + "."
                        );
                    else if (r.Count > 0)
                        Sag("Alle anderen Gegner bleiben, wie sie sind.", "All other enemies stay as they are.");
                    break;
                case "text":
                    if (w.Liste("texte").Any(z => G(z, "text") != "" && G(z, "neu") != ""))
                        Sag(
                            "Der neue Text steht überall dort, wo im Spiel der alte stand.",
                            "The new text shows up wherever the old one did."
                        );
                    break;
                case "fenster":
                    Sag(
                        "Die Taste „" + Taste() + "“ öffnet und schließt das Fenster.",
                        "The key “" + Taste() + "” opens and closes the window."
                    );
                    Sag("Spielst du mit anderen zusammen, bleibt es zu.", "While you play with others it stays closed.");
                    break;
                case "reisepunkt":
                    int ziele = w.Liste("orte").Count(z => G(z, "ort") != "");
                    Sag("Die Taste „" + Taste() + "“ öffnet das Fenster.", "The key “" + Taste() + "” opens the window.");
                    if (ziele > 0)
                        Sag(
                            "Ein Klick auf ein Ziel, und dein Held steht dort. "
                                + (N("preis") > 0 ? "Jede Reise kostet " + Zahl1(N("preis")) + " Gold." : "Das Reisen kostet nichts."),
                            "One click on a destination and your hero is there. "
                                + (N("preis") > 0 ? "Every journey costs " + Zahl1(N("preis")) + " gold." : "Travelling is free.")
                        );
                    break;
                case "leer":
                    Sag(
                        "Die Taste „" + Taste() + "“ zeigt oben im Bild deine Meldung.",
                        "The key “" + Taste() + "” shows your message at the top."
                    );
                    Sag(
                        "Mehr tut er noch nicht. Den Rest schreibst du selbst, der Code ist dafür erklärt.",
                        "That is all it does so far. You write the rest; the code explains itself."
                    );
                    break;
                case "aufstellen":
                    int f = w.Liste("figuren").Count;
                    if (f > 0)
                        Sag(
                            f == 1 ? "Eine Figur steht in der Welt." : f + " Figuren stehen in der Welt.",
                            f == 1 ? "One figure stands in the world." : f + " figures stand in the world."
                        );
                    break;
                case "quest":
                    break;
            }
            return r.ToArray();
        }
    }
}
