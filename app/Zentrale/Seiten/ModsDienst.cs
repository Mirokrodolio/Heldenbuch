using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;
using Eintrag = Ancaria.Kern.Installer.Eintrag;

namespace Ancaria.Zentrale.Seiten
{
    public static class Modwacht
    {
        public static List<Neuheit> Neues = new List<Neuheit>();
        public static SacraAncaria Sacra = new SacraAncaria();
        public static bool Sucht;
        public static string Nachricht;
        public static string Fehler;
        public static Lauf Lauf;

        public static bool AuchBeimMalen;
        public static bool Netz => !Hauptfenster.OhneBewegung || AuchBeimMalen;
        public static event Action Geaendert;
        static Katalog katalog;
        static bool deutsch;
        static string fuer;
        static bool angefangen;
        static readonly HashSet<string> gescheitert = new HashSet<string>();

        public static Katalog Katalog
        {
            get
            {
                if (katalog == null || deutsch != T.Deutsch)
                {
                    deutsch = T.Deutsch;
                    katalog = Katalog.Laden();
                }
                return katalog;
            }
        }

        public static void KatalogNeu() => katalog = null;

        public static List<Neuheit> Offen => Neues.Where(n => n.Regel != Regel.Behalten).ToList();

        public static void Melden() => Geaendert?.Invoke();

        public static void Vergessen()
        {
            katalog = null;
            fuer = null;
            angefangen = false;
            Neues = new List<Neuheit>();
            Sacra = new SacraAncaria();
            Nachricht = Fehler = null;
            gescheitert.Clear();
        }

        public static async void Anfangen(IAppMehr app)
        {
            var o = app.Spielordner;
            if (angefangen && fuer == o)
                return;
            bool erstes = !angefangen;
            angefangen = true;
            fuer = o;
            Neues = new List<Neuheit>();
            if (o != null && Netz)
            {
                string satz = null,
                    f = null;
                await Task.Run(() =>
                {
                    try
                    {
                        satz = Einbau.Erholen(o);
                    }
                    catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
                    {
                        f = e.Message;
                    }
                });
                if (satz != null)
                {
                    app.Meldung(satz);
                    app.SpielNeuLesen();
                }
                else if (f != null)
                    app.Meldung(f, true);
            }
            await Vergleichen(app);
            if (!Netz || !Einstellung.Lesen().BeimStart)
                return;
            if (erstes)
                await Suchen(app);
            else
                await Automatisch(app);
        }

        public static async Task Vergleichen(IAppMehr app)
        {
            var o = app.Spielordner;
            var k = Katalog;
            List<Neuheit> l = null;
            SacraAncaria s = null;
            await Task.Run(() =>
            {
                try
                {
                    l = Updates.Suchen(o, k);
                    s = SacraAncaria.ImSpiel(o);
                }
                catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException) { }
            });
            if (o != app.Spielordner)
                return;
            Neues = l ?? new List<Neuheit>();
            Sacra = s ?? new SacraAncaria();
            Melden();
        }

        public static async Task Suchen(IAppMehr app)
        {
            if (Sucht)
                return;
            Sucht = true;
            Melden();
            try
            {
                var k = Katalog;
                var o = app.Spielordner;
                bool gut = false;
                await Task.Run(async () =>
                {
                    using (var c = new CancellationTokenSource(TimeSpan.FromSeconds(60)))
                    {
                        var h = new Holer();
                        var s = Task.Run(async () =>
                        {
                            try
                            {
                                await SacraAncaria.Nachsehen(h, c.Token);
                            }
                            catch (Exception e)
                                when (e is HinweisFehler
                                    || e is IOException
                                    || e is UnauthorizedAccessException
                                    || e is OperationCanceledException
                                ) { }
                        });
                        var e = Task.Run(async () =>
                        {
                            try
                            {
                                if (o != null)
                                    await EigeneMods.Nachsehen(o, h, c.Token);
                            }
                            catch (Exception x)
                                when (x is HinweisFehler
                                    || x is IOException
                                    || x is UnauthorizedAccessException
                                    || x is OperationCanceledException
                                ) { }
                        });
                        try
                        {
                            gut = await k.Aktualisieren(h, c.Token);
                        }
                        catch (OperationCanceledException) { }
                        await s;
                        await e;
                    }
                });
                Fehler = k.Quellen.Where(q => !q.Neben).Select(q => q.Fehler).FirstOrDefault(f => f != null)
                    ?? (gut ? null : T.X("Die Suche hat zu lange gedauert.", "The search took too long."));
            }
            finally
            {
                Sucht = false;
            }
            await Vergleichen(app);
            await Automatisch(app);
        }

