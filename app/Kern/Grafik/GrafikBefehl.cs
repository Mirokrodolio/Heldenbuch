using System;
using System.IO;
using System.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Grafikwahl
{
    public sealed class GrafikBefehl : IBefehl
    {
        public string Name => "grafik";
        public string Hilfe =>
            T.X(
                "zeigt, wie Sacred aussieht: grafik [original|sacredbild|sacra|pruefen|neu] [--spiel ORDNER]",
                "shows how Sacred looks: grafik [original|sacredbild|sacra|pruefen|neu] [--spiel FOLDER]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string N(string n)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
            var d = N("--daten");
            if (d != null)
                Ablage.Setzen(d);
            var w = a.Length > 0 && !a[0].StartsWith("--") ? a[0].ToLowerInvariant() : "";
            if (w == "neu")
            {
                var x = SacraQuelle.Neu();
                aus.WriteLine(
                    "Sacra Ancaria "
                        + x.Version
                        + ", "
                        + x.Name
                        + ", SHA-256 "
                        + x.Sha
                        + T.X(", Unterschrift stimmt", ", signature is valid")
                );
                return 0;
            }
            var o = N("--spiel") ?? Spiel.Gemerktes();
            if (!Spiel.Ordner(o))
                throw new HinweisFehler(
                    T.X("Kein Spielordner gefunden. Nenn ihn mit --spiel ORDNER.", "No game folder found. Name it with --spiel FOLDER.")
                );
            o = Dateien.Normal(o);
            if (w == "pruefen")
            {
                var l = SacraPruefung.Alles(o);
                foreach (var p in l)
                    aus.WriteLine(
                        (
                            p.Stufe == Stufe.Gut ? "[ok] "
                            : p.Stufe == Stufe.Achtung ? "[!]  "
                            : "[X]  "
                        )
                            + p.Titel
                            + ": "
                            + p.Text
                    );
                return l.Any(p => p.Stufe == Stufe.Stopp) ? 1 : 0;
            }
            if (w != "")
                Umschalter.Wechseln(
                    o,
                    w == "original" ? Bildart.Original
                        : w == "sacredbild" ? Bildart.SacredBild
                        : w == "sacra" ? Bildart.SacraAncaria
                        : throw new HinweisFehler(T.X("Das kenne ich nicht: ", "I do not know this: ") + w)
                );
            var s = Umschalter.Lesen(o);
            var b = Ancaria.Kern.Grafik.WerBesitztDdraw(o);
            aus.WriteLine(o);
            aus.WriteLine(
                T.X("Aktiv: ", "Active: ")
                    + (s.Aktiv?.ToString() ?? s.Fremd ?? "?")
                    + "; ddraw.dll: "
                    + (Modlader.Drin(o) ? T.X("unser Lader für Mods", "our loader for mods") : b.Wer + " " + b.Version)
                    + (b.DarfErsetzen ? "" : T.X(" (nicht ersetzen)", " (do not replace)"))
                    + (b.Weggelegt ? T.X(" (SacredBild liegt bereit)", " (SacredBild is set aside)") : "")
            );
            if (s.Sacra.Da)
                aus.WriteLine("Sacra Ancaria " + s.Sacra.Version + ": " + (s.Sacra.Phase ?? "?"));
            return 0;
        }
    }
}
