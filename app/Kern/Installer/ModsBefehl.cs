using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Installer
{
    public sealed class ModsBefehl : IBefehl
    {
        public string Name => "mods";
        public string Hilfe =>
            T.X(
                "Mods einbauen und aktualisieren: mods liste|suchen|einbauen|updates|zurueck|entfernen|regel|beimstart|quelle|aufraeumen [--spiel ORDNER] [--daten ORDNER]",
                "install and update mods: mods liste|suchen|einbauen|updates|zurueck|entfernen|regel|beimstart|quelle|aufraeumen [--spiel FOLDER] [--daten FOLDER]"
            );
        static string Lang =>
            T.X(
                @"mods liste                              was eingebaut ist, von wem, und ob es etwas Neueres gibt
mods suchen [TEXT]                      was es gibt
mods einbauen ID ... [--version X] [--aus] [--empfohlen] [--vertrauen]   einbauen, Benötigtes kommt mit; --aus: danach nicht anschalten; --vertrauen: auch fremde Programme
mods updates [--einbauen]               Updates zeigen oder alle einbauen (angehaltene nicht)
mods zurueck ID                         vorige Version, danach angehalten
mods entfernen ID                       aus dem Spiel nehmen
mods regel ID melden|automatisch|behalten     je Mod; statt ID auch ein Link für eine ganze Quelle
mods beimstart an|aus                   beim Start der Zentrale nach Updates suchen
mods quelle [LINK] [--weg]              Mod-Listen (mod-index.json) zeigen, hinzufügen, entfernen
mods aufraeumen                         einen unterbrochenen Einbau abschließen
Immer möglich: --spiel ORDNER, --daten ORDNER, --offline",
                @"mods liste                              what is installed, by whom, and whether there is something newer
mods suchen [TEXT]                      what is available
mods einbauen ID ... [--version X] [--aus] [--empfohlen] [--vertrauen]   install with everything needed; --aus: do not turn on afterwards; --vertrauen: third-party programs too
mods updates [--einbauen]               show updates or install all of them (not the ones on hold)
mods zurueck ID                         previous version, then on hold
mods entfernen ID                       take it out of the game
mods regel ID melden|automatisch|behalten     per mod (tell me|automatic|keep); a link instead of the ID means a whole source
mods beimstart an|aus                   look for updates when the program starts
mods quelle [LINK] [--weg]              show, add, remove mod lists (mod-index.json)
mods aufraeumen                         finish an interrupted installation
Always possible: --spiel FOLDER, --daten FOLDER, --offline"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            if (a.Length == 0 || a[0].StartsWith("--"))
            {
                aus.WriteLine(Lang);
                return 2;
            }
            var test = Wahl.Nach(a, "--testserver");
            if (test != null)
                Holer.Testserver = test;
            var o = Wahl.Ordner(a);
            bool offline = a.Contains("--offline");
            var h = new Holer { Offline = offline };
            var wert = new HashSet<string> { "--spiel", "--daten", "--version", "--testserver" };
            var frei = a.Skip(1).Where((x, i) => !x.StartsWith("--") && !(i > 0 && wert.Contains(a[i]))).ToList();
            Katalog Kat(bool netz = true)
            {
                var k = Katalog.Laden();
                if (netz && !offline)
                {
                    k.Aktualisieren(h, CancellationToken.None).GetAwaiter().GetResult();
                    foreach (var q in k.Quellen.Where(q => q.Fehler != null))
                        aus.WriteLine(
                            "! "
                                + q.Titel
                                + ": "
                                + q.Fehler
                                + (
                                    q.Gelesen != null
                                        ? T.X(" Ich nehme den Stand von ", " I use the state from ") + Dateien.Wann(q.Gelesen.Value) + "."
                                        : ""
                                )
                        );
                }
                return k;
            }
            void Sagen(Ergebnis r)
            {
                if (r.Erholt != null)
                    aus.WriteLine(r.Erholt);
                foreach (var x in r.Hinweise)
                    aus.WriteLine("! " + x);
            }
            Ergebnis Los(Plan p)
            {
                foreach (var x in p.Posten)
                    aus.WriteLine(
                        (x.Vorher == null ? "+ " : "^ ")
                            + x.Id.PadRight(24)
                            + (x.Vorher == null ? "" : x.Vorher + " -> ")
                            + x.Version
                            + (x.Weil != null ? T.X("  (braucht ", "  (needed by ") + x.Weil + ")" : "")
                    );
                foreach (var x in p.Streit)
                    aus.WriteLine(
                        "! "
                            + x.Key.Name
                            + T.X(" verträgt sich nicht mit ", " does not go with ")
                            + x.Value.Anzeigename
                            + T.X(
                                ", das gerade an ist. Es wird eingebaut, bleibt aber aus.",
                                ", which is on. It is installed but stays off."
                            )
                    );
                foreach (var x in p.Streit)
                    x.Key.An = false;
                foreach (var x in p.Posten)
                    if (a.Contains("--vertrauen"))
                        x.FremdesErlaubt = true;
                    else if (Schutz.Frage(x) is Tuple<string, string> q)
                        throw new HinweisFehler(
                            q.Item2
                                + T.X(
                                    "\n\nNoch nichts eingebaut. Mit --vertrauen baue ich es so ein.",
                                    "\n\nNothing installed yet. Add --vertrauen to install it like this."
                                )
                        );
                foreach (var x in p.Empfohlen)
                    aus.WriteLine(T.X("  Empfohlen: ", "  Recommended: ") + x.Id);
                string vor = null;
                var r = Einbau.Ausfuehren(o, p, h, (t, n) =>
                {
                    if (t != vor)
                        aus.WriteLine(vor = t);
                });
                Sagen(r);
                return r;
            }
            switch (a[0])
            {
                case "liste":
                {
                    var k = Kat();
                    var neu = Updates.Suchen(o, k);
                    var an = GearZustand.Lesen(o).Angeschaltet(ModListe.VomSpiel(o));
                    foreach (var s in Bestand.Lesen(o).Alles(o))
                    {
                        var n = neu.FirstOrDefault(x => x.Id == s.Id);
                        aus.WriteLine(
                            (
                                s.Art != PaketArt.GearMod ? "    "
                                : an.Contains(s.Id) ? "[x] "
                                : "[ ] "
                            )
                                + (s.Id + " ").PadRight(24)
                                + (s.Version + " ").PadRight(10)
                                + s.Herkunft
                                + (n != null ? "  -> " + n.Auf + (n.Regel == Regel.Behalten ? T.X(" (angehalten)", " (on hold)") : "") : "")
                        );
                    }
                    var sa = SacraAncaria.ImSpiel(o);
                    if (sa.Eingebaut)
                        aus.WriteLine("    sacra-ancaria           " + (sa.Version ?? "?"));
                    return 0;
                }
                case "suchen":
                {
                    var k = Kat();
                    var t = string.Join(" ", frei);
                    var da = Bestand.Lesen(o).Alles(o);
                    foreach (
                        var e in k.Beste.Where(e =>
                            t == ""
                            || (e.Id + " " + e.Name + " " + e.Kurz + " " + e.Angebot.Beschreibung).IndexOf(
                                t,
                                StringComparison.CurrentCultureIgnoreCase
                            ) >= 0
                        )
                    )
                        aus.WriteLine(
                            (da.Any(s => s.Id == e.Id) ? "* " : "  ")
                                + e.Id.PadRight(24)
                                + e.Angebot.Version.PadRight(10)
                                + e.Name
                                + ": "
                                + e.Kurz
                        );
                    return 0;
                }
                case "einbauen":
                {
                    if (frei.Count == 0)
                        throw new HinweisFehler(Lang);
                    var k = Kat();
                    var w = frei.Select(i =>
                            k.Suche(i) ?? throw new HinweisFehler(T.X("Das bietet keine Quelle an: ", "No source offers this: ") + i)
                        )
                        .ToList();
                    var p = Einbau.Planen(o, k, w, Wahl.Nach(a, "--version"));
                    if (a.Contains("--empfohlen") && p.Empfohlen.Count > 0)
                        p = Einbau.Planen(o, k, p.Empfohlen.Concat(w));
                    if (a.Contains("--aus"))
                        foreach (var x in p.Posten)
                            x.An = false;
                    Los(p);
                    aus.WriteLine(T.X("Fertig.", "Done."));
                    return 0;
                }
                case "updates":
                {
                    var k = Kat();
                    var l = Updates.Suchen(o, k);
                    if (!offline)
                        try
                        {
                            SacraAncaria.Nachsehen(h, CancellationToken.None).GetAwaiter().GetResult();
                        }
                        catch (HinweisFehler) { }
                    var sa = SacraAncaria.ImSpiel(o);
                    if (sa.Update)
                        aus.WriteLine("  sacra-ancaria           " + sa.Version + " -> " + sa.Neueste + "  " + SacraAncaria.Seite);
                    if (l.Count == 0)
                    {
                        aus.WriteLine(T.X("Alles ist auf dem neuesten Stand.", "Everything is up to date."));
                        return 0;
                    }
                    foreach (var n in l)
                    {
                        aus.WriteLine(
                            "  "
                                + n.Id.PadRight(24)
                                + n.Von
                                + " -> "
                                + n.Auf
                                + (
                                    n.Regel == Regel.Behalten ? T.X("  (angehalten)", "  (on hold)")
                                    : n.Regel == Regel.Automatisch ? T.X("  (automatisch)", "  (automatic)")
                                    : ""
                                )
                                + (n.Sperre != null ? "  ! " + n.Sperre : "")
                        );
                        foreach (
                            var x in Katalog
                                .Neues(n.Eintrag, n.Von, n.Auf, offline ? null : h, CancellationToken.None)
                                .GetAwaiter()
                                .GetResult()
                        )
                        foreach (var p in x.Punkte)
                            aus.WriteLine("      " + x.Version + ": " + p);
                    }
                    if (!a.Contains("--einbauen"))
                        return 0;
                    var los = l.Where(n => n.Regel != Regel.Behalten && n.Sperre == null && n.Eigen == null).ToList();
                    foreach (var n in l.Where(n => n.Eigen != null))
                        aus.WriteLine(
                            T.X("Eigene Quelle, bitte einzeln: ", "Your own source, one at a time: ")
                                + "ancaria quelle einbauen \""
                                + n.Eigen.Eingabe
                                + "\""
                        );
                    if (l.Any(n => n.Regel == Regel.Behalten))
                        aus.WriteLine(
                            T.X(
                                "Angehaltene lasse ich in Ruhe. Einzeln geht es mit: ancaria mods einbauen ID",
                                "I leave the ones on hold alone. One at a time works with: ancaria mods einbauen ID"
                            )
                        );
                    if (los.Count == 0)
                        return 0;
                    Los(Einbau.Planen(o, k, los.Select(n => n.Eintrag)));
                    aus.WriteLine(T.X("Fertig.", "Done."));
                    return 0;
                }
                case "zurueck":
                {
                    var r = Einbau.Zurueck(o, Eins(frei));
                    Sagen(r);
                    aus.WriteLine(
                        frei[0]
                            + ": "
                            + r.Version
                            + T.X(". Neue Versionen sind für diesen Mod angehalten.", ". New versions are on hold for this mod.")
                    );
                    return 0;
                }
                case "entfernen":
                {
                    Sagen(Einbau.Entfernen(o, Eins(frei)));
                    aus.WriteLine(frei[0] + T.X(" ist aus dem Spiel genommen.", " was taken out of the game."));
                    return 0;
                }
                case "regel":
                {
                    if (frei.Count < 2 || !Enum.TryParse(frei[1], true, out Regel r))
                        throw new HinweisFehler(Lang);
                    Einstellung.Aendern(e =>
                    {
                        var q = Katalog.Laden().Quellen.FirstOrDefault(x => x.Eingabe == (GearListe.Adresse(frei[0]) ?? frei[0]));
                        if (q != null)
                            e.QuelleSetzen(q.Eingabe, r);
                        else if (Bestand.Lesen(o).Alles(o).Any(s => s.Id == frei[0]) || Katalog.Laden().Suche(frei[0]) != null)
                            e.Setzen(o, frei[0], r);
                        else
                            throw new HinweisFehler(
                                T.X("Das ist weder eingebaut noch in einer Liste: ", "This is neither installed nor in a list: ") + frei[0]
                            );
                    });
                    aus.WriteLine(frei[0] + ": " + r.ToString().ToLowerInvariant());
                    return 0;
                }
                case "beimstart":
                {
                    var e =
                        frei.Count == 0 ? Einstellung.Lesen() : Einstellung.Aendern(x => x.BeimStart = frei[0] == "an" || frei[0] == "on");
                    aus.WriteLine(
                        T.X("Beim Start nach Updates suchen: ", "Look for updates at start: ")
                            + (e.BeimStart ? T.X("an", "on") : T.X("aus", "off"))
                    );
                    return 0;
                }
                case "quelle":
                {
                    if (frei.Count > 0 && a.Contains("--weg"))
                        Einstellung.Aendern(e => e.Quellen.RemoveAll(q => q.Equals(frei[0], StringComparison.OrdinalIgnoreCase)));
                    else if (frei.Count > 0)
                    {
                        if (GearListe.Adresse(frei[0]) == null)
                            throw new HinweisFehler(
                                T.X(
                                    "Das ist kein Link auf eine Mod-Liste (mod-index.json): ",
                                    "This is not a link to a mod list (mod-index.json): "
                                ) + frei[0]
                            );
                        if (Katalog.Laden().Quellen.All(q => !q.Eingabe.Equals(frei[0], StringComparison.OrdinalIgnoreCase)))
                            Einstellung.Aendern(e => e.Quellen.Add(frei[0]));
                    }
                    foreach (var q in Kat(frei.Count > 0).Quellen)
                        aus.WriteLine(
                            (q.Fest ? "  " : "+ ")
                                + q.Titel
                                + (q.Eingabe == Quelle.Beilage ? "" : "  " + q.Eingabe)
                                + (q.Hinweis != null ? "  (" + q.Hinweis + ")" : "")
                        );
                    return 0;
                }
                case "aufraeumen":
                    aus.WriteLine(Einbau.Erholen(o) ?? T.X("Es ist nichts offen.", "Nothing is open."));
                    return 0;
                default:
                    aus.WriteLine(Lang);
                    return 2;
            }
        }

        static string Eins(List<string> l) =>
            l.Count == 1 ? l[0] : throw new HinweisFehler(T.X("Nenn genau einen Mod.", "Name exactly one mod."));
    }
}
