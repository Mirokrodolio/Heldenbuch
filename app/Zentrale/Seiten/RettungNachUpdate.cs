using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern;
using Ancaria.Kern.Rettung;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale.Seiten
{
    public static class RettungNachUpdate
    {
        public static async Task<Probeergebnis> Pruefen(IAppMehr app, ICollection<string> neu, Action<string> zurueck)
        {
            var nichts = new Probeergebnis { Urteil = Urteil.NichtGeprueft };
            var o = app.Spielordner;
            if (
                o == null
                || neu.Count == 0
                || app.WirdGeschlossen
                || app.Info?.ModsMoeglich != true
                || app.Info.Laeuft
                || Suchlauf.Jetzt?.Laeuft == true
            )
                return nichts;
            var halt = new CancellationTokenSource();
            Task<Probeergebnis> t = null;
            Action spielt = () =>
            {
                if (app.Info?.Laeuft == true || app.Spielordner != o)
                    halt.Cancel();
            };
            System.ComponentModel.CancelEventHandler zu = (x, e) =>
            {
                if (t == null || t.IsCompleted)
                    return;
                halt.Cancel();
                try
                {
                    t.Wait(9000);
                }
                catch (AggregateException) { }
            };
            app.InfoGeaendert += spielt;
            app.Fenster.Closing += zu;
            Probeergebnis r;
            Dictionary<string, string> namen = null;
            List<string> an = null;
            try
            {
                if (
                    !await Task.Run(() =>
                    {
                        if (!Probelauf.Eingeschaltet)
                            return false;
                        var da = ModListe.VomSpiel(o);
                        namen = da.ToDictionary(m => m.Id, m => m.Anzeigename);
                        var ein = GearZustand.Lesen(o).Angeschaltet(da);
                        an = neu.Where(id => ein.Contains(id) || !namen.ContainsKey(id)).ToList();
                        return an.Count > 0;
                    })
                )
                    return nichts;
                app.Meldung(
                    T.X(
                        "Kurzer Probelauf im Hintergrund: Läuft das Spiel noch?",
                        "Quick test run in the background: does the game still run?"
                    )
                );
                t = Probelauf.MachenAsync(o, new Probewunsch { Neu = an }, halt.Token);
                r = await t;
            }
            catch (OperationCanceledException)
            {
                return nichts;
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
            {
                return nichts;
            }
            finally
            {
                app.InfoGeaendert -= spielt;
                app.Fenster.Closing -= zu;
            }
            if (app.WirdGeschlossen || app.Spielordner != o)
                return r;
            if (r.Urteil != Urteil.Schlecht)
            {
                app.Meldung(r.Satz);
                return r;
            }
            var mods = an.Where(namen.ContainsKey).ToList();
            var k = new List<string> { T.X("So lassen", "Leave it") };
            if (mods.Count > 0)
                k.Add(mods.Count == 1 ? T.X("Mod ausschalten", "Switch mod off") : T.X("Neue Mods ausschalten", "Switch new mods off"));
            if (zurueck != null)
                k.Add(T.X("Zurück zur vorigen Version", "Back to the previous version"));
            int n = app.Auswahl(
                T.X("Das Update macht Ärger", "The update causes trouble"),
                r.Satz
                    + "\n\n"
                    + T.X(
                        "Ich habe das Spiel nach dem Einbauen kurz unsichtbar gestartet. Deine Spielstände sind unberührt.",
                        "I started the game briefly and invisibly after installing. Your saves are untouched."
                    ),
                k.ToArray()
            );
            if (n == 0 || app.WirdGeschlossen)
                return r;
            bool weg = zurueck != null && n == k.Count - 1;
            if (
                await app.Arbeite(
                    weg
                        ? T.X("Vorige Version wird zurückgeholt …", "Bringing back the previous version …")
                        : T.X("Wird ausgeschaltet …", "Switching off …"),
                    () =>
                    {
                        if (weg)
                            zurueck(o);
                        else
                            Eingriff.Ausschalten(o, mods);
                    }
                )
            )
                app.Meldung(
                    weg
                        ? T.X("Die vorige Version ist wieder da.", "The previous version is back.")
                        : T.X("Ausgeschaltet: ", "Switched off: ") + string.Join(", ", mods.Select(id => namen[id]))
                );
            app.SpielNeuLesen();
            return r;
        }
    }
}
