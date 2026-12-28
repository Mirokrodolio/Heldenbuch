using System;
using System.IO;
using System.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Spielbruecke
{
    public sealed class SpielmodsBefehl : IBefehl
    {
        public string Name => "spielmods";
        public string Hilfe =>
            T.X(
                "Austausch mit dem Mod „Mods“ im Spiel [--spiel ORDNER] [--machen | --verwerfen]",
                "exchange with the in-game mod “Mods” [--spiel FOLDER] [--machen (do it) | --verwerfen (discard)]"
            );

        static string Nach(string[] a, string n)
        {
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var daten = Nach(a, "--daten");
            if (daten != null)
                Ablage.Setzen(daten);
            var o = Nach(a, "--spiel");
            if (o != null && !Spiel.Ordner(o))
                throw new HinweisFehler(T.X("Dort liegt keine sacred.exe: ", "No sacred.exe there: ") + o);
            var g = Gemerkt.Lesen();
            o = o
                ?? Spiel.Gemerktes()
                ?? throw new HinweisFehler(
                    T.X("Kein Spielordner gefunden. Nenn ihn mit --spiel ORDNER.", "No game folder found. Name it with --spiel FOLDER.")
                );
            var l = Lage.Lesen(o, g);
            var mod = Lage.ModOrdner(l.Da);
            if (mod == null)
            {
                aus.WriteLine(
                    T.X("Der Mod ancaria-mods ist in diesem Spiel nicht eingebaut.", "The mod ancaria-mods is not installed in this game.")
                );
                return 1;
            }
            Ergebnis e = null;
            var w = Wunsch.Lesen(mod, DateTime.UtcNow, out var grund);
            if (w == null)
                aus.WriteLine(
                    grund == null
                        ? T.X("Nichts vorgemerkt.", "Nothing marked.")
                        : T.X("Vormerkung verworfen: ", "Marks discarded: ") + grund
                );
            else
            {
                var p = Plan.Machen(w, l);
                foreach (var z in p.Zeilen())
                    aus.WriteLine(z);
                if (p.Leer)
                    aus.WriteLine(T.X("Davon ist nichts mehr zu tun.", "Nothing of it is left to do."));
                if (p.Unbekannt.Count > 0)
                    aus.WriteLine(T.X("Übergangen, weil unbekannt: ", "Skipped as unknown: ") + p.Unbekannt.Count);
                if (a.Contains("--machen") && !p.Leer)
                {
                    if (!Allein.Nehmen())
                        throw new HinweisFehler(
                            T.X("Die Zentrale ist gerade offen. Bitte erst schließen.", "Ancaria-Zentrale is open. Please close it first.")
                        );
                    var f = p.Ausfuehren(g, aus.WriteLine);
                    foreach (var x in f)
                        aus.WriteLine("!! " + x.Key + ": " + x.Value);
                    e = p.Bericht(f, DateTime.UtcNow);
                    aus.WriteLine(T.Deutsch ? e.Text.De : e.Text.En);
                    l = Lage.Lesen(o, g);
                }
            }
            if (grund != null || a.Contains("--machen") || a.Contains("--verwerfen"))
                Wunsch.Loeschen(mod);
            var d = Angebotsdatei.Bauen(l, DateTime.UtcNow, e);
            Angebotsdatei.Schreiben(mod, d);
            aus.WriteLine(
                T.X("angebot.json geschrieben: ", "angebot.json written: ")
                    + ((System.Collections.IList)d["mods"]).Count
                    + " Mods, "
                    + ((System.Collections.IList)d["spielweisen"]).Count
                    + T.X(" Spielweisen", " play styles")
            );
            return 0;
        }
    }
}
