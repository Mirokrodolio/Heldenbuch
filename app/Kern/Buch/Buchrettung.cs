using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Rettung;
using Ancaria.Kern.Startzentrale;
using Fund = Ancaria.Kern.Rettung.Fund;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        sealed class Suche
        {
            public string Ordner,
                Fehler,
                Warum;
            public Suchwunsch Wunsch;
            public volatile Suchstand Stand;
            public Fund Ergebnis;
            public volatile bool Laeuft = true;
            public readonly CancellationTokenSource Halt = new CancellationTokenSource();
            public Dictionary<string, string> Namen = new Dictionary<string, string>();
            public readonly Dictionary<int, List<string>> Aus = new Dictionary<int, List<string>>();
            public Thread Faden;
        }

        sealed class Melder : IProgress<Suchstand>
        {
            readonly Action<Suchstand> tu;

            public Melder(Action<Suchstand> tu)
            {
                this.tu = tu;
            }

            public void Report(Suchstand s) => tu(s);
        }

        Suche suche;
        Vorfall vorfall;
        CancellationTokenSource probe;

        void Rettungswerkzeuge()
        {
            werkzeuge["rettung"] = d =>
            {
                Vorfaelle();
                return Rettung();
            };
            werkzeuge["rettungstand"] = d => Rettung();
            werkzeuge["vorfall"] = d =>
            {
                Vorfaelle();
                return vorfall == null
                    ? null
                    : T1(
                        "satz",
                        vorfall.Satz,
                        "schritt",
                        Naechster(O, vorfall),
                        "rat",
                        Startklar.Pruefen(O, Geschuetzt()).FirstOrDefault(p => p.Id == "vorspann")?.Text,
                        "art",
                        vorfall.Art == VorfallArt.ModFehler ? "mod"
                            : vorfall.Art == VorfallArt.Haenger ? "haenger"
                            : vorfall.Art == VorfallArt.Sofortweg ? "sofortweg"
                            : "absturz"
                    );
            };
            werkzeuge["rettungsuche"] = d =>
            {
                Suchen(S(d, "stand"), B(d, "lang"));
                return Rettung();
            };
            werkzeuge["rettunghalt"] = d =>
            {
                suche?.Halt.Cancel();
                return Rettung();
            };
            werkzeuge["rettungweg"] = d =>
            {
                if (suche?.Laeuft != true)
                    suche = null;
                return Rettung();
            };
            werkzeuge["rettungaus"] = d =>
            {
                var ids = L(d, "ids").Select(x => x.ToString()).ToList();
                var weg = Eingriff.Ausschalten(O, ids);
                if (weg.Count == 0)
                    weg = ids;
                int n = Z(d, "fund", -1);
                if (n >= 0 && suche != null)
                    suche.Aus[n] = weg;
                Erledigt();
                return Mitstuecken(Rettung());
            };
            werkzeuge["rettungan"] = d =>
            {
                int n = Z(d, "fund", -1);
                if (suche != null && suche.Aus.TryGetValue(n, out var l))
                {
                    Eingriff.Einschalten(O, l);
                    suche.Aus.Remove(n);
                }
                return Mitstuecken(Rettung());
            };
            werkzeuge["rettungok"] = d =>
            {
                Erledigt();
                return Rettung();
            };
            werkzeuge["rettungauto"] = d =>
            {
                Probelauf.Eingeschaltet = B(d, "wert");
                return Rettung();
            };
            werkzeuge["rettunglog"] = d =>
            {
                var p = suche?.Ergebnis?.Protokolle;
                if (p == null || !Directory.Exists(p))
                    throw new HinweisFehler(T.X("Diese Protokolle gibt es nicht mehr.", "These logs no longer exist."));
                Oeffnen(p);
                return null;
            };
            werkzeuge["holenpruefung"] = d =>
            {
                var ids = L(d, "ids").Select(x => x.ToString()).ToList();
                return Gang("", g => Nachpruefen(g, ids), false);
            };
            werkzeuge["modlisteretten"] = d => Gang(T.X("Einen Moment …", "One moment …"), ListeRetten);
            aufraeumen.Add(() =>
            {
                probe?.Cancel();
                var s = suche;
                if (s?.Laeuft == true)
                {
                    s.Halt.Cancel();
                    s.Faden?.Join(9000);
                }
            });
        }

        object Mitstuecken(object r)
        {
            if (r is Dictionary<string, object> t)
            {
                t["stuecke"] = Nachgleichen(O, out var hinweis);
                t["achtung"] = hinweis;
            }
            return r;
        }

        void Vorfaelle()
        {
            try
            {
                var o = O;
                if (suche?.Laeuft != true)
                    Probeschloss.Aufraeumen(o);
                vorfall = Spiel.Laeuft(o) ? null : Rueckblick.Letzter(o);
            }
            catch (Exception e) when (Normal(e))
            {
                vorfall = null;
            }
        }

        void Erledigt()
        {
            if (vorfall != null)
                Rueckblick.Erledigen(vorfall);
            vorfall = null;
        }

        List<string> ZuletztNeu(string o)
        {
            try
            {
                var da = ModListe.VomSpiel(o);
                return Rueckblick.ZuletztGeaendert(o, da, GearZustand.Lesen(o).Angeschaltet(da));
            }
            catch (Exception e) when (Normal(e))
            {
                return new List<string>();
            }
        }

        void Suchen(string stand, bool lang)
        {
            var o = O;
            if (suche?.Laeuft == true)
                return;
            if (!Spiel.Info(o).ModsMoeglich)
                throw new HinweisFehler(
                    T.X(
                        "Gerade laufen keine Mods, also gibt es auch keinen Schuldigen. Dafür braucht es Sacred Gear.",
                        "No mods are running, so there is no culprit either. Mods need Sacred Gear."
                    )
                );
            if (Spiel.Laeuft(o))
                throw new HinweisFehler(T.X("Beende erst Sacred, dann kann ich suchen.", "Quit Sacred first, then I can search."));
            probe?.Cancel();
            var s = new Suche
            {
                Ordner = o,
                Wunsch = new Suchwunsch
                {
                    Stand = string.IsNullOrEmpty(stand) ? null : stand,
                    Gruendlich = lang,
                    Verdaechtig = ZuletztNeu(o),
                },
                Stand = new Suchstand { Text = T.X("Einen Moment …", "One moment …") },
            };
            foreach (var m in ModListe.VomSpiel(o))
                s.Namen[m.Id] = m.Anzeigename;
            suche = s;
            s.Faden = new Thread(() =>
            {
                try
                {
                    s.Ergebnis = Schuldsuche.Suchen(o, s.Wunsch, new Melder(x => s.Stand = x), s.Halt.Token);
                }
                catch (Exception e)
                {
                    s.Fehler = e.Message;
                }
                if (s.Ergebnis?.Art == FundArt.Abgebrochen)
                {
                    if (s.Warum == null)
                    {
                        if (suche == s)
                            suche = null;
                    }
                    else
                        s.Ergebnis.Grund = s.Warum;
                }
                else if (s.Ergebnis != null)
                    Nachricht(T1("ereignis", "start", "text", T.X("Suche fertig: ", "Search done: ") + s.Ergebnis.Titel));
                s.Laeuft = false;
            })
            {
                IsBackground = true,
                Name = "Schuldsuche",
            };
            s.Faden.Start();
        }

        void SucheWeicht()
        {
            probe?.Cancel();
            var s = suche;
            if (s?.Laeuft != true)
                return;
            s.Warum = T.X("Du wolltest spielen, deshalb habe ich die Suche angehalten.", "You wanted to play, so I stopped the search.");
            s.Halt.Cancel();
            s.Faden?.Join(9000);
        }

        static string Dauer(TimeSpan t) =>
            t.TotalSeconds < 100
                ? (int)t.TotalSeconds + T.X(" Sekunden", " seconds")
                : (int)t.TotalMinutes + ":" + t.Seconds.ToString("00") + T.X(" Minuten", " minutes");

        object Rettung()
        {
            var o = O;
            var s = suche;
            if (s != null && s.Ordner != o && !s.Laeuft)
                suche = s = null;
            var i = Spiel.Info(o);
            string N(string id) => s.Namen.TryGetValue(id, out var n) ? n : id;
            string Starts(int n) => n == 1 ? T.X("1 Probestart", "1 test start") : n + T.X(" Probestarts", " test starts");
            if (s?.Laeuft == true)
            {
                var z = s.Stand;
                return T1(
                    "lage",
                    "sucht",
                    "text",
                    s.Halt.IsCancellationRequested ? T.X("Ich räume auf …", "Cleaning up …") : z.Text,
                    "anteil",
                    z.Anteil,
                    "zahl",
                    z.Gesamt == 0 ? null : (object)z.Verdaechtig,
                    "von",
                    z.Gesamt,
                    "zeit",
                    z.Starts == 0 ? "" : Starts(z.Starts) + ", " + Dauer(z.Zeit),
                    "mods",
                    z.Verdacht.OrderBy(x => N(x.Key), StringComparer.CurrentCultureIgnoreCase)
                        .Select(x =>
                            T1(
                                "n",
                                N(x.Key),
                                "l",
                                x.Value <= 0.004 ? "frei"
                                    : x.Value > 0.3 && z.Verdaechtig < z.Gesamt ? "heiss"
                                    : ""
                            )
                        )
                        .ToArray()
                );
            }
            if (s != null && s.Ergebnis == null)
                return T1("lage", "fertig", "fehler", s.Fehler, "funde", new object[0]);
            if (s != null)
            {
                var l = new List<object>();
                var e = s.Ergebnis;
                int nr = 0;
                for (var f = e; f != null; f = f.Weiterer, nr++)
                {
                    var k = new List<object>();
                    void K(string t, params string[] ids) => k.Add(T1("t", t, "ids", ids));
                    s.Aus.TryGetValue(nr, out var aus);
                    string An(string t) => T.X("„", "“") + t + T.X("“", "”");
                    if (f.Art == FundArt.Schuldig)
                        K(T.X("Diesen Mod ausschalten", "Switch this mod off"), f.Mods.ToArray());
                    if (f.Art == FundArt.Paar)
                    {
                        K(An(N(f.Vorschlag)) + T.X(" ausschalten", ": switch off"), f.Vorschlag);
                        K(T.X("Lieber ", "Rather ") + An(N(f.Mods[0])), f.Mods[0]);
                    }
                    if (f.Art == FundArt.ModFehler)
                        K(
                            f.Mods.Count == 1
                                ? T.X("Diesen Mod ausschalten", "Switch this mod off")
                                : T.X("Diese ", "Switch these ") + f.Mods.Count + T.X(" Mods ausschalten", " mods off"),
                            f.Mods.ToArray()
                        );
                    l.Add(
                        T1(
                            "art",
                            f.Art.ToString(),
                            "titel",
                            f.Titel,
                            "satz",
                            f.Satz,
                            "rat",
                            f.Rat,
                            "aus",
                            aus?.Select(N).ToArray(),
                            "knoepfe",
                            k.ToArray()
                        )
                    );
                }
                return T1(
                    "lage",
                    "fertig",
                    "funde",
                    l.ToArray(),
                    "lang",
                    s.Wunsch.Gruendlich,
                    "zeit",
                    e.Starts > 0
                        ? Starts(e.Starts) + ", " + Dauer(e.Dauer) + (e.Stand != null ? T.X(", mit ", ", with ") + e.StandName : "")
                        : "",
                    "stelle",
                    e.Stelle,
                    "log",
                    e.Protokolle != null,
                    "neben",
                    e.Fehler.Where(f => !(e.Art == FundArt.ModFehler && e.Mods.Contains(f.Id)))
                        .Take(4)
                        .Select(f => f.Satz(N(f.Id)))
                        .ToArray()
                );
            }
            var v = vorfall;
            var neu = v == null || v.OhneMods || v.Art == VorfallArt.ModFehler ? new List<string>() : ZuletztNeu(o);
            var schwer =
                v?.Art == VorfallArt.ModFehler
                    ? v.Fehler.Where(f => f.Schwer).Select(f => f.Id).DefaultIfEmpty(v.Fehler[0].Id).Distinct().ToArray()
                    : new string[0];
            return T1(
                "lage",
                "bereit",
                "kann",
                i.ModsMoeglich,
                "bildfehlt",
                i.ModsMoeglich && Umschalter.BildZumProbieren(o) == null,
                "laeuft",
                i.Laeuft,
                "auto",
                Probelauf.Eingeschaltet,
                "staende",
                Spielstaende.Liste(o).Select(x => T1("d", x.Datei, "n", x.Titel + ": " + x.Kurz)).ToArray(),
                "vorfall",
                v == null
                    ? null
                    : T1(
                        "art",
                        v.Art == VorfallArt.ModFehler ? "mod"
                            : v.Art == VorfallArt.Haenger ? "haenger"
                            : "absturz",
                        "satz",
                        v.Satz,
                        "hinweis",
                        v.Hinweis,
                        "schwer",
                        schwer,
                        "schwername",
                        string.Join(", ", schwer.Select(v.Name)),
                        "neu",
                        neu.ToArray(),
                        "neuname",
                        string.Join(", ", neu.Select(v.Name)),
                        "ohne",
                        v.OhneMods
                    )
            );
        }

        object Nachpruefen(Arbeitsgang g, List<string> neu)
        {
            var o = O;
            if (!Probelauf.Eingeschaltet || neu.Count == 0 || suche?.Laeuft == true || Spiel.Laeuft(o) || !Spiel.Info(o).ModsMoeglich)
                return null;
            Dictionary<string, string> namen,
                fassung;
            List<string> an;
            Probeergebnis r;
            probe?.Cancel();
            using (var c = CancellationTokenSource.CreateLinkedTokenSource(g.Halt.Token))
                try
                {
                    probe = c;
                    var da = ModListe.VomSpiel(o);
                    namen = da.ToDictionary(m => m.Id, m => m.Anzeigename);
                    fassung = da.ToDictionary(m => m.Id, m => m.Version ?? "");
                    var ein = GearZustand.Lesen(o).Angeschaltet(da);
                    an = neu.Where(id => ein.Contains(id) || !namen.ContainsKey(id)).ToList();
                    if (an.Count == 0)
                        return null;
                    r = Probelauf.Machen(o, new Probewunsch { Neu = an }, c.Token);
                }
                catch (Exception e) when (Normal(e))
                {
                    return null;
                }
                finally
                {
                    if (probe == c)
                        probe = null;
                }
            {
                var jetzt = ModListe.VomSpiel(o).ToDictionary(m => m.Id, m => m.Version ?? "");
                if (an.Any(id => fassung.TryGetValue(id, out var f) && !(jetzt.TryGetValue(id, out var j) && j == f)))
                    return null;
            }
            if (r.Urteil == Rettung_Schlecht) { }
            else
            {
                if (r.Urteil == Ancaria.Kern.Rettung.Urteil.Gut && neu.Contains(Bestand.Bild))
                    Startzettel.Aendern(o, z =>
                    {
                        var x = Startklar.Abdruck(o);
                        if (!z.Gut.Contains(x))
                            z.Gut.Add(x);
                    });
                if (!string.IsNullOrEmpty(r.Satz))
                    g.Meldung(r.Satz);
                return null;
            }
            var mods = an.Where(namen.ContainsKey).ToList();
            var alt = an.Count == 1 ? Einbau.ZurueckZu(o, an[0]) : null;
            var k = new List<string> { T.X("So lassen", "Leave it") };
            if (mods.Count > 0)
                k.Add(mods.Count == 1 ? T.X("Mod ausschalten", "Switch mod off") : T.X("Neue Mods ausschalten", "Switch new mods off"));
            if (alt != null)
                k.Add(T.X("Zurück zu ", "Back to ") + alt);
            int n = g.Auswahl(
                T.X("Die neue Fassung macht Ärger", "The new version causes trouble"),
                r.Satz
                    + T.X(
                        "\n\nIch habe das Spiel nach dem Einbauen kurz unsichtbar gestartet. Deine Spielstände sind unberührt.",
                        "\n\nI started the game briefly and invisibly after installing. Your saves are untouched."
                    ),
                k.ToArray()
            );
            if (n == 0)
                return null;
            if (alt != null && n == k.Count - 1)
            {
                Einbau.Zurueck(o, an[0]);
                g.Meldung(T.X("Die vorige Fassung ist wieder da.", "The previous version is back."));
            }
            else
            {
                Eingriff.Ausschalten(o, mods);
                g.Meldung(T.X("Ausgeschaltet: ", "Switched off: ") + string.Join(", ", mods.Select(x => namen[x])));
                var satz = Nachgleichen(o, out var hinweis);
                if (satz != null)
                    g.Meldung(satz);
                if (hinweis != null)
                    g.Hinweis(T.X("Fertig, mit einem Hinweis", "Done, with a note"), hinweis);
            }
            return Danach(o);
        }

        const Ancaria.Kern.Rettung.Urteil Rettung_Schlecht = Ancaria.Kern.Rettung.Urteil.Schlecht;

        object ListeRetten(Arbeitsgang g)
        {
            var o = O;
            Spiel.MussAusSein(o);
            var alt = GearZustand.LetzteGute(o);
            var weg = T.X("Die beschädigte Datei wird umbenannt, nicht gelöscht. ", "The damaged file is renamed, not deleted. ");
            int n =
                alt != null
                    ? g.Auswahl(
                        T.X("Mod-Liste reparieren", "Repair the mod list"),
                        weg
                            + T.X("Ich habe eine heile Liste von ", "I have a good list from ")
                            + Dateien.Wann(alt.Item2)
                            + T.X(
                                ". Mit ihr sind deine Mods und ihre Einstellungen wieder wie damals.",
                                ". It brings your mods and their settings back to how they were then."
                            ),
                        T.X("Abbrechen", "Cancel"),
                        T.X("Ganz neu anfangen", "Start fresh"),
                        T.X("Heile Liste nehmen", "Use the good list")
                    )
                    : g.Auswahl(
                        T.X("Mod-Liste reparieren", "Repair the mod list"),
                        weg
                            + T.X(
                                "Eine ältere heile Liste habe ich leider nicht. Danach stellst du deine Mods neu ein.",
                                "I do not have an older good list. After that you set up your mods again."
                            ),
                        T.X("Abbrechen", "Cancel"),
                        T.X("Ganz neu anfangen", "Start fresh")
                    );
            if (n < 1)
                return null;
            GearZustand.Retten(o, n == 2 ? alt.Item1 : null);
            g.Meldung(
                n == 2
                    ? T.X("Die Mod-Liste ist wieder heil.", "The mod list is fine again.")
                    : T.X("Die Mod-Liste ist leer. Schalte deine Mods neu ein.", "The mod list is empty. Switch your mods on again.")
            );
            return Lage();
        }
    }
}
