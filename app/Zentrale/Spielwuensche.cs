using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Spielbruecke;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale
{
    public sealed class Spielwuensche
    {
        readonly Hauptfenster app;
        readonly DispatcherTimer uhr = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        readonly bool nurFragen;
        SpielInfo gesehen;
        string abdruck;
        bool arbeitet,
            fragen = true,
            liefVorher;

        public static Spielwuensche Anschliessen(Hauptfenster w, bool nurFragen = false) => new Spielwuensche(w, nurFragen);

        Spielwuensche(Hauptfenster w, bool nur)
        {
            app = w;
            nurFragen = nur;
            uhr.Tick += (o, e) => Pruefen();
            w.Closed += (o, e) => uhr.Stop();
            uhr.Start();
            w.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Pruefen));
        }

        string Abdruck() =>
            app.Spielordner
            + "|"
            + app.Gemerkt.AktivIn(app.Spielordner)
            + "|"
            + string.Join("|", app.Gemerkt.Spielweisen.Select(s => s.Id + s.Name + s.Mods.Count));

        public async void Pruefen()
        {
            if (arbeitet || app.WirdGeschlossen || app.Spielordner == null || app.Info == null)
                return;
            bool laeuft = app.Info.Laeuft;
            if (liefVorher && !laeuft)
                fragen = true;
            liefVorher = laeuft;
            var a = Abdruck();
            if (a == abdruck && ReferenceEquals(gesehen, app.Info) && !(fragen && !laeuft))
                return;
            if (app.DialogOffen)
                return;
            arbeitet = true;
            try
            {
                gesehen = app.Info;
                abdruck = a;
                var o = app.Spielordner;
                var g = app.Gemerkt;
                Lage l = null;
                await Task.Run(() =>
                {
                    try
                    {
                        l = Lage.Lesen(o, g);
                    }
                    catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException) { }
                });
                var mod = l == null || o != app.Spielordner ? null : Lage.ModOrdner(l.Da);
                if (mod == null)
                {
                    fragen = false;
                    return;
                }
                Ergebnis e1 = null;
                if (fragen && !laeuft && !app.Info.Laeuft && !app.DialogOffen)
                {
                    fragen = false;
                    e1 = await Fragen(l, mod);
                    if (e1 != null)
                        l = await Task.Run(() => Lage.Lesen(o, g));
                }
                if (!nurFragen)
                    try
                    {
                        Angebotsdatei.Schreiben(mod, Angebotsdatei.Bauen(l, DateTime.UtcNow, e1));
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                    {
                        abdruck = null;
                    }
                if (e1 != null)
                {
                    app.SpielNeuLesen();
                    gesehen = app.Info;
                    abdruck = Abdruck();
                    app.Meldung(T.Deutsch ? e1.Text.De : e1.Text.En, !e1.Gut);
                }
            }
            catch (Exception e)
            {
                app.Hinweis(T.X("Das hat nicht geklappt", "That did not work"), e.Message);
            }
            finally
            {
                arbeitet = false;
            }
        }

        async Task<Ergebnis> Fragen(Lage l, string mod)
        {
            Wunsch w;
            string grund;
            try
            {
                w = Wunsch.Lesen(mod, DateTime.UtcNow, out grund);
            }
            catch (HinweisFehler e)
            {
                app.Meldung(e.Message, true);
                return null;
            }
            if (w == null)
            {
                if (grund != null && !nurFragen)
                {
                    Weg(mod);
                    if (grund == "abgelaufen")
                        app.Meldung(
                            T.X(
                                "Eine alte Vormerkung aus dem Spiel ist abgelaufen und gelöscht.",
                                "An old mark from the game has expired and was deleted."
                            )
                        );
                }
                return null;
            }
            var p = Plan.Machen(w, l);
            if (p.Leer)
            {
                if (!nurFragen)
                    Weg(mod);
                if (p.FehltDanach.Count + p.Unbekannt.Count > 0)
                    app.Meldung(
                        T.X(
                            "Was du im Spiel vorgemerkt hast, bekomme ich gerade nicht.",
                            "I cannot get what you marked in the game right now."
                        ),
                        true
                    );
                return null;
            }
            var text =
                T.X("Das hast du dir im Spiel vorgemerkt:", "This is what you marked in the game:")
                + "\n\n"
                + string.Join("\n", p.Zeilen())
                + (
                    p.Unbekannt.Count > 0
                        ? "\n\n" + T.X("Übergangen, weil hier unbekannt: ", "Skipped because unknown here: ") + p.Unbekannt.Count
                        : ""
                )
                + "\n\n"
                + T.X("Deine Spielstände werden vorher gesichert.", "Your saves are backed up first.");
            int n = app.Auswahl(
                T.X("Mods aus dem Spiel", "Mods from the game"),
                text,
                T.X("Später", "Later"),
                T.X("Verwerfen", "Discard"),
                T.X("Jetzt machen", "Do it now")
            );
            if (nurFragen)
                return null;
            if (n < 1)
            {
                app.Meldung(T.X("Gut, ich frage beim nächsten Mal wieder.", "Fine, I will ask again next time."));
                return null;
            }
            if (n == 1)
            {
                Weg(mod);
                app.Meldung(T.X("Die Vormerkungen sind gelöscht.", "The marks are deleted."));
                return null;
            }
            var fehler = new List<KeyValuePair<string, string>>();
            if (
                !await app.Arbeite(T.X("Deine Vormerkungen werden erledigt …", "Working on what you marked …"), () =>
                    fehler = p.Ausfuehren(app.Gemerkt, s => app.Meldung(s))
                )
            )
                return null;
            Weg(mod);
            if (fehler.Count > 0)
                app.Hinweis(
                    T.X("Nicht alles hat geklappt", "Not everything worked"),
                    string.Join("\n", fehler.Select(f => l.Name(f.Key) + ": " + f.Value))
                );
            return p.Bericht(fehler, DateTime.UtcNow);
        }

        void Weg(string mod)
        {
            try
            {
                Wunsch.Loeschen(mod);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                app.Meldung(T.X("Die Vormerkung ließ sich nicht löschen: ", "The mark could not be deleted: ") + e.Message, true);
            }
        }
    }
}
