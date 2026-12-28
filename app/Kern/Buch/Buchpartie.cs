using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Netz;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        Sitzung sitzung;
        string partiecode;
        Task letzte = Task.CompletedTask;
        readonly HashSet<int> dabei = new HashSet<int>();
        readonly List<string> verlauf = new List<string>();
        public NetzUmgebung Netz = NetzUmgebung.AusArgumenten(Environment.GetCommandLineArgs());

        public Action Zumachen = () => { },
            Dochnicht = () => { };

        public bool Beschaeftigt => sitzung != null || karte != null;
        public bool Einladend => sitzung != null;
        public bool Kartig => karte != null;
        public bool Verbunden => sitzung is Sitzung s && s.Stand.Plaetze.Any(p => p.Lage == Netz_Da || p.Lage == Netz_Weg);
        const Ancaria.Kern.Netz.Lage Netz_Da = Ancaria.Kern.Netz.Lage.Verbunden,
            Netz_Weg = Ancaria.Kern.Netz.Lage.Unterbrochen;

        void Partiewerkzeuge()
        {
            Steckbrief.PaketCode = o =>
            {
                var da = ModListe.VomSpiel(o).Where(m => m.Id != Bote).ToList();
                var z = GearZustand.Lesen(o);
                return Paketcode.Packen(Paketcode.AusSpiel("", da, z, z.Angeschaltet(da)));
            };
            werkzeuge["partie"] = d => Partie();
            werkzeuge["partieladen"] = d => Gang(T.X("Ich sehe mir dein Spiel an …", "Looking at your game …"), g =>
                {
                    if (sitzung == null)
                        Beginnen(
                            b =>
                            {
                                var s = Sitzung.AlsGastgeber(Netz.Kopie(), b);
                                s.Einladen();
                                return s;
                            },
                            null
                        );
                    else if (sitzung.Einladen() == 0)
                        throw new HinweisFehler(T.X("Mehr als drei Freunde gehen nicht.", "More than three friends are not possible."));
                    return Partie();
                });
            werkzeuge["partiebei"] = d =>
            {
                var code = S(d, "code") ?? "";
                var u = Sitzung.Pruefen(code);
                if (u != Sitzung.CodeUrteil.Einladung)
                    throw new HinweisFehler(Texte.Urteil(u, false));
                return Gang(T.X("Ich sehe mir dein Spiel an …", "Looking at your game …"), g =>
                {
                    Beginnen(b => Sitzung.AlsGast(Netz.Kopie(), code, b), code);
                    return Partie();
                });
            };
            werkzeuge["partienochmal"] = d =>
            {
                var code = partiecode ?? throw new HinweisFehler("?");
                return Gang(T.X("Einen Moment …", "One moment …"), g =>
                {
                    Aufhoeren();
                    Beginnen(b => Sitzung.AlsGast(Netz.Kopie(), code, b), code);
                    return Partie();
                });
            };
            werkzeuge["partieantwort"] = d =>
            {
                var t = S(d, "text") ?? "";
                var u = Sitzung.Pruefen(t);
                if (u != Sitzung.CodeUrteil.Antwort)
                    throw new HinweisFehler(Texte.Urteil(u, true));
                if (sitzung?.AntwortEingeben(t) != true)
                    throw new HinweisFehler(Texte.AntwortPasstNicht);
                return Partie();
            };
            werkzeuge["partieplatz"] = d =>
            {
                sitzung?.Entfernen(Z(d, "nr", 0));
                Thread.Sleep(150);
                return Partie();
            };
            werkzeuge["partieende"] = d =>
            {
                Aufhoeren();
                return Partie();
            };
            werkzeuge["partiefrei"] = d =>
            {
                sitzung?.Freigeben();
                return Partie();
            };
            werkzeuge["partievergleich"] = d => Gang(T.X("Ich vergleiche noch einmal …", "Comparing again …"), g =>
                {
                    sitzung?.Aktualisieren(Steckbrief.Lesen(O));
                    return Partie();
                });
            werkzeuge["partieverlauf"] = d =>
            {
                lock (verlauf)
                    return string.Join("\r\n", verlauf);
            };
            werkzeuge["partiehosts"] = d =>
            {
                var o = O;
                if (B(d, "an"))
                    HostsEintrag.Setzen(o);
                else
                    HostsEintrag.Zurueck(o);
                return Partie();
            };
            werkzeuge["weisen"] = d => Weisen();
            werkzeuge["weisemerken"] = d =>
            {
                var o = O;
                var g = Gemerkt.Lesen();
                var w = Spielweisen.Speichern(g, Frei(g, Name(d)), o, ModListe.VomSpiel(o));
                return T1("w", Weisen(), "id", w.Id, "n", w.Name);
            };
            werkzeuge["weisean"] = d =>
            {
                var o = O;
                Spiel.MussAusSein(o);
                var g = Gemerkt.Lesen();
                var w = Weise(g, S(d, "id"));
                Spielweisen.Umstellen(g, w, o, ModListe.VomSpiel(o));
                var st = Nachgleichen(o, out var hinweis);
                return T1("w", Weisen(), "stuecke", st, "hinweis", hinweis);
            };
            werkzeuge["weisename"] = d =>
            {
                var o = O;
                var g = Gemerkt.Lesen();
                var w = Weise(g, S(d, "id"));
                if (w.Fest)
                    throw new HinweisFehler("?");
                if (Spielweisen.Automatisch(w))
                {
                    var alt = w.Id;
                    w.Id = "eigen-" + Guid.NewGuid().ToString("N").Substring(0, 10);
                    w.Text = "";
                    if (g.AktivIn(o) == alt)
                        g.AktivSetzen(o, w.Id);
                }
                var n = Name(d);
                w.Name = "";
                w.Name = Frei(g, n);
                g.Schreiben();
                return T1("w", Weisen(), "id", w.Id, "n", w.Name);
            };
            werkzeuge["weiseweg"] = d =>
            {
                var o = O;
                var g = Gemerkt.Lesen();
                var w = Weise(g, S(d, "id"));
                if (w.Fest)
                    throw new HinweisFehler("?");
                g.Spielweisen.Remove(w);
                if (g.AktivIn(o) == w.Id)
                    g.AktivSetzen(o, null);
                g.Schreiben();
                return Weisen();
            };
            werkzeuge["modcode"] = d =>
            {
                var o = O;
                var da = ModListe.VomSpiel(o);
                var z = GearZustand.Lesen(o);
                var id = S(d, "id");
                return Paketcode.Packen(
                    id == null
                        ? Paketcode.AusSpiel("", da, z, z.Angeschaltet(da))
                        : Paketcode.AusSpielweise(Weise(Gemerkt.Lesen(), id), da, z)
                );
            };
            werkzeuge["modvergleich"] = d => Angleichen(S(d, "code") ?? "");
            werkzeuge["modcodemerken"] = d =>
            {
                var p = Paketcode.Auspacken(S(d, "code") ?? "");
                var g = Gemerkt.Lesen();
                var w = Spielweisen.AusPaket(p, Frei(g, Name(d)));
                g.Spielweisen.Add(w);
                g.Schreiben();
                return T1("w", Weisen(), "id", w.Id, "n", w.Name);
            };
            aufraeumen.Add(Aufhoeren);
            aufraeumen.Add(() => letzte.Wait(3500));
        }

        void Beginnen(Func<Steckbrief, Sitzung> neu, string code)
        {
            Aufhoeren();
            letzte.Wait(4000);
            var s = neu(Steckbrief.Lesen(O));
            partiecode = code;
            lock (dabei)
                dabei.Clear();
            lock (verlauf)
                verlauf.Clear();
            sitzung = s;
            s.Protokoll += t =>
            {
                lock (verlauf)
                {
                    verlauf.Add(t);
                    if (verlauf.Count > 300)
                        verlauf.RemoveAt(0);
                }
            };
            s.Geaendert += () =>
            {
                if (s != sitzung)
                    return;
                var b = s.Stand;
                if (
                    s.Gast
                    && !s.Freigegeben
                    && b.Plaetze.Any(p => p.Anderer != null && Abgleich.Vergleichen(s.Eigener, p.Anderer, false).Farbe == Ampel.Gruen)
                )
                    s.Freigeben();
                foreach (var p in b.Plaetze)
                {
                    bool da;
                    lock (dabei)
                    {
                        da = p.Lage == Netz_Da && dabei.Add(p.Nr);
                        if (p.Lage != Netz_Da && p.Lage != Netz_Weg)
                            dabei.Remove(p.Nr);
                    }
                    if (da)
                        Nachricht(
                            T1(
                                "ereignis",
                                "start",
                                "text",
                                s.Gast
                                    ? T.X("Du bist mit dem Gastgeber verbunden.", "You are connected to the host.")
                                    : T.X("Dein Freund ist verbunden.", "Your friend is connected.")
                            )
                        );
                }
            };
            s.Starten();
            new Thread(() => Nachsehen(s)) { IsBackground = true, Name = "Vergleich" }.Start();
        }

        void Nachsehen(Sitzung s)
        {
            string Abdruck()
            {
                try
                {
                    var o = Spielordner;
                    var m = Path.Combine(o, "mods");
                    return o
                        + string.Join(
                            "|",
                            new[] { "sacred.exe", "ddraw.dll", "SacredGear.dll", @"mods\gear_mods.json" }.Select(f =>
                                File.GetLastWriteTimeUtc(Path.Combine(o, f)).Ticks
                            )
                        )
                        + (
                            Directory.Exists(m)
                                ? string.Join(
                                    "|",
                                    Directory.GetDirectories(m).Select(d => d + File.GetLastWriteTimeUtc(Path.Combine(d, "mod.lua")).Ticks)
                                )
                                : ""
                        );
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    return null;
                }
            }
            var alt = Abdruck();
            while (s == sitzung)
            {
                Thread.Sleep(2500);
                var neu = Abdruck();
                if (neu == null || neu == alt)
                    continue;
                Thread.Sleep(700);
                if (neu != Abdruck() || s != sitzung)
                    continue;
                alt = neu;
                try
                {
                    s.Aktualisieren(Steckbrief.Lesen(O));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler) { }
            }
        }

        void Aufhoeren()
        {
            var s = sitzung;
            sitzung = null;
            if (s != null)
                letzte = Task.Run(() => s.Beenden(3000));
        }

        static string Nachricht1(string code) =>
            T.X(
                "Komm in meine Sacred-Partie!\r\n1. Öffne Ancaria und klick auf der Startseite auf „Mit Freunden spielen“.\r\n2. Füge diesen Code ein: ",
                "Join my Sacred game!\r\n1. Open Ancaria and click “Play with friends” on the start page.\r\n2. Paste this code: "
            )
            + code
            + T.X("\r\nDer Code ist nur für dich. Gib ihn bitte nicht weiter.", "\r\nThe code is only for you. Please do not pass it on.");

        object Partie()
        {
            var o = O;
            var s = sitzung;
            if (s == null)
                return T1("art", "keine");
            var b = s.Stand;
            string Farbe(Ampel a) =>
                a == Ampel.Gruen ? "gut"
                : a == Ampel.Gelb ? "achtung"
                : "stopp";
            object Vergleich(PlatzBild p)
            {
                if (p.Anderer == null)
                    return null;
                var g = Abgleich.Vergleichen(s.Eigener, p.Anderer, !s.Gast);
                return T1(
                    "s",
                    Farbe(g.Farbe),
                    "t",
                    Texte.AmpelKurz(g.Farbe),
                    "paket",
                    s.Gast && !string.IsNullOrEmpty(p.Anderer.Paket) && g.Punkte.Any(x => x.Einzeln.Count > 0) ? p.Anderer.Paket : null,
                    "punkte",
                    g.Punkte.Select(x =>
                            T1(
                                "s",
                                Farbe(x.Farbe),
                                "n",
                                x.Titel,
                                "t",
                                x.Text,
                                "schritt",
                                x.Schritt,
                                "einzeln",
                                x.Einzeln.Select(e => T1("s", Farbe(e.Farbe), "n", e.Name, "t", e.Text, "schritt", e.Schritt)).ToArray()
                            )
                        )
                        .ToArray()
                );
            }
            string Lampe(PlatzBild p) =>
                p.Lage == Netz_Da ? "gut"
                : p.Lage == Ancaria.Kern.Netz.Lage.Fehler ? "stopp"
                : p.Lage == Netz_Weg
                || p.Lage == Ancaria.Kern.Netz.Lage.AntwortZeigen
                || p.Grund == Grund.FreundWeg
                || p.Grund == Grund.FreundBeendet
                || p.Grund == Grund.CodeNeu
                    ? "achtung"
                : "wartet";
            var sp = b.Spiel;
            var pl = b
                .Plaetze.Select(p =>
                    T1(
                        "nr",
                        p.Nr,
                        "s",
                        Lampe(p),
                        "kurz",
                        Texte.Kurz(p, s.Gast),
                        "lang",
                        Texte.Lang(p, s.Gast),
                        "code",
                        p.Code,
                        "brief",
                        p.Code == "" ? "" : Nachricht1(p.Code),
                        "antwort",
                        p.Lage == Ancaria.Kern.Netz.Lage.AntwortZeigen ? p.Antwort : "",
                        "ping",
                        p.Lage == Netz_Da && p.Ping >= 0 ? p.Ping : -1,
                        "da",
                        p.Lage == Netz_Da || p.Lage == Netz_Weg,
                        "fehler",
                        p.Lage == Ancaria.Kern.Netz.Lage.Fehler,
                        "ab",
                        Vergleich(p)
                    )
                )
                .ToArray();
            string Zahl() =>
                T.X("„", "“")
                + sp.Name
                + T.X("“, ", "”, ")
                + sp.Spieler
                + T.X(" von ", " of ")
                + sp.Hoechstens
                + T.X(" Spielern.", " players.");
            string satz;
            bool offen;
            if (s.Gast)
            {
                offen = b.InDerListe && sp != null;
                satz =
                    offen ? Zahl() + T.X(" Sie steht in deiner Spieleliste.", " It is in your game list.")
                    : sp == null
                        ? T.X(
                            "Der Gastgeber hat noch keine Partie offen. Sobald er sie öffnet, erscheint sie bei dir.",
                            "The host has no game open yet. As soon as they open it, it appears for you."
                        )
                    : !s.Freigegeben
                        ? T.X(
                            "Der Gastgeber hat eine Partie offen. Sieh dir zuerst den Vergleich an.",
                            "The host has a game open. Look at the comparison first."
                        )
                    : T.X("Gleich steht sie in deiner Spieleliste.", "It will be in your game list in a moment.");
            }
            else
            {
                offen = sp != null;
                satz =
                    offen
                        ? Zahl()
                            + T.X(" Verbundene Freunde sehen sie in ihrer Spieleliste.", " Connected friends see it in their game list.")
                    : b.ServerOhneMeldung
                        ? T.X(
                            "Sacred hat eine Partie offen, aber SacredBild meldet sie nicht. Prüf, ob in der SacredBild.ini unter [Net] Relay=1 steht, und starte das Spiel neu.",
                            "Sacred has a game open, but SacredBild does not announce it. Check that SacredBild.ini says Relay=1 under [Net], and restart the game."
                        )
                    : T.X("Noch nicht offen. Ich erkenne sie von selbst.", "Not open yet. I notice it by myself.");
            }
            return T1(
                "art",
                s.Gast ? "freund" : "gastgeber",
                "kaputt",
                b.Kaputt ? Texte.Kaputt : null,
                "plaetze",
                pl,
                "mehr",
                !s.Gast && b.Plaetze.Count < Sitzung.MaxFreunde && !b.Kaputt,
                "offen",
                offen,
                "satz",
                satz,
                "frei",
                s.Freigegeben,
                "hosts",
                !HostsEintrag.Moeglich(o) ? null : (object)HostsEintrag.Da(o)
            );
        }

        static string Name(Dictionary<string, object> d)
        {
            var n = S(d, "name")?.Trim();
            return string.IsNullOrEmpty(n) ? throw new HinweisFehler(T.X("Gib zuerst einen Namen ein.", "Enter a name first."))
                : n.Length > 60 ? n.Substring(0, 60)
                : n;
        }

        Spielweise Weise(Gemerkt g, string id) =>
            Spielweisen.Feste(Mods()).Concat(g.Spielweisen).FirstOrDefault(x => x.Id == id)
            ?? throw new HinweisFehler(T.X("Diese Mod-Auswahl gibt es nicht mehr.", "This mod selection no longer exists."));

        string Frei(Gemerkt g, string n)
        {
            var alle = g.Spielweisen.Select(w => w.Name).Concat(Spielweisen.Feste(Mods()).Select(w => w.Name)).ToList();
            if (!alle.Contains(n, StringComparer.CurrentCultureIgnoreCase))
                return n;
            for (int i = 2; ; i++)
                if (!alle.Contains(n + " " + i, StringComparer.CurrentCultureIgnoreCase))
                    return n + " " + i;
        }

        object Weisen()
        {
            var o = O;
            var da = Mods();
            var g = Gemerkt.Lesen();
            Spielweisen.Beschriften(g);
            var aktiv = g.AktivIn(o);
            return Spielweisen
                .Feste(da)
                .Concat(g.Spielweisen)
                .Select(w =>
                {
                    var z = Spielweisen.Ziel(w, da);
                    return T1(
                        "id",
                        w.Id,
                        "n",
                        w.Name,
                        "t",
                        w.Text,
                        "fest",
                        w.Fest,
                        "aktiv",
                        w.Id == aktiv,
                        "mods",
                        da.Where(m => z.Contains(m.Id))
                            .Select(m => m.Anzeigename)
                            .OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)
                            .ToArray(),
                        "fehlt",
                        Spielweisen
                            .Fehlend(w, da)
                            .Select(i => T1("i", i, "n", ModTexte.Name(i) ?? Kat.Suche(i)?.Name ?? i, "holbar", Kat.Suche(i) != null))
                            .ToArray()
                    );
                })
                .ToArray();
        }

        object Angleichen(string text)
        {
            var o = O;
            var p = Paketcode.Auspacken(text);
            var da = ModListe.VomSpiel(o);
            var v = Paketcode.Vergleichen(p, da, GearZustand.Lesen(o), out var mehr);
            return T1(
                "n",
                p.Name,
                "gleich",
                v.Count(x => x.Lage == Paketcode.Lage.Passt),
                "zeilen",
                v.OrderBy(x => x.Lage == Paketcode.Lage.Passt ? 1 : 0)
                    .Select(x =>
                        T1(
                            "i",
                            x.Id,
                            "n",
                            x.Name,
                            "t",
                            x.Satz,
                            "s",
                            x.Lage == Paketcode.Lage.Passt ? "gut"
                                : x.Lage == Paketcode.Lage.Fehlt || x.Lage == Paketcode.Lage.ZuAlt ? "stopp"
                                : "achtung",
                            "holen",
                            (x.Lage == Paketcode.Lage.Fehlt || x.Lage == Paketcode.Lage.ZuAlt) && Kat.Suche(x.Id) != null
                        )
                    )
                    .ToArray(),
                "mehr",
                mehr.Select(m => m.Anzeigename).ToArray()
            );
        }
    }
}
