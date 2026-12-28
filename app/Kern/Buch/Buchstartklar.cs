using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Rettung;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        void Startklarwerkzeuge()
        {
            werkzeuge["startklar"] = d => Startseitenstand();
            werkzeuge["startrichten"] = d =>
                Gang(T.X("Ich sehe nach …", "Taking a look …"), g => Richten(g, B(d, "test"), null, S(d, "fuer")), false);
            werkzeuge["startprobe"] = d =>
                Gang(
                    T.X("Die Grafik ist neu. Ich probiere sie kurz aus …", "The graphics are new. Trying them out briefly …"),
                    Nurprobe,
                    false
                );
            werkzeuge["startzurueck"] = d => Startzurueck(S(d, "was"));
            werkzeuge["startpunkt"] = d =>
                Gang(
                    T.X("Einen Moment …", "One moment …"),
                    g =>
                    {
                        var r = Richten(g, false, S(d, "id")) as Dictionary<string, object>;
                        return r != null && r.ContainsKey("neustart") ? r : Startseitenstand();
                    },
                    false
                );
            werkzeuge["starthaengt"] = d => haengt;
            werkzeuge["startabraeumen"] = d =>
            {
                Abraeumen();
                return null;
            };
        }

        object Startfrage(string o, Dictionary<string, object> d)
        {
            if (B(d, "gerichtet"))
                return null;
            bool schutz = Geschuetzt();
            var l = Offen1(o);
            var fest = l.Where(p => !p.Kann).ToList();
            if (B(d, "so"))
            {
                var alle = (fest.Count > 0 ? fest : Startklar.Pruefen(o, schutz).Where(p => p.Kann || p.Fragen)).Select(p => p.Id).ToList();
                Startzettel.Aendern(o, z => z.So = z.So.Union(alle).ToList());
                return null;
            }
            if (l.Count > 0)
            {
                if (fest.Count > 0)
                    return T1(
                        "frage",
                        "startklar",
                        "kann",
                        false,
                        "titel",
                        fest[0].Titel,
                        "text",
                        string.Join("\n\n", fest.Select(p => p.Text))
                    );
                var weg = l.FirstOrDefault(p => p.Neu && p.Id == "bild");
                return T1(
                    "frage",
                    "startklar",
                    "kann",
                    true,
                    "titel",
                    weg != null ? weg.Titel : T.X("Einmal einrichten?", "Set it up once?"),
                    "text",
                    weg != null
                        ? weg.Text + T.X(" Ich hole es zurück und starte dann.", " I bring it back and then start the game.")
                        : T.X(
                            "Sacred läuft auf heutigen PCs nur mit einer Hilfe. Ich richte sie ein und starte dann.",
                            "On today's PCs, Sacred only runs with some help. I set it up and then start the game."
                        ),
                    "tut",
                    l.Select(p => p.Tut)
                        .Where(x => x != null)
                        .Concat(
                            schutz
                                ? new[] { T.X("Windows fragt dich dabei einmal um Erlaubnis.", "Windows asks for your permission once.") }
                                : new string[0]
                        )
                        .ToArray(),
                    "unten",
                    l.Any(p => p.Id == "umleitung")
                        ? T.X(
                            "Deine Spielstände sichere ich vorher. Gelöscht wird nichts.",
                            "I back up your saves first. Nothing is deleted."
                        )
                        : T.X(
                            "Deine Spielstände sichere ich vorher. Alles lässt sich unter Hilfe rückgängig machen.",
                            "I back up your saves first. Everything can be undone under Help."
                        )
                );
            }
            return ProbeNoetig(o) ? T1("frage", "startprobe") : null;
        }

        List<Startpunkt> Offen1(string o)
        {
            var so = Startzettel.Lesen(o).So;
            var l = Startklar.Pruefen(o, Geschuetzt()).Where(p => p.Fragen && !so.Contains(p.Id)).ToList();
            if (l.Count > 0 && Startklar.LiefSchon(o))
                l.RemoveAll(p => !p.Neu);
            return l;
        }

        bool ProbeNoetig(string o)
        {
            var ab = Startklar.Abdruck(o);
            var z = Startzettel.Lesen(o);
            if (z.Gut.Contains(ab) || z.Schlecht.Contains(ab))
                return false;
            if (z.Gut.Count == 0 && Startklar.LiefSchon(o))
            {
                Startzettel.Aendern(o, y => y.Gut.Add(ab));
                return false;
            }
            return Umschalter.Lesen(o).Aktiv == Bildart.SacredBild && Spielexe.Bekannt(Spielexe.Art(o)) && !Geschuetzt();
        }

        static void Abschliessen(string o)
        {
            Einbau.Erholen(o);
            Beiseite.Erholen(o);
            DateTime seit;
            using (var p = Process.GetCurrentProcess())
                seit = p.StartTime;
            foreach (
                var d in new[] { o }.Concat(Spielart.Vorhandene(o).Select(x => Path.Combine(o, Spielart.Rel(x)))).Where(Directory.Exists)
            )
            foreach (var f in Directory.GetFiles(d, "*" + Dateien.Neu).Where(f => File.GetLastWriteTime(f) < seit))
                try
                {
                    File.Delete(f);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        object Richten(Arbeitsgang g, bool test, string nur = null, string fuer = null)
        {
            var o = O;
            Spiel.MussAusSein(o);
            SucheWeicht();
            Startzettel.Aendern(o, z => z.Weiter = null);
            Erledigt();
            schutzordner = null;
            bool schutz = Geschuetzt();
            if (!schutz)
                Abschliessen(o);
            var punkte = Startklar.Pruefen(o, schutz);
            bool Offen(string id) => (nur == null || nur == id) && punkte.Any(p => p.Id == id && p.Kann);
            if (schutz && punkte.Any(p => p.Kann && p.Id != "rechte" && (nur == null || nur == p.Id)))
            {
                Startzettel.Aendern(o, z =>
                {
                    z.Weiter = DateTime.UtcNow.ToString("o");
                    z.Wohin = nur != null ? "seite" : fuer;
                });
                try
                {
                    AlsAdmin();
                }
                catch
                {
                    Startzettel.Aendern(o, z => z.Weiter = null);
                    throw;
                }
                return T1("neustart", true);
            }
            var lage = Umschalter.Lesen(o);
            bool bild = Offen("bild"),
                reste = Offen("reste"),
                kompat = Offen("kompat"),
                sprache = Offen("sprache"),
                umleitung = Offen("umleitung"),
                ohne = false;
            var alt = reste || bild ? Beiseite.Finden(o) : new List<Altlast>();
            var zu = bild ? Startklar.Einschaltbar(lage) : null;
            if (lage.Sacra.Da)
                bild = false;
            var vorsorge = Vorsorge.Offen(o).Where(x => nur == null || nur == x).ToList();
            bool gesichert = false;
            Installer.Eintrag e = null;
            bool Staende1()
            {
                var s = Spielart.Ordner(o);
                return umleitung || Spielart.Offen(s) && Directory.EnumerateFiles(s).Any();
            }
            bool probe = nur == null && (bild || test || ProbeNoetig(o));
            var plan = new List<Dictionary<string, object>>();
            void Dazu(string id, string n, bool ja)
            {
                if (ja)
                    plan.Add(T1("id", id, "n", n, "s", ""));
            }
            void Jetzt(string id)
            {
                bool da = false;
                foreach (var x in plan)
                {
                    if ((string)x["id"] == id)
                    {
                        x["s"] = "jetzt";
                        da = true;
                    }
                    else if (!da)
                        x["s"] = "fertig";
                }
                if (da || id == null)
                    g.Schritte = plan.Select(x => T1("n", x["n"], "s", x["s"])).ToArray();
            }
            Dazu("holen", T.X("SacredBild von kirides holen", "Get SacredBild by kirides"), bild && !lage.SacredBildDa);
            Dazu(
                "sichern",
                T.X("Spielstände sichern", "Back up saves"),
                Staende1() && (bild || zu != null || reste || kompat || sprache || umleitung || vorsorge.Count > 0)
            );
            Dazu("reste", T.X("Alte Grafikdateien beiseitelegen", "Set old graphics files aside"), alt.Count > 0);
            Dazu(
                "bild",
                zu == Bildart.SacraAncaria ? T.X("Sacra Ancaria einschalten", "Switch on Sacra Ancaria")
                    : zu != null ? T.X("SacredBild einschalten", "Switch on SacredBild")
                    : T.X("SacredBild einbauen", "Install SacredBild"),
                bild || zu != null
            );
            Dazu(
                "stellen",
                T.X("Sacred richtig einstellen", "Adjust Sacred's settings"),
                umleitung || kompat || sprache || vorsorge.Count > 0
            );
            Dazu("probe", T.X("Unsichtbar ausprobieren", "Try it out invisibly"), probe);
            if (nur != null && plan.Count < 2)
                plan.Clear();
            var h = new Holer();
            if (bild && !lage.SacredBildDa)
            {
                Jetzt("holen");
                while (true)
                {
                    string grund;
                    try
                    {
                        g.Text = T.X("SacredBild wird geholt …", "Getting SacredBild …");
                        using (var c = CancellationTokenSource.CreateLinkedTokenSource(g.Halt.Token))
                        {
                            c.CancelAfter(40000);
                            try
                            {
                                Kat.Aktualisieren(h, c.Token, GearListe.Bild).GetAwaiter().GetResult();
                            }
                            catch (OperationCanceledException) { }
                        }
                        g.Halt.Token.ThrowIfCancellationRequested();
                        e = Kat.Suche(Bestand.Bild);
                        if (e == null)
                            throw new NetzFehler(
                                Kat.Quellen.FirstOrDefault(q => q.Eingabe == GearListe.Bild)?.Fehler
                                    ?? T.X("Die Liste von kirides war nicht zu lesen.", "The list by kirides could not be read.")
                            );
                        Paketlager.Holen(e.Angebot, h, (n, soll) => g.Anteil = soll > 0 ? (double)n / soll : -1, g.Halt.Token, out _);
                        g.Anteil = -1;
                        break;
                    }
                    catch (OperationCanceledException)
                    {
                        g.Meldung(T.X("Abgebrochen. Am Spiel ist nichts verändert.", "Canceled. Nothing in the game was changed."));
                        throw;
                    }
                    catch (HinweisFehler x)
                    {
                        grund = x.Message;
                    }
                    catch (IOException x)
                    {
                        grund = Dateigrund(x);
                    }
                    g.Anteil = -1;
                    int n1 = g.Auswahl(
                        T.X("Ich komme nicht an SacredBild", "I cannot get SacredBild"),
                        grund
                            + T.X(
                                "\n\nAm Spiel ist noch nichts verändert. Ohne SacredBild kann ich nur die Farben und den Speicher richtig einstellen. Das hilft oft, aber nicht immer.",
                                "\n\nNothing in the game was changed yet. Without SacredBild I can only set the colors and the memory right. That often helps, but not always."
                            ),
                        T.X("Abbrechen", "Cancel"),
                        T.X("Ohne SacredBild weiter", "Continue without SacredBild"),
                        T.X("Noch einmal versuchen", "Try again")
                    );
                    if (n1 == 0)
                        throw new OperationCanceledException();
                    if (n1 == 1)
                    {
                        ohne = true;
                        break;
                    }
                }
            }
            if (ohne)
            {
                bild = reste = kompat = false;
                alt.Clear();
                probe = false;
                plan.RemoveAll(x => new[] { "holen", "reste", "bild", "probe" }.Contains((string)x["id"]));
            }
            if (
                (bild || zu != null)
                && lage.Fremd != null
                && alt.All(x => !x.Datei.Equals("ddraw.dll", StringComparison.OrdinalIgnoreCase))
                && (bild || Beiseite.Wer(Path.Combine(o, "ddraw.dll")) == null)
            )
            {
                if (
                    !g.Frage(
                        T.X("Diese Datei kenne ich nicht", "I do not know this file"),
                        T.X(
                            "Im Spielordner liegt eine Grafikdatei (ddraw.dll) von „"
                                + lage.Fremd
                                + "“. "
                                + (zu == Bildart.SacraAncaria ? "Sacra Ancaria" : "SacredBild")
                                + " braucht ihren Platz.\n\nIch lege sie in den Ordner „"
                                + Beiseite.Ordner
                                + "“. Unter Hilfe legst du sie jederzeit zurück.",
                            "There is a graphics file (ddraw.dll) from “"
                                + lage.Fremd
                                + "” in the game folder. "
                                + (zu == Bildart.SacraAncaria ? "Sacra Ancaria" : "SacredBild")
                                + " needs its place.\n\nI put it into the folder “"
                                + Beiseite.Ordner
                                + "”. You can put it back under Help at any time."
                        ),
                        T.X("Beiseitelegen", "Set aside")
                    )
                )
                {
                    g.Meldung(T.X("Abgebrochen. Am Spiel ist nichts verändert.", "Canceled. Nothing in the game was changed."));
                    throw new OperationCanceledException();
                }
                if (bild)
                    alt.Add(
                        new Altlast
                        {
                            Datei = "ddraw.dll",
                            Wer = lage.Fremd,
                            Dll = true,
                        }
                    );
            }

            g.Halt.Token.ThrowIfCancellationRequested();
            g.Fest = true;
            string platz = null;
            var getan = new List<string>();
            if (plan.Any(x => (string)x["id"] == "sichern"))
            {
                Jetzt("sichern");
                g.Text = T.X("Deine Spielstände werden gesichert …", "Backing up your saves …");
                try
                {
                    Sicherungen.Anlegen(o, "start", "", T.X("Vor dem Einrichten", "Before the setup"));
                    gesichert = true;
                }
                catch (Exception x) when (x is IOException || x is UnauthorizedAccessException || x is HinweisFehler)
                {
                    if (
                        !g.Frage(
                            T.X("Trotzdem weitermachen?", "Continue anyway?"),
                            T.X("Deine Spielstände ließen sich nicht sichern.\n\n", "Your saves could not be backed up.\n\n")
                                + (x is HinweisFehler ? x.Message : Dateigrund(x)),
                            T.X("Weitermachen", "Continue")
                        )
                    )
                        throw new OperationCanceledException();
                }
            }
            if (umleitung)
            {
                g.Text = T.X("Deine Spielstände werden geholt …", "Getting your saves …");
                Umleitung.Holen(o);
                getan.Add("umleitung");
                sprache = nur == null && Startklar.Pruefen(o, schutz).Any(p => p.Id == "sprache" && p.Kann);
                try
                {
                    Sicherungen.Anlegen(o, "start", "", T.X("Vor dem Einrichten", "Before the setup"));
                }
                catch (Exception x) when (Normal(x)) { }
            }
            if (zu != null)
            {
                Jetzt("bild");
                g.Text = T.X("Die Grafik wird umgestellt …", "Switching the graphics …");
                Umschalten(o, zu.Value, true);
                getan.Add("bild");
            }
            using (alt.Count > 0 || bild ? Umschalter.Allein(o, 20000) : null)
            {
                if (alt.Count > 0)
                {
                    Jetzt("reste");
                    g.Text = T.X("Alte Grafikdateien werden beiseitegelegt …", "Setting old graphics files aside …");
                    platz = Beiseite.Legen(o, alt, bild);
                    getan.Add("reste");
                }
                if (bild)
                    try
                    {
                        Jetzt("bild");
                        g.Text = T.X("SacredBild wird eingebaut …", "Installing SacredBild …");
                        if (lage.SacredBildDa)
                            Umschalter.Wechseln(o, Bildart.SacredBild);
                        else
                        {
                            var p = Einbau.Planen(o, Kat, new[] { e });
                            if (p.GehtNicht.Count > 0)
                                throw new HinweisFehler(string.Join(" ", p.GehtNicht));
                            foreach (var x in p.Posten)
                                x.DarfUeberdecken = true;
                            Einbau.Ausfuehren(o, p, h, null, CancellationToken.None);
                            BildEinstellungen.Aendern(o, x => x.Nachfragen = false);
                            Startzettel.Aendern(o, z => z.Geholt = true);
                        }
                        if (platz != null)
                            Beiseite.Fertig(o, platz);
                        getan.Add("bild");
                    }
                    catch (Exception) when (platz != null)
                    {
                        try
                        {
                            Beiseite.Zurueck(o, platz);
                        }
                        catch (Exception x) when (x is HinweisFehler || x is IOException || x is UnauthorizedAccessException) { }
                        throw;
                    }
            }
            if (plan.Any(x => (string)x["id"] == "stellen"))
                Jetzt("stellen");
            g.Text = T.X("Sacred wird eingestellt …", "Adjusting Sacred …");
            if (kompat)
            {
                Startzettel.Notieren(o, z => z.Kompat = Kompat.Jetzt(o));
                Kompat.Nehmen(o);
                getan.Add("kompat");
            }
            if (sprache)
            {
                Startzettel.Notieren(o, z => z.Sprache = Spielcfg.Wert(o, "LANGUAGE"));
                Spielcfg.Setzen(o, "LANGUAGE", "US");
                getan.Add("sprache");
            }
            foreach (var x in Vorsorge.Offen(o).Where(x => nur == null || nur == x))
            {
                Merken("seit_" + x, Ms(DateTime.UtcNow));
                Vorsorge.Beheben(o, x);
                if (nur == x)
                    Merken("nicht_" + x, false);
                getan.Add(x);
            }
            if (Offen("vorspann"))
            {
                Merken("film", true);
                Startzettel.Aendern(o, z => z.Vorspann = true);
                getan.Add("vorspann");
            }
            Startzettel.Aendern(o, z => z.So.RemoveAll(getan.Contains));
            if (!probe)
            {
                Jetzt(null);
                return T1("getan", getan.ToArray(), "gesichert", gesichert, "ohne", ohne);
            }
            Jetzt("probe");
            g.Fest = false;
            string satz;
            bool? gut;
            try
            {
                gut = Proben(g, o, out satz);
            }
            catch (OperationCanceledException)
            {
                g.Meldung(
                    T.X(
                        "Abgebrochen. Eingerichtet ist schon alles, nur ausprobiert noch nicht.",
                        "Canceled. Everything is set up, it just has not been tried out yet."
                    )
                );
                throw;
            }
            return T1("getan", getan.ToArray(), "gesichert", gesichert, "gut", gut, "satz", satz);
        }

        object Nurprobe(Arbeitsgang g)
        {
            var gut = Proben(g, O, out var satz);
            return T1("gut", gut, "satz", satz);
        }

        sealed class Versuch
        {
            public string Id,
                Text,
                Womit;
            public Dictionary<string, string> Ini = new Dictionary<string, string>();
        }

        static readonly Dictionary<string, string> Ueblich = new Dictionary<string, string>
        {
            ["DDraw/Backend"] = "d3d9",
            ["Render/Api"] = "d3d12",
            ["UI/HardwareCursor"] = "1",
            ["Display/Fullscreen"] = "0",
            ["Display/Borderless"] = "auto",
            ["Display/Width"] = "0",
            ["Display/Height"] = "0",
        };

        static Versuch Fenster1() =>
            new Versuch
            {
                Id = "fenster",
                Text = T.X("So ging es nicht. Ich versuche es in einem Fenster …", "That did not work. Trying it in a window …"),
                Womit = T.X("in einem Fenster", "in a window"),
                Ini =
                {
                    ["Display/Fullscreen"] = "0",
                    ["Display/Borderless"] = "0",
                    ["Display/Width"] = "1024",
                    ["Display/Height"] = "768",
                },
            };

        static Versuch Neuerweg() =>
            new Versuch
            {
                Id = "dx12",
                Text = T.X(
                    "So ging es nicht. Ich versuche einen anderen Weg zur Grafikkarte …",
                    "That did not work. Trying another way to the graphics card …"
                ),
                Womit = T.X("mit dem neueren Grafikweg (DirectX 12)", "with the newer graphics path (DirectX 12)"),
                Ini =
                {
                    ["DDraw/Backend"] = "nvrhi",
                    ["Render/Api"] = "d3d12",
                    ["UI/HardwareCursor"] = "0",
                },
            };

        bool? Proben(Arbeitsgang g, string o, out string satz)
        {
            satz = null;
            if (Umschalter.Lesen(o).Aktiv != Bildart.SacredBild || !Spielexe.Bekannt(Spielexe.Art(o)) || Geschuetzt())
                return null;
            if (Probestart.SchonOffen())
            {
                satz = T.X(
                    "Irgendwo läuft schon ein Sacred, deshalb habe ich nicht probiert.",
                    "Another Sacred is already running, so I did not try it out."
                );
                return null;
            }
            var ab = Startklar.Abdruck(o);
            g.Text = T.X("Ich starte Sacred kurz unsichtbar …", "Starting Sacred briefly, invisibly …");
            try
            {
                using (Probeschloss.Nehmen(o))
                {
                    Probekopie.AllesWeg(o);
                    var k = Probekopie.Anlegen(o, 1);
                    try
                    {
                        var offen = new List<Versuch> { new Versuch { Id = "normal" } };
                        for (int i = 0; i < offen.Count; i++)
                        {
                            var v = offen[i];
                            if (v.Text != null)
                                g.Text = v.Text;
                            var ini = new Dictionary<string, string>(v.Ini)
                            {
                                ["Launcher/HideSettingsWindow"] = "1",
                                ["Display/ClipCursor"] = "0",
                            };
                            var b = Probestart.BisMenue(k, ini, g.Halt.Token);
                            if (b.Ausgang == Ausgang.Abgebrochen)
                                throw new OperationCanceledException();
                            if (b.Ausgang == Ausgang.KeinStart)
                            {
                                satz = T.X("Ausprobieren ging auf diesem PC nicht.", "Trying it out did not work on this PC.");
                                return null;
                            }
                            if (b.Ausgang == Ausgang.Gut)
                            {
                                if (v.Ini.Count > 0)
                                {
                                    var p = BildEinstellungen.Pfad(o);
                                    var d = IniDatei.Lesen(p);
                                    var war = v
                                        .Ini.Keys.Select(x =>
                                        {
                                            var t = x.Split('/');
                                            return x + "=" + (d.Wert(t[0], t[1]) ?? Ueblich[x]);
                                        })
                                        .ToList();
                                    foreach (var x in v.Ini)
                                    {
                                        var t = x.Key.Split('/');
                                        d.Setzen(t[0], t[1], x.Value);
                                    }
                                    Startzettel.Notieren(o, z =>
                                    {
                                        if (z.Bild.Count == 0)
                                            z.Bild = war;
                                        z.Womit = v.Womit;
                                    });
                                    Dateien.Schreiben(p, d.Inhalt());
                                    ab = Startklar.Abdruck(o);
                                }
                                Startzettel.Aendern(o, z =>
                                {
                                    z.Schlecht.Remove(ab);
                                    if (!z.Gut.Contains(ab))
                                        z.Gut.Add(ab);
                                });
                                satz =
                                    v.Ini.Count > 0
                                        ? T.X("Sacred läuft jetzt ", "Sacred now runs ") + v.Womit + "."
                                        : T.X("Sacred kam im Test bis ins Hauptmenü.", "In the test Sacred reached the main menu.");
                                return true;
                            }
                            if (i == 0)
                            {
                                var neu = SacraPruefung.DirectX12() ? Neuerweg() : null;
                                offen.AddRange(
                                    (
                                        b.Ausgang == Ausgang.Haenger && b.Stelle != "schwarz"
                                            ? new[] { Fenster1(), neu }
                                            : new[] { neu, Fenster1() }
                                    ).Where(x => x != null)
                                );
                            }
                        }
                        Startzettel.Aendern(o, z =>
                        {
                            z.Gut.Remove(ab);
                            if (!z.Schlecht.Contains(ab))
                                z.Schlecht.Add(ab);
                        });
                        satz = T.X(
                            "Sacred kam im Test nicht ins Hauptmenü. Ich habe " + offen.Count + " Einstellungen versucht.",
                            "In the test Sacred did not reach the main menu. I tried " + offen.Count + " settings."
                        );
                        return false;
                    }
                    finally
                    {
                        k.Weg();
                    }
                }
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
            {
                satz = T.X("Ausprobieren ging nicht: ", "Trying it out did not work: ") + (e is HinweisFehler ? e.Message : Dateigrund(e));
                return null;
            }
        }

        object Startseitenstand()
        {
            var o = O;
            schutzordner = null;
            var z = Startzettel.Lesen(o);
            var l = Startklar.Pruefen(o, Geschuetzt());
            var zurueck = new List<object>();
            void Z(string id, string n, string t) => zurueck.Add(T1("id", id, "n", n, "t", t));
            foreach (var s in Beiseite.Liste(o))
                Z(
                    "beiseite|" + s.Platz,
                    string.Join(T.X(" und ", " and "), s.Dateien.Select(x => x.Wer).Distinct()) + T.X(" liegt beiseite", ": set aside"),
                    string.Join(", ", s.Dateien.Select(x => x.Datei))
                        + T.X(", im Ordner ", ", in the folder ")
                        + Beiseite.Ordner
                        + "\\"
                        + s.Platz
                        + "."
                );
            if (z.Geholt && Umschalter.Lesen(o).Aktiv == Bildart.SacredBild && zurueck.Count == 0)
                Z(
                    "bild",
                    T.X("SacredBild ist dazugekommen", "SacredBild was added"),
                    T.X(
                        "Zurückstellen schaltet es aus. Es bleibt im Spielordner liegen.",
                        "Undo switches it off. It stays in the game folder."
                    )
                );
            if (z.Kompat != null)
                Z(
                    "kompat",
                    T.X("Alte Windows-Einstellungen sind aus", "Old Windows settings are off"),
                    T.X("Vorher war an: ", "Switched on before: ")
                        + Kompat.Worte(
                            z.Kompat.Split(' ').Where(x => x.Length > 1 && !x.Equals("HIGHDPIAWARE", StringComparison.OrdinalIgnoreCase))
                        )
                        + "."
                );
            if (z.Farben != null)
                Z(
                    "farben",
                    T.X("Volle Farben sind an", "Full colors are on"),
                    T.X("Vorher war Sacred auf wenig Farben eingestellt.", "Before, Sacred was set to few colors.")
                );
            if (z.Sprache != null)
                Z(
                    "sprache",
                    T.X("Die Sprache ist umgestellt", "The language was switched"),
                    T.X("Vorher stand dort: ", "Before it said: ") + z.Sprache + "."
                );
            if (z.Bild.Count > 0)
                Z(
                    "einstellung",
                    T.X("Eine andere Grafik-Einstellung gilt", "A different graphics setting is used"),
                    T.X("Sacred läuft ", "Sacred runs ") + z.Womit + "."
                );
            if (z.Vorspann && Gemerkt.Lesen().Ja("film", false))
                Z(
                    "vorspann",
                    T.X("Der Vorspann ist aus", "The intro video is off"),
                    T.X("Vorher lief er bei jedem Start.", "Before, it played at every start.")
                );
            if (Vorsorge.VierGb(o) == true && Gemerkt.Lesen().Programm.ContainsKey("seit_speicher"))
                Z("speicher", T.X("Sacred darf 4 GB nutzen", "Sacred may use 4 GB"), T.X("Vorher waren es 2 GB.", "Before it was 2 GB."));
            var kaputt = Spielstand.Stand.Alle(o).Where(s => s.Fehler != null && !s.IstHeld).ToList();
            return T1(
                "punkte",
                l.Select(p =>
                        T1(
                            "id",
                            p.Id,
                            "s",
                            p.Lage,
                            "n",
                            p.Titel,
                            "t",
                            p.Text,
                            "mehr",
                            p.Mehr,
                            "kann",
                            p.Kann,
                            "seite",
                            p.Seite,
                            "hin",
                            p.Hin
                        )
                    )
                    .Concat(
                        kaputt
                            .Take(1)
                            .Select(s =>
                                T1(
                                    "id",
                                    "stand",
                                    "s",
                                    "achtung",
                                    "n",
                                    s.Titel + T.X(" lässt sich nicht lesen", " cannot be read"),
                                    "t",
                                    T.X(
                                        "Ein beschädigter Spielstand kann Sacred beim Laden anhalten. Hol eine frühere Fassung zurück.",
                                        "A damaged save can stop Sacred while loading. Bring back an earlier version."
                                    ),
                                    "mehr",
                                    s.Fehler,
                                    "kann",
                                    false,
                                    "datei",
                                    s.Datei
                                )
                            )
                    )
                    .ToArray(),
                "zurueck",
                zurueck.ToArray(),
                "testbar",
                Spielexe.Bekannt(Spielexe.Art(o)) && l.Any(p => p.Id == "bild" && p.Seite == "bild"),
                "laeuft",
                Spiel.Laeuft(o),
                "lief",
                z.Gut.Contains(Startklar.Abdruck(o))
            );
        }

        object Startzurueck(string was)
        {
            var o = O;
            Spiel.MussAusSein(o);
            var z = Startzettel.Lesen(o);
            void So(string id, Action<Startzettel> tu) => Startzettel.Aendern(o, y =>
                {
                    tu(y);
                    if (!y.So.Contains(id))
                        y.So.Add(id);
                });
            if (was != null && was.StartsWith("beiseite|"))
            {
                Beiseite.Zurueck(o, was.Substring(9));
                So("reste", y =>
                {
                    if (!y.So.Contains("bild"))
                        y.So.Add("bild");
                });
            }
            else if (was == "bild" && Umschalter.Lesen(o).Aktiv == Bildart.SacredBild)
            {
                Umschalter.Wechseln(o, Bildart.Original);
                So("bild", y => { });
            }
            else if (was == "kompat" && z.Kompat != null)
            {
                Kompat.Zurueck(o, z.Kompat);
                So("kompat", y => y.Kompat = null);
            }
            else if (was == "farben" && z.Farben != null)
            {
                Spielcfg.Setzen(o, "GFX32", z.Farben);
                So("farben", y => y.Farben = null);
            }
            else if (was == "sprache" && z.Sprache != null)
            {
                Spielcfg.Setzen(o, "LANGUAGE", z.Sprache);
                So("sprache", y => y.Sprache = null);
            }
            else if (was == "vorspann")
            {
                Merken("film", false);
                Startzettel.Aendern(o, y => y.Vorspann = false);
            }
            else if (was == "speicher")
            {
                Vorsorge.VierGbSetzen(o, false);
                Merken("nicht_speicher", true);
                var g = Gemerkt.Lesen();
                g.Programm.Remove("seit_speicher");
                g.Schreiben();
            }
            else if (was == "einstellung" && z.Bild.Count > 0)
            {
                var p = BildEinstellungen.Pfad(o);
                var i = IniDatei.Lesen(p);
                foreach (var x in z.Bild)
                {
                    int a = x.IndexOf('=');
                    var t = x.Substring(0, a).Split('/');
                    i.Setzen(t[0], t[1], x.Substring(a + 1));
                }
                Dateien.Schreiben(p, i.Inhalt());
                Startzettel.Aendern(o, y =>
                {
                    y.Bild.Clear();
                    y.Womit = null;
                });
            }
            else
                throw new HinweisFehler("?");
            return Startseitenstand();
        }

        public static double HaengtNach = 60;
        volatile bool haengt;
        volatile int wachtPid;

        void Startwache(int pid)
        {
            haengt = false;
            wachtPid = pid;
            new Thread(() =>
            {
                var uhr = Stopwatch.StartNew();
                double gut = 0,
                    zuletzt = 0;
                while (uhr.Elapsed.TotalSeconds < HaengtNach + 240 && wachtPid == pid)
                {
                    Thread.Sleep(1000);
                    var jetzt = uhr.Elapsed.TotalSeconds;
                    var d = jetzt - zuletzt;
                    zuletzt = jetzt;
                    try
                    {
                        using (var p = Process.GetProcessById(pid))
                            if (p.HasExited)
                                break;
                    }
                    catch (Exception e)
                        when (e is ArgumentException || e is InvalidOperationException || e is System.ComponentModel.Win32Exception)
                    {
                        break;
                    }
                    if (Direktstart.Zeigt(pid))
                    {
                        stumm = 0;
                        haengt = false;
                        gut += d;
                        if (gut > 30)
                            return;
                    }
                    else
                    {
                        gut = 0;
                        stumm += d;
                        if (stumm >= HaengtNach && wachtPid == pid)
                            haengt = true;
                    }
                }
                if (wachtPid == pid)
                    haengt = false;
            })
            {
                IsBackground = true,
                Name = "Startwache",
            }.Start();
            stumm = 0;
        }

        double stumm;

        void Abraeumen()
        {
            int pid = wachtPid;
            if (pid == 0 || !haengt || Direktstart.Zeigt(pid))
            {
                haengt = false;
                throw new HinweisFehler(
                    T.X("Sacred reagiert inzwischen wieder. Ich lasse es an.", "Sacred responds again. I leave it running.")
                );
            }
            try
            {
                Spiel.Beenden(pid, 8000);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                throw new HinweisFehler(
                    T.X(
                        "Windows lässt mich Sacred nicht beenden. Drück Alt+F4 im Spiel.",
                        "Windows does not let me quit Sacred. Press Alt+F4 in the game."
                    )
                );
            }
            haengt = false;
            wachtPid = 0;
            for (int i = 0; i < 40 && Spiel.Laeuft(O); i++)
                Thread.Sleep(100);
            Erledigt();
        }

        string Naechster(string o, Vorfall v)
        {
            if (v.Art == VorfallArt.ModFehler)
                return "mods";
            bool kurz = v.Art == VorfallArt.Sofortweg || v.Dauer.TotalSeconds < 25;
            if (!kurz && !v.OhneMods)
                return "mods";
            return Startklar.Pruefen(o, Geschuetzt()).Any(p => p.Kann && p.Id != "speicher") ? "richten"
                : v.OhneMods || v.Art == VorfallArt.Sofortweg ? "seite"
                : "mods";
        }
    }
}
