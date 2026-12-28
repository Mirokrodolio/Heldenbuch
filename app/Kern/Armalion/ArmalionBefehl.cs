using System;
using System.IO;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Buch;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public sealed class ArmalionBefehl : IBefehl
    {
        public string Name => "armalion";
        public string Hilfe =>
            T.X(
                "armalion --ordner ORDNER [--holen [--vorrat ORDNER]] [--ziel ORDNER] [--bauen] [--stand] [--daten ORDNER]  Armalion von 2001 holen, finden und reparieren",
                "armalion --ordner FOLDER [--holen [--vorrat FOLDER]] [--ziel FOLDER] [--bauen] [--stand] [--daten FOLDER]  fetch, find and repair Armalion of 2001"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string N(string n)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
            if (N("--daten") != null)
                Ablage.Setzen(N("--daten"));
            if (N("--sprache") != null)
                T.Deutsch = N("--sprache") != "en";
            var p = N("--ordner") ?? Gemerkt.Lesen().Wort("armalion_ordner", null);
            if (p == null)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            if (N("--testnetz") != null)
                Quellen.Holer.Testserver = N("--testnetz");
            if (a.Contains("--holen"))
            {
                int pz = -1;
                bool aus2 = false;
                Beschaffen.Machen(
                    Path.GetFullPath(p),
                    N("--vorrat"),
                    (t, x, b) =>
                    {
                        lock (this)
                        {
                            int j = (int)(x * 20);
                            if (j == pz && aus2 == b)
                                return;
                            pz = j;
                            aus2 = b;
                            aus.WriteLine((j * 5 + " %").PadLeft(5) + "  " + t);
                            aus.Flush();
                        }
                    },
                    CancellationToken.None
                );
            }
            var o = Fassungen.Suchen(p, N("--ziel"))
                ?? throw new HinweisFehler(T.X("Diesen Ordner gibt es nicht: ", "This folder does not exist: ") + p);
            if (a.Contains("--bauen"))
            {
                string zuletzt = null;
                var s = Bau.Machen(
                    o,
                    (t, x) =>
                    {
                        if (t == zuletzt)
                            return;
                        zuletzt = t;
                        aus.WriteLine(((int)(x * 100) + " %").PadLeft(5) + "  " + t);
                        aus.Flush();
                    },
                    CancellationToken.None
                );
                if (s != null)
                    aus.WriteLine(T.X("Spielstände gesichert: ", "Saves backed up: ") + s);
                aus.WriteLine(o.Ziel);
                o = Fassungen.Suchen(p, N("--ziel"));
            }
            if (a.Contains("--stand"))
            {
                var w = new Buchdienst(null) { Armalionordner = p, Armalionziel = N("--ziel") }.Machen("armalion", null);
                if (!(w["ok"] is true))
                    throw new HinweisFehler((string)w["text"]);
                aus.WriteLine(Js.Schreiben(w["wert"]));
            }
            else if (!a.Contains("--bauen"))
            {
                foreach (var x in new[] { "sep", "dez" })
                    aus.WriteLine(Fassungen.Name(x) + ": " + ((x == "sep" ? o.Sep : o.Dez) ?? T.X("fehlt", "missing")));
                aus.WriteLine(
                    T.X("Repariert: ", "Repaired: ")
                        + (
                            o.Repariert == null
                                ? T.X("noch nicht", "not yet")
                                : o.Repariert
                                    + T.X(", Reparatur Nummer ", ", repair number ")
                                    + Fassungen.Nummer(o.Repariert)
                                    + T.X(" von ", " of ")
                                    + Bau.Fassung
                        )
                );
                foreach (var f in o.Fehlt)
                    aus.WriteLine(f);
            }
            return 0;
        }
    }
}