        public static async Task Automatisch(IAppMehr app)
        {
            var o = app.Spielordner;
            if (
                o == null
                || !Netz
                || Lauf != null
                || app.WirdGeschlossen
                || app.Info?.Laeuft == true
                || !Neues.Any(n => n.VonAllein && !gescheitert.Contains(n.Id + "|" + n.Auf))
            )
                return;
            var k = Katalog;
            List<Neuheit> l = null;
            string f = null;
            var eigene = Neues.Where(n => n.Eigen != null && !gescheitert.Contains(n.Id + "|" + n.Auf)).ToList();
            var lauf = Lauf = new Lauf { Text = T.X("Mods werden aktualisiert …", "Updating mods …") };
            Melden();
            try
            {
                await app.Arbeite(lauf.Text, () =>
                {
                    using (
                        new Timer(
                            _ =>
                            {
                                if (app.WirdGeschlossen)
                                    lauf.Halt.Cancel();
                            },
                            null,
                            200,
                            200
                        )
                    )
                        try
                        {
                            l = Updates.Automatisch(o, k, new Holer(), lauf.Halt.Token, out _);
                            l = l.Concat(EigeneMods.Automatisch(o, k, new Holer(), lauf.Halt.Token, eigene)).ToList();
                        }
                        catch (OperationCanceledException) { }
                        catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
                        {
                            f = e.Message;
                        }
                });
            }
            finally
            {
                Lauf = null;
            }
            if (f != null)
            {
                foreach (var n in Neues.Where(n => n.VonAllein))
                    gescheitert.Add(n.Id + "|" + n.Auf);
                Fehler = T.X("Von allein ging es nicht: ", "It did not work on its own: ") + f;
            }
            else if (l?.Count > 0)
            {
                Nachricht =
                    (l.Count == 1 ? T.X("Aktualisiert: ", "Updated: ") : l.Count + T.X(" Mods aktualisiert: ", " mods updated: "))
                    + string.Join(", ", l.Select(n => n.Eintrag.Name + " " + n.Auf))
                    + ".";
            }
            if (f == null)
                foreach (var n in Neues.Where(n => n.VonAllein && l?.Any(x => x.Id == n.Id) != true))
                    gescheitert.Add(n.Id + "|" + n.Auf);
            await Vergleichen(app);
            if (l?.Count > 0)
                app.SpielNeuLesen();
        }
    }

    public sealed class Lauf
    {
        public volatile string Text;
        public double Anteil = -1;
        public bool Fest;
        public volatile bool Fragt;
        public readonly CancellationTokenSource Halt = new CancellationTokenSource();
    }

    public static class Einbauhilfe
    {
        static bool Bereit(IAppMehr app)
        {
            if (app.Spielordner == null)
            {
                app.SpielordnerWaehlen();
                return false;
            }
            if (Modwacht.Lauf != null)
            {
                app.Meldung(T.X("Es wird gerade schon etwas eingebaut.", "Something is already being installed."), true);
                return false;
            }
            if (Spiel.Laeuft(app.Spielordner))
            {
                app.Hinweis(
                    T.X("Das Spiel läuft gerade", "The game is running"),
                    T.X(
                        "Beende erst Sacred, dann baue ich die Mods ein. Heruntergeladen und geändert ist noch nichts.",
                        "Quit Sacred first, then I install the mods. Nothing has been downloaded or changed yet."
                    )
                );
                return false;
            }
            return true;
        }

        static string Liste(IEnumerable<string> l) => string.Join("\n", l.Select(x => "•  " + x));

        static string Satz(Eintrag e) => e.Name + " " + e.Angebot.Version + (e.Kurz.Length > 0 && e.Kurz.Length < 130 ? ": " + e.Kurz : "");

        public static async Task<bool> Einbauen(
            IAppMehr app,
            IEnumerable<Eintrag> wunsch,
            string version = null,
            Action danach = null,
            bool gesehen = false
        )
        {
            if (!Bereit(app))
                return false;
            var o = app.Spielordner;
            var k = Modwacht.Katalog;
            var w = wunsch.ToList();
            if (w.Count == 0)
                return false;
            bool an = Einstellung.Lesen().GleichAn;
            Plan p = null;
            string f = null;
            List<string> ohne = new List<string>();
            var lauf = Modwacht.Lauf = new Lauf { Text = T.X("Einen Moment …", "One moment …"), Fragt = true };
            Modwacht.Melden();
            try
            {
                async Task Planen() =>
                    await Task.Run(() =>
                    {
                        try
                        {
                            p = Einbau.Planen(o, k, w, version);
                            if (p.GehtNicht.Count > 0 && w.Count > 1)
                            {
                                ohne.Clear();
                                var gut = new List<Eintrag>();
                                foreach (var e in w)
                                {
                                    var q = Einbau.Planen(o, k, new[] { e });
                                    if (q.GehtNicht.Count == 0)
                                        gut.Add(e);
                                    else
                                        ohne.Add(e.Name + ": " + q.GehtNicht[0]);
                                }
                                if (gut.Count > 0 && gut.Count < w.Count)
                                {
                                    w = gut;
                                    p = Einbau.Planen(o, k, w);
                                }
                            }
                        }
                        catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
                        {
                            f = e.Message;
                        }
                    });
                await Planen();
                if (f != null)
                {
                    app.Hinweis(T.X("Das hat nicht geklappt", "That did not work"), f);
                    return false;
                }
                if (p.GehtNicht.Count > 0)
                {
                    app.Hinweis(T.X("Das geht so nicht", "This does not work"), string.Join("\n\n", p.GehtNicht.Distinct()));
                    return false;
                }

                var name = w.Count == 1 ? w[0].Name : w.Count + T.X(" Mods", " mods");
                var dazu = p.Dazu.ToList();
                var text = "";
                if (ohne.Count > 0)
                    text += T.X("Diese lasse ich aus:\n", "I leave these out:\n") + Liste(ohne) + "\n\n";
                if (dazu.Count > 0)
                    text +=
                        T.X("Dafür wird auch gebraucht und mit eingebaut:\n", "This also needs, and I install along with it:\n")
                        + Liste(dazu.Select(x => (x.Vorher != null ? x.Name + " " + x.Vorher + " → " + x.Version : Satz(x.Eintrag))))
                        + "\n\n";
                if (p.Empfohlen.Count > 0)
                    text += T.X("Der Autor empfiehlt dazu:\n", "The author also recommends:\n") + Liste(p.Empfohlen.Select(Satz)) + "\n\n";
                if (text.Length > 0)
                {
                    text += T.X("Deine Spielstände werden vorher gesichert.", "Your saves are backed up first.");
                    int n =
                        p.Empfohlen.Count > 0
                            ? app.Auswahl(
                                name + T.X(" einbauen?", ": install?"),
                                text,
                                T.X("Abbrechen", "Cancel"),
                                T.X("Ohne Empfohlenes", "Without recommended"),
                                T.X("Mit Empfohlenem", "With recommended")
                            )
                            : app.Auswahl(
                                name + T.X(" einbauen?", ": install?"),
                                text,
                                T.X("Abbrechen", "Cancel"),
                                T.X("Einbauen", "Install")
                            );
                    if (n == 0)
                        return false;
                    if (n == 2)
                    {
                        w = w.Concat(p.Empfohlen).ToList();
                        await Planen();
                        if (f != null || p.GehtNicht.Count > 0)
                        {
                            app.Hinweis(T.X("Das geht so nicht", "This does not work"), f ?? string.Join("\n\n", p.GehtNicht.Distinct()));
                            return false;
                        }
                    }
                }
                foreach (var g in p.Streit.GroupBy(x => x.Key).ToList())
                {
                    var andere = string.Join(", ", g.Select(x => x.Value.Anzeigename));
                    int n = app.Auswahl(
                        T.X("Das verträgt sich nicht", "These do not go together"),
                        g.Key.Name
                            + T.X(" läuft nicht zusammen mit: ", " does not run together with: ")
                            + andere
                            + T.X(
                                ".\n\nBeide können eingebaut sein, aber nur eines darf an sein.",
                                ".\n\nBoth can be installed, but only one may be on."
                            ),
                        T.X("Abbrechen", "Cancel"),
                        T.X("Neues auslassen", "Keep the new one off"),
                        T.X("Bisheriges ausschalten", "Turn the old one off")
                    );
                    if (n == 0)
                        return false;
                    if (n == 1)
                        g.Key.An = false;
                    else
                        foreach (var x in g)
                            p.Ausschalten.Add(x.Value.Id);
                }
                if (gesehen)
                    foreach (var x in p.Posten)
                        x.DarfUeberdecken = true;
                else
                    foreach (var g in p.Ueberdeckt.GroupBy(x => x.Id).ToList())
                    {
                        var x = p.Posten.First(y => y.Id == g.Key);
                        if (
                            !app.Frage(
                                T.X("Dieselben Dateien", "The same files"),
                                string.Join(", ", g.Select(y => y.Wem).Distinct())
                                    + T.X(" hat schon ersetzt:\n", " already replaced:\n")
                                    + Liste(g.Select(y => y.Datei).Take(8))
                                    + T.X("\n\nIm Spiel gilt dann die Fassung von ", "\n\nThe game then uses the version from ")
                                    + x.Name
                                    + T.X(
                                        ". Du kannst später jedes von beiden einzeln entfernen, das andere bleibt heil.",
                                        ". Later you can remove either one on its own, the other stays intact."
                                    ),
                                T.X("Einbauen", "Install"),
                                T.X("Abbrechen", "Cancel")
                            )
                        )
                            return false;
                        x.DarfUeberdecken = true;
                    }
                foreach (var x in p.Posten)
                {
                    if (
                        Schutz.Frage(x) is Tuple<string, string> q
                        && !app.Frage(q.Item1, q.Item2, Schutz.Vertraue, T.X("Abbrechen", "Cancel"))
                    )
                        return false;
                    x.FremdesErlaubt = true;
                }
                if (!an)
                    foreach (var x in p.Posten.Where(x => x.Vorher == null))
                        x.An = false;
                Ergebnis r = null;
                bool halt = false;
                lauf.Fragt = false;
                lauf.Text = name + T.X(" wird vorbereitet …", ": preparing …");
                Modwacht.Melden();
                bool ok = await app.Arbeite(T.X("Mods werden eingebaut …", "Installing mods …"), () =>
                {
                    using (
                        new Timer(
                            _ =>
                            {
                                if (app.WirdGeschlossen)
                                    lauf.Halt.Cancel();
                            },
                            null,
                            200,
                            200
                        )
                    )
                        try
                        {
                            r = Einbau.Ausfuehren(
                                o,
                                p,
                                new Holer(),
                                (t, a) =>
                                {
                                    lauf.Text = t;
                                    lauf.Anteil = a;
                                },
                                lauf.Halt.Token
                            );
                        }
                        catch (OperationCanceledException)
                        {
                            halt = true;
                        }
                });
                if (halt)
                {
                    app.Meldung(T.X("Abgebrochen. Am Spiel ist nichts verändert.", "Cancelled. Nothing in the game was changed."));
                    return false;
                }
                if (!ok)
                    return false;
                if (danach != null)
                    try
                    {
                        danach();
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                    {
                        r.Hinweise.Add(
                            T.X(
                                "Eingebaut ist alles, aber die Quelle konnte ich mir nicht merken: ",
                                "Everything is installed, but I could not remember the source: "
                            ) + e.Message
                        );
                    }
                bool neu = p.Posten.Any(x => x.Vorher == null && x.Angebot.Art == PaketArt.GearMod);
                app.Meldung(
                    (
                        p.Posten.Count == 1
                            ? p.Posten[0].Name + " " + p.Posten[0].Version + T.X(" ist eingebaut", " is installed")
                            : p.Posten.Count + T.X(" Teile sind eingebaut", " items are installed")
                    )
                        + (
                            neu
                                ? p.Posten.All(x => x.An)
                                    ? T.X(" und an.", " and on.")
                                    : T.X(", aber noch aus.", " but still off.")
                                : "."
                        )
                );
                if (r.Hinweise.Count > 0)
                    app.Hinweis(T.X("Eingebaut, mit einem Hinweis", "Installed, with a note"), string.Join("\n\n", r.Hinweise));
                return true;
            }
            finally
            {
                Modwacht.Lauf = null;
                await Modwacht.Vergleichen(app);
                app.SpielNeuLesen();
            }
        }

        public static async Task<bool> AlleUpdates(IAppMehr app)
        {
            var alle = Modwacht.Offen.Where(n => n.Sperre == null).ToList();
            var fest = alle.Where(n => n.Eigen == null).Select(n => n.Eintrag).ToList();
            if (fest.Count > 0 && !await Einbauen(app, fest))
                return false;
            var eigene = alle.Where(n => n.Eigen != null).ToList();
            if (eigene.Count == 0)
                return true;
            if (!Bereit(app))
                return false;
            var fertig = new List<Neuheit>();
            if (eigene.Any(n => EigeneMods.VonAlleinMoeglich(n.Eigen)))
            {
                var o = app.Spielordner;
                var k = Modwacht.Katalog;
                var lauf = Modwacht.Lauf = new Lauf { Text = T.X("Deine eigenen Mods werden aktualisiert …", "Updating your own mods …") };
                Modwacht.Melden();
                try
                {
                    await app.Arbeite(lauf.Text, () =>
                    {
                        using (
                            new Timer(
                                _ =>
                                {
                                    if (app.WirdGeschlossen)
                                        lauf.Halt.Cancel();
                                },
                                null,
                                200,
                                200
                            )
                        )
                            try
                            {
                                fertig = EigeneMods.Automatisch(o, k, new Holer(), lauf.Halt.Token, eigene, true);
                            }
                            catch (OperationCanceledException) { }
                    });
                }
                finally
                {
                    Modwacht.Lauf = null;
                    await Modwacht.Vergleichen(app);
                    app.SpielNeuLesen();
                }
                if (fertig.Count > 0)
                    app.Meldung(
                        T.X("Aktualisiert: ", "Updated: ") + string.Join(", ", fertig.Select(n => n.Eintrag.Name + " " + n.Auf)) + "."
                    );
            }
            var rest = eigene.Where(n => fertig.All(x => x.Id != n.Id)).ToList();
            if (rest.Count > 0)
                app.Hinweis(
                    T.X("Diese siehst du dir bitte einzeln an", "Please look at these one by one"),
                    Liste(rest.Select(n => n.Eintrag.Name))
                        + T.X(
                            "\n\nSie kommen aus deinen eigenen Quellen und bringen Programmteile oder Spieldateien mit, haben keine Prüfsumme oder werden im Browser geladen. Klick dort auf den Knopf hinter dem Namen.",
                            "\n\nThey come from your own sources and contain program parts or game files, have no checksum, or are downloaded in the browser. Click the button next to the name."
                        )
                );
            return true;
        }

        static async Task<bool> Tun(IAppMehr app, string text, Func<string, Ergebnis> tu, Func<Ergebnis, string> fertig)
        {
            var o = app.Spielordner;
            Modwacht.Lauf = new Lauf { Text = text, Fest = true };
            Modwacht.Melden();
            try
            {
                Ergebnis r = null;
                if (!await app.Arbeite(text, () => r = tu(o)))
                    return false;
                app.Meldung(fertig(r));
                if (r.Hinweise.Count > 0)
                    app.Hinweis(T.X("Fertig, mit einem Hinweis", "Done, with a note"), string.Join("\n\n", r.Hinweise));
                return true;
            }
            finally
            {
                Modwacht.Lauf = null;
                await Modwacht.Vergleichen(app);
                app.SpielNeuLesen();
            }
        }

        public static async Task<bool> Zurueck(IAppMehr app, Stueck s, string auf)
        {
            if (
                !Bereit(app)
                || !app.Frage(
                    T.X("Zurück zur vorigen Version?", "Back to the previous version?"),
                    s.Name
                        + ": "
                        + s.Version
                        + " → "
                        + auf
                        + T.X(
                            "\n\nWas du mit dem Mod gesammelt hast, bleibt. Danach bleibt diese Version, bis du sie selbst aktualisierst.",
                            "\n\nWhat you collected with the mod stays. After that this version stays until you update it yourself."
                        ),
                    T.X("Zurückholen", "Bring back"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return false;
            return await Tun(
                app,
                T.X("Vorige Version wird zurückgeholt …", "Bringing back the previous version …"),
                o => Einbau.Zurueck(o, s.Id),
                r => s.Name + T.X(" ist wieder auf Version ", " is back on version ") + r.Version + "."
            );
        }

        public static async Task<bool> Entfernen(IAppMehr app, Stueck s)
        {
            if (!Bereit(app))
                return false;
            var o = app.Spielordner;
            var text =
                s.Name
                + " "
                + s.Version
                + T.X(
                    " wird aus dem Spiel genommen und in den Ordner „Ancaria-Rueckweg“ gelegt. Baust du es später wieder ein, ist alles noch da, was du damit gesammelt hast.",
                    " is taken out of the game and put into the folder “Ancaria-Rueckweg”. If you install it again later, everything you collected with it is still there."
                );
            if (s.Id == Bestand.Bild || s.Id == Bestand.Gear)
                text +=
                    T.X("\n\nAchtung: Ohne ", "\n\nCareful: without ")
                    + s.Name
                    + T.X(" laufen deine Mods nicht mehr.", " your mods no longer run.");
            else
            {
                var da = ModListe.VomSpiel(o);
                HashSet<string> an;
                try
                {
                    an = GearZustand.Lesen(o).Angeschaltet(da);
                }
                catch (HinweisFehler)
                {
                    an = new HashSet<string>();
                }
                var ab = ModListe.Abhaengige(s.Id, da, an);
                if (ab.Count > 0)
                    text +=
                        T.X("\n\nDiese Mods brauchen es und laufen dann nicht mehr: ", "\n\nThese mods need it and will no longer run: ")
                        + string.Join(", ", ab.Select(x => x.Anzeigename))
                        + ".";
            }
            if (s.Vermerk != null && s.Art != PaketArt.GearMod && s.Vermerk.Originale.Count > 0)
                text +=
                    T.X(
                        "\n\nDie Dateien, die vorher da waren, kommen genau so zurück: ",
                        "\n\nThe files that were there before come back exactly as they were: "
                    )
                    + PaketPruefung.Liste(s.Vermerk.Originale, 5)
                    + ".";
            if (EigeneMods.Zu(EigeneMods.Fuer(o), s) != null)
                text += T.X("\n\nDie Quelle bleibt unter „Eigene Quellen“ gemerkt.", "\n\nThe source stays listed under “Own sources”.");
            if (!app.Frage(s.Name + T.X(" entfernen?", ": remove?"), text, T.X("Entfernen", "Remove"), T.X("Abbrechen", "Cancel")))
                return false;
            return await Tun(
                app,
                T.X("Wird entfernt …", "Removing …"),
                x => Einbau.Entfernen(x, s.Id),
                r => s.Name + T.X(" ist aus dem Spiel genommen.", " was taken out of the game.")
            );
        }

        public static Border Balken()
        {
            var t = Bau.Text("");
            t.VerticalAlignment = VerticalAlignment.Center;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.TextWrapping = TextWrapping.NoWrap;
            var b = new ProgressBar
            {
                Minimum = 0,
                Maximum = 1,
                Margin = new Thickness(0, 8, 0, 0),
            };
            System.Windows.Automation.AutomationProperties.SetName(b, T.X("Fortschritt", "Progress"));
            Lauf l() => Modwacht.Lauf;
            var halt = Bau.Knopf(
                T.X("Abbrechen", "Cancel"),
                () => l()?.Halt.Cancel(),
                T.X("Hört auf, bevor etwas am Spiel geändert wird.", "Stops before anything in the game is changed.")
            );
            halt.Margin = new Thickness(16, 0, 0, 0);
            halt.VerticalAlignment = VerticalAlignment.Center;
            var d = new DockPanel();
            DockPanel.SetDock(halt, Dock.Right);
            d.Children.Add(halt);
            d.Children.Add(Bau.Stapel(t, b));
            var k = Bau.Karte(d, new Thickness(0, 0, 0, 14));
            k.Padding = new Thickness(16, 10, 12, 12);
            k.BorderBrush = Bau.Farbe("Gold");
            void Setzen()
            {
                var x = l();
                k.Visibility = x == null || x.Fragt ? Visibility.Collapsed : Visibility.Visible;
                if (x == null)
                    return;
                t.Text = x.Halt.IsCancellationRequested ? T.X("Wird abgebrochen …", "Cancelling …") : x.Text;
                b.IsIndeterminate = false;
                b.Value = Math.Max(0, x.Anteil);
                b.Visibility = x.Anteil >= 0 ? Visibility.Visible : Visibility.Collapsed;
                halt.IsEnabled = !x.Halt.IsCancellationRequested;
                halt.Visibility = x.Fest ? Visibility.Collapsed : Visibility.Visible;
            }
            var uhr = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            uhr.Tick += (o, e) => Setzen();
            k.Loaded += (o, e) =>
            {
                Setzen();
                uhr.Start();
            };
            k.Unloaded += (o, e) => uhr.Stop();
            Setzen();
            return k;
        }
    }
}
