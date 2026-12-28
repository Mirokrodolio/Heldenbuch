using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Spielstand;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        static SacraAusgabe neueste;
        static string netzfehler;
        static DateTime gefragt;

        public static void NetzVergessen()
        {
            neueste = null;
            netzfehler = null;
            gefragt = DateTime.MinValue;
        }

        static void SacraNetz(bool jetzt = false)
        {
            if (!jetzt && neueste != null && DateTime.UtcNow - gefragt < TimeSpan.FromHours(3))
                return;
            gefragt = DateTime.UtcNow;
            try
            {
                neueste = SacraQuelle.Neu();
                netzfehler = null;
            }
            catch (HinweisFehler e)
            {
                netzfehler = e.Message;
            }
            catch (Exception e)
                when (e is IOException
                    || e is UnauthorizedAccessException
                    || e is InvalidOperationException
                    || e is FormatException
                    || e is ArgumentException
                )
            {
                netzfehler = T.X("Ich konnte nicht nach neuen Ausgaben sehen.", "I could not look for new releases.");
            }
        }

        static string SacraNeu(SacraStand st) =>
            st.Eingebaut && !st.Halb && neueste != null && st.Version != null && ModListe.Vergleiche(neueste.Version, st.Version) > 0
                ? neueste.Version
                : null;

        object Sacra()
        {
            var o = O;
            var lauf = SacraLauf.Von(o);
            bool laeuft = lauf?.Laeuft == true;
            var l = Umschalter.Lesen(o);
            var st = l.Sacra;
            var punkte = laeuft
                ? new List<Punkt>()
                : SacraPruefung.Alles(o, neueste == null ? null : SacraQuelle.Inhalt(neueste), neueste?.Version);
            if (st.Eingebaut)
                punkte = punkte.Where(p => p.Id == "nuova" || p.Id == "laeuft").ToList();
            return T1(
                "lage",
                laeuft ? "laeuft"
                    : st.Unlesbar || st.VonHand ? "hand"
                    : st.Halb ? "halb"
                    : st.Eingebaut ? "da"
                    : "weg",
                "aktiv",
                l.Aktiv == Bildart.SacraAncaria,
                "fehlt",
                l.SacraFehlt,
                "entfernt",
                st.Phase == "removing",
                "version",
                st.Version,
                "neueste",
                neueste?.Version,
                "aelter",
                SacraNeu(st) != null,
                "netz",
                netzfehler,
                "gear",
                Spiel.Info(o).Gear != null,
                "punkte",
                punkte.Select(p => T1("id", p.Id, "s", p.Stufe.ToString().ToLowerInvariant(), "n", p.Titel, "t", p.Text)).ToArray(),
                "lauf",
                lauf == null ? null : Laufstand(lauf)
            );
        }

        static Dictionary<string, object> Laufstand(SacraLauf l) =>
            T1(
                "was",
                l.Befehl.ToString(),
                "laeuft",
                l.Laeuft,
                "gut",
                l.Ende != LaufEnde.Fehler,
                "ende",
                l.Ende.ToString(),
                "text",
                l.Laeuft ? l.Lage : l.Text,
                "hinweise",
                l.Hinweise.ToArray(),
                "version",
                l.Version,
                "anteil",
                l.Anteil,
                "getan",
                l.Gesamt > 0 ? SacraPruefung.Gb(l.Getan) : null,
                "gesamt",
                l.Gesamt > 0 ? SacraPruefung.Gb(l.Gesamt) : null,
                "tempo",
                l.JeSekunde > 50000 ? (object)Math.Round(l.JeSekunde / 1e6, 1) : null,
                "rest",
                l.Rest is TimeSpan r && r.TotalHours < 100 ? (object)(int)Math.Ceiling(r.TotalMinutes) : null,
                "protokoll",
                !l.Laeuft && l.Ende == LaufEnde.Fehler && File.Exists(l.Protokoll)
            );

        static SacraAusgabe Einrichter(LaufBefehl was)
        {
            SacraAusgabe a = null;
            try
            {
                a = SacraQuelle.Neu();
                neueste = a;
                netzfehler = null;
                gefragt = DateTime.UtcNow;
                SacraQuelle.Holen(a);
                return a;
            }
            catch (HinweisFehler)
            {
                var da = SacraQuelle.Bereit().FirstOrDefault();
                if (was != LaufBefehl.Aktualisieren && da != null && (a == null || da.Version == a.Version || was == LaufBefehl.Entfernen))
                    return da;
                throw;
            }
        }

        static void Halt(List<Punkt> l)
        {
            var x = l.Where(p => p.Stufe == Stufe.Stopp).ToList();
            if (x.Count > 0)
                throw new HinweisFehler(string.Join("\n", x.Select(p => p.Text)));
        }

        static void FremdeZuerst(string o)
        {
            var l = Umschalter.Lesen(o);
            if (l.Fremd != null && l.Sacra.Eingebaut && (!l.SacraFehlt || l.NurLader))
                throw new HinweisFehler(
                    T.X(
                        "Im Spielordner liegt gerade die Grafik von „"
                            + l.Fremd
                            + "“. Schalte zuerst unter Grafik eine andere ein, dann lege ich sie beiseite. Danach geht es hier weiter.",
                        "The graphics by “"
                            + l.Fremd
                            + "” are in the game folder right now. First switch on another one under Graphics, then I set it aside. After that you can continue here."
                    )
                );
        }

        object SacraTun(string befehl)
        {
            if (!Enum.TryParse(befehl, out LaufBefehl was))
                throw new HinweisFehler("?");
            var o = O;
            Spiel.MussAusSein(o);
            FremdeZuerst(o);
            var st = SacraStand.Lesen(o);
            bool weg = was == LaufBefehl.Entfernen;
            if (!weg)
                Halt(SacraPruefung.Alles(o, neueste == null ? null : SacraQuelle.Inhalt(neueste), neueste?.Version));
            if (
                (weg || was == LaufBefehl.Aktualisieren || was == LaufBefehl.Einbauen && !st.Halb)
                && Spielart.Vorhandene(o).Any(x => Spielart.Dateien1(Path.Combine(o, Spielart.Rel(x))).Count > 0)
            )
                Sicherungen.Anlegen(
                    o,
                    was == LaufBefehl.Einbauen ? "hand" : "start",
                    was == LaufBefehl.Einbauen ? T.X("Vor Sacra Ancaria", "Before Sacra Ancaria") : ""
                );
            var a = Einrichter(was);
            if (!weg)
                Halt(SacraPruefung.Alles(o, SacraQuelle.Inhalt(a), a.Version));
            Umschalter.VorEinrichter(o);
            SacraLauf.Vergessen(o);
            SacraLauf.Starten(o, was, a);
            SacraQuelle.Aufraeumen(a.Version, SacraStand.Lesen(o).Version);
            return Sacra();
        }

        object SacraMenge(string befehl)
        {
            if (!Enum.TryParse(befehl, out LaufBefehl was))
                throw new HinweisFehler("?");
            var o = O;
            var liste = SacraQuelle.Inhalt(Einrichter(was));
            var sp = SacraStand.Spielsprache(o);
            long b =
                liste == null ? 0
                : was == LaufBefehl.Aktualisieren ? SacraPruefung.Zuladen(o, liste, sp)
                : liste.Summe(sp);
            return T1("gb", b > 0 ? SacraPruefung.Gb(b) : null, "minuten", (int)Math.Ceiling(b / 11e6 / 60));
        }

        object SacraFenster()
        {
            var o = O;
            FremdeZuerst(o);
            var a = Einrichter(LaufBefehl.Einbauen);
            if (SacraStand.Lesen(o).Eingebaut)
                Spiel.MussAusSein(o);
            if (!Spiel.Laeuft(o))
                Umschalter.VorEinrichter(o);
            SacraLauf.FensterOeffnen(o, a);
            return Sacra();
        }
    }
}
