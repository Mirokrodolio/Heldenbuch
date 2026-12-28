using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Armalion;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        const string ArmalionQuelle = "https://www.sacred-tribute.com/archive/";

        public string Armalionordner,
            Armalionziel;

        Armaort ArmaOrt() => Fassungen.Suchen(Armalionordner ?? Gemerkt.Lesen().Wort("armalion_ordner", null), Armalionziel);

        Armaort ArmaOrtMuss() =>
            ArmaOrt() ?? throw new HinweisFehler(T.X("Zeig mir zuerst deinen Armalion-Ordner.", "Show me your Armalion folder first."));

        void Armalionwerkzeuge()
        {
            werkzeuge["armalion"] = d => Armalion1();
            werkzeuge["armalionordner"] = d =>
            {
                var p = OrdnerSuchen(T.X("Ordner mit Armalion", "Folder with Armalion"));
                if (p == null)
                    return null;
                var o = Fassungen.Suchen(p);
                if (Beschaffen.Vorrat(p) && (o == null || o.Fehlt.Count > 0))
                {
                    Merken("armalion_vorrat", Path.GetFullPath(p));
                    if (o == null || !o.Ordner.Any())
                        return Armalion1();
                }
                if (o == null || !o.Ordner.Any())
                    throw new HinweisFehler(
                        T.X(
                            "In diesem Ordner finde ich kein Armalion. Wähle den Ordner, in dem die Fassungen von 2001 liegen, oder eine von ihnen.",
                            "I cannot find Armalion in this folder. Choose the folder that holds the versions of 2001, or one of them."
                        )
                    );
                Merken("armalion_ordner", Path.GetFullPath(p));
                return Armalion1();
            };
            werkzeuge["armalionbauen"] = d =>
            {
                var o = ArmaOrtMuss();
                if (o.Fehlt.Count > 0)
                    throw new HinweisFehler(string.Join("\n", o.Fehlt));
                Starter.MussAusSein(o.Ordner);
                return Gang(
                    T.X("Armalion wird repariert …", "Repairing Armalion …"),
                    g =>
                    {
                        Bau.Machen(
                            o,
                            (t, a) =>
                            {
                                g.Text = t;
                                g.Anteil = a;
                            },
                            g.Halt.Token
                        );
                        Nachlegen(g, o.Ziel);
                        g.Meldung(
                            T.X("Armalion ist repariert. Du kannst es jetzt starten.", "Armalion is repaired. You can start it now.")
                        );
                        return Armalion1();
                    },
                    false
                );
            };
            werkzeuge["armalionort"] = d =>
            {
                var p = OrdnerSuchen(T.X("Wohin soll Armalion?", "Where should Armalion go?"));
                if (p == null)
                    return null;
                p = Path.GetFullPath(p);
                if (
                    Spiel.Ordner(Spielordner)
                    && (p.TrimEnd('\\') + "\\").StartsWith(Spielordner.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)
                )
                    throw new HinweisFehler(
                        T.X(
                            "Das ist der Ordner von Sacred. Armalion braucht einen eigenen Platz daneben.",
                            "This is the folder of Sacred. Armalion needs its own place next to it."
                        )
                    );
                Merken("armalion_ort", p);
                return Armalion1();
            };
            werkzeuge["armalionweg"] = d =>
            {
                Beschaffen.Verwerfen(ArmaZiel(ArmaOrt()));
                return Armalion1();
            };

            werkzeuge["armalionholen"] = d =>
            {
                var o = ArmaOrt();
                if (o != null)
                    Starter.MussAusSein(o.Ordner);
                var ort = ArmaZiel(o);
                var vorrat = Gemerkt.Lesen().Wort("armalion_vorrat", null);
                return Gang(
                    T.X("Ich sehe nach …", "Checking …"),
                    g =>
                    {
                        void Plan(int n) =>
                            g.Schritte = new[] { T.X("Herunterladen", "Download"), T.X("Auspacken", "Unpack"), T.X("Reparieren", "Repair") }
                                .Select(
                                    (x, i) =>
                                        (object)T1(
                                            "n",
                                            x,
                                            "s",
                                            i < n ? "fertig"
                                                : i == n ? "jetzt"
                                                : ""
                                        )
                                )
                                .ToArray();
                        Plan(0);
                        bool packt = false;
                        Beschaffen.Machen(
                            ort,
                            vorrat,
                            (t, a, b) =>
                            {
                                if (b && !packt)
                                {
                                    packt = true;
                                    Plan(1);
                                }
                                g.Text = t;
                                g.Anteil = b ? 0.75 + 0.17 * a : 0.75 * a;
                            },
                            g.Halt.Token
                        );
                        Merken("armalion_ordner", ort);
                        var da = Fassungen.Suchen(ort);
                        if (da == null || da.Fehlt.Count > 0)
                            throw new HinweisFehler(
                                da == null
                                    ? T.X("Der Ordner ist nicht mehr da: ", "The folder is gone: ") + ort
                                    : string.Join("\n", da.Fehlt)
                            );
                        Plan(2);
                        Bau.Machen(
                            da,
                            (t, a) =>
                            {
                                g.Text = t;
                                g.Anteil = 0.92 + 0.08 * a;
                            },
                            g.Halt.Token
                        );
                        Nachlegen(g, da.Ziel);
                        g.Meldung(T.X("Armalion ist da. Du kannst es jetzt spielen.", "Armalion is here. You can play it now."));
                        return Armalion1();
                    },
                    false
                );
            };
            werkzeuge["armalionstart"] = d =>
            {
                var o = ArmaOrtMuss();
                var art = S(d, "art");
                if (art == "repariert" && o.Repariert == null)
                {
                    Bau.Retten(o.Ziel);
                    o = ArmaOrtMuss();
                }
                var p =
                    art == "repariert" ? o.Repariert
                    : art == "sep" ? o.Sep
                    : art == "dez" ? o.Dez
                    : throw new HinweisFehler("?");
                if (p == null)
                    throw new HinweisFehler(
                        art == "repariert"
                            ? T.X(
                                "Die reparierte Fassung gibt es noch nicht. Lass sie zuerst bauen.",
                                "The repaired version does not exist yet. Build it first."
                            )
                            : T.X("Es fehlt die ", "Missing: the ") + Fassungen.Name(art) + "."
                    );
                Starter.MussAusSein(o.Ordner);
                Starter.Starten(p, art == "repariert", ArmaWunsch());
                return Armalion1();
            };
            werkzeuge["armalioneinst"] = d =>
            {
                var f = S(d, "feld");
                object w = null;
                d?.TryGetValue("wert", out w);
                if (
                    !(
                        f == "bild" && w is string b && Bildwahl.Arten.ContainsKey(b)
                        || f == "sprache" && (w as string == "de" || w as string == "en")
                        || (f == "film" || f == "ton") && w is bool
                    )
                )
                    throw new HinweisFehler("?");
                Merken("armalion_" + f, w);
                return Armalion1();
            };
            werkzeuge["armaliontun"] = d =>
            {
                switch (S(d, "was"))
                {
                    case "oeffnen":
                        Oeffnen(ArmaOrtMuss().Sammel);
                        break;
                    case "quelle":
                        Oeffnen(ArmalionQuelle);
                        break;
                    case "sichern":
                        Armastaende.Sichern(ArmaOrtMuss().Repariert, "hand");
                        break;
                    case "zurueck":
                        Armastaende.Zurueckholen(ArmaOrtMuss().Repariert, S(d, "datei"));
                        break;
                    default:
                        throw new HinweisFehler("?");
                }
                return Armalion1();
            };
        }

        string ArmaZiel(Armaort o) =>
            o != null && o.Ordner.Any() ? o.Sammel : Beschaffen.Ort(Spielordner, Gemerkt.Lesen().Wort("armalion_ort", null));

        static void Nachlegen(Arbeitsgang g, string ordner)
        {
            if (Beschaffen.HatVoodoo(ordner))
                return;
            g.Text = T.X("Ich hole dgVoodoo für das Bild …", "Fetching dgVoodoo for the picture …");
            try
            {
                Beschaffen.VoodooNachlegen(ordner, g.Halt.Token);
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
            {
                g.Meldung(
                    T.X(
                        "dgVoodoo ließ sich nicht holen. Ohne läuft Armalion vielleicht nur in einem kleinen Fenster. ",
                        "dgVoodoo could not be fetched. Without it Armalion may only run in a small window. "
                    ) + e.Message,
                    true
                );
            }
        }

        static Startwunsch ArmaWunsch()
        {
            var g = Gemerkt.Lesen();
            var b = g.Wort("armalion_bild", Bildwahl.Vorgabe);
            return new Startwunsch
            {
                Bild = Bildwahl.Arten.ContainsKey(b) ? b : Bildwahl.Vorgabe,
                Film = g.Ja("armalion_film", false),
                Ton = g.Ja("armalion_ton", true),
                Deutsch = g.Wort("armalion_sprache", T.Deutsch ? "de" : "en") != "en",
            };
        }

        object Holen1(Armaort o)
        {
            var l = Beschaffen.Nachsehen(ArmaZiel(o), Gemerkt.Lesen().Wort("armalion_vorrat", null));
            return l.Ganz == 0 && o != null
                ? null
                : T1("ort", l.Ort, "ganz", l.Ganz, "da", l.Da, "braucht", l.Braucht, "eng", l.Platz >= 0 && l.Platz < l.Braucht);
        }

        object Armalion1()
        {
            var o = ArmaOrt();
            var w = ArmaWunsch();
            object Orig(string id, string p) => T1("id", id, "da", p != null, "pfad", p);
            bool da = o?.Repariert != null;
            return T1(
                "ordner",
                o?.Sammel,
                "repariert",
                T1("da", da, "pfad", o?.Ziel, "neuer", da && Fassungen.Nummer(o.Repariert) < Bau.Fassung),
                "originale",
                new[] { Orig("sep", o?.Sep), Orig("dez", o?.Dez) },
                "baubar",
                o != null && o.Fehlt.Count == 0,
                "fehlt",
                o == null ? new string[0] : o.Fehlt.ToArray(),
                "holen",
                da || o != null && o.Fehlt.Count == 0 ? null : Holen1(o),
                "laeuft",
                o != null && Starter.Laeuft(o.Ordner),
                "einst",
                T1("bild", w.Bild, "film", w.Film, "ton", w.Ton, "sprache", w.Deutsch ? "de" : "en"),
                "staende",
                Armastaende
                    .Lesen(o?.Repariert)
                    .Select(s => T1("datei", s.Datei, "platz", s.Platz, "zeit", Ms(s.Zeit), "groesse", s.Groesse, "bild", Bmp(s.Bild)))
                    .ToArray(),
                "sicherungen",
                Armastaende.Alle().Select(s => T1("datei", s.Datei, "zeit", Ms(s.Zeit), "zahl", s.Zahl)).ToArray()
            );
        }
    }
}
