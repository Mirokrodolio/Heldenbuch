using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class StartklarBefehl : IBefehl
    {
        public string Name => "startklar";
        public string Hilfe =>
            T.X(
                "startklar --spiel ORDNER [--daten ORDNER]  zeigt, ob Sacred auf diesem PC starten sollte (ändert nichts)",
                "startklar --spiel FOLDER [--daten FOLDER]  shows whether Sacred should start on this PC (changes nothing)"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string N(string n)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
            var o = N("--spiel");
            if (!Spiel.Ordner(o))
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            if (N("--daten") != null)
                Ablage.Setzen(N("--daten"));
            if (N("--kompat") != null)
                Kompat.Ablage = new Dateikompat(N("--kompat"));
            for (int i = 0; i < 2; i++)
            {
                var u = Stopwatch.StartNew();
                var l = Startklar.Pruefen(o);
                var ms = u.Elapsed.TotalMilliseconds;
                var lief = Startklar.LiefSchon(o);
                if (i == 1)
                    foreach (var p in l)
                        aus.WriteLine(p.Lage.PadRight(8) + p.Id.PadRight(12) + p.Titel + (p.Fragen ? " [?]" : ""));
                aus.WriteLine(
                    (i == 0 ? T.X("erstes Mal ", "first time ") : T.X("danach ", "then "))
                        + ms.ToString("0")
                        + " ms, "
                        + T.X("lief schon: ", "ran before: ")
                        + lief
                        + " ("
                        + u.Elapsed.TotalMilliseconds.ToString("0")
                        + " ms)"
                );
            }
            return 0;
        }
    }
}
