using System;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Startzentrale
{
    static class Wahl
    {
        public static string Nach(string[] a, string n)
        {
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        public static string Ordner(string[] a)
        {
            var d = Nach(a, "--daten");
            if (d != null)
                Ablage.Setzen(d);
            var s = Nach(a, "--spiel");
            if (s != null && !Spiel.Ordner(s))
                throw new HinweisFehler(T.X("Dort liegt keine sacred.exe: ", "No sacred.exe there: ") + s);
            return s
                ?? Spiel.Gemerktes()
                ?? throw new HinweisFehler(
                    T.X("Kein Spielordner gefunden. Nenn ihn mit --spiel ORDNER.", "No game folder found. Name it with --spiel FOLDER.")
                );
        }
    }

    public sealed class SpielBefehl : IBefehl
    {
        public string Name => "spiel";
        public string Hilfe =>
            T.X("zeigt Spielordner, Versionen und Mods [--spiel ORDNER]", "shows game folder, versions and mods [--spiel FOLDER]");

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var o = Wahl.Ordner(a);
            var i = Spiel.Info(o);
            aus.WriteLine(o);
            aus.WriteLine(
                "Sacred Gold "
                    + i.Version
                    + ", "
                    + i.SpracheText
                    + ", SacredBild "
                    + (i.Bild ?? "-")
                    + ", Gear "
                    + (i.Gear ?? "-")
                    + (i.Laeuft ? T.X(", läuft gerade", ", running") : "")
            );
            var da = ModListe.VomSpiel(o);
            var an = GearZustand.Lesen(o).Angeschaltet(da);
            foreach (var m in da)
                aus.WriteLine(
                    (an.Contains(m.Id) ? "[x] " : "[ ] ")
                        + m.Id.PadRight(24)
                        + m.Version.PadRight(10)
                        + (m.Kaputt ? "!! " + m.Fehler : m.Anzeigename)
                );
            return 0;
        }
    }

    public sealed class SichernBefehl : IBefehl
    {
        public string Name => "sichern";
        public string Hilfe =>
            T.X(
                "sichert die Spielstände [--spiel ORDNER] [--notiz TEXT]; mit --liste nur anzeigen",
                "backs up the saves [--spiel FOLDER] [--notiz TEXT]; --liste only lists"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var o = Wahl.Ordner(a);
            if (!a.Contains("--liste"))
                aus.WriteLine(Sicherungen.Anlegen(o, "hand", Wahl.Nach(a, "--notiz")).Datei);
            else
                foreach (var s in Sicherungen.Alle())
                    aus.WriteLine(
                        Path.GetFileName(s.Datei).PadRight(36)
                            + s.ArtText.PadRight(24)
                            + (s.Info == null ? s.Fehler : s.Info.Staende.Count + T.X(" Stände, ", " saves, ") + Dateien.Groesse(s.Groesse))
                    );
            return 0;
        }
    }

    public sealed class PaketcodeBefehl : IBefehl
    {
        public string Name => "paketcode";
        public string Hilfe =>
            T.X(
                "zeigt den Code deiner Mods oder vergleicht: paketcode [CODE] [--spiel ORDNER]",
                "prints the code of your mods or compares: paketcode [CODE] [--spiel FOLDER]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var o = Wahl.Ordner(a);
            var da = ModListe.VomSpiel(o);
            var z = GearZustand.Lesen(o);
            if (a.Length == 0 || !Paketcode.SiehtSoAus(a[0]))
            {
                aus.WriteLine(Paketcode.Packen(Paketcode.AusSpiel("", da, z, z.Angeschaltet(da))));
                return 0;
            }
            var v = Paketcode.Vergleichen(Paketcode.Auspacken(a[0]), da, z, out var mehr);
            foreach (var r in v)
                aus.WriteLine(
                    r.Lage.ToString().PadRight(8)
                        + r.Id.PadRight(24)
                        + (r.Hier ?? "-")
                        + " / "
                        + r.Dort
                        + (r.Unterschiede.Count > 0 ? "  (" + string.Join(", ", r.Unterschiede) + ")" : "")
                        + (r.Weg.Count > 0 ? T.X("  nicht übernommen: ", "  not taken over: ") + string.Join(", ", r.Weg) : "")
                );
            foreach (var m in mehr)
                aus.WriteLine("Zuviel  " + m.Id);
            return 0;
        }
    }

    public sealed class SpielweiseBefehl : IBefehl
    {
        public string Name => "spielweise";
        public string Hilfe =>
            T.X(
                "stellt eine Spielweise ein: spielweise NAME [--spiel ORDNER]; ohne Namen: Liste",
                "applies a play style: spielweise NAME [--spiel FOLDER]; without a name: list"
            );

        static string Fest(string name, System.Collections.Generic.List<ModInfo> da)
        {
            bool vor = T.Deutsch;
            try
            {
                foreach (var d in new[] { true, false })
                {
                    T.Deutsch = d;
                    var w = Spielweisen.Feste(da).FirstOrDefault(x => x.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase));
                    if (w != null)
                        return w.Id;
                }
                return null;
            }
            finally
            {
                T.Deutsch = vor;
            }
        }

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var o = Wahl.Ordner(a);
            var da = ModListe.VomSpiel(o);
            var g = Gemerkt.Lesen();
            var alle = Spielweisen.Feste(da).Concat(g.Spielweisen).ToList();
            var w =
                a.Length == 0 || a[0].StartsWith("--")
                    ? null
                    : alle.FirstOrDefault(x =>
                        x.Name.Equals(a[0], StringComparison.CurrentCultureIgnoreCase) || x.Id == a[0] || x.Id == Fest(a[0], da)
                    ) ?? throw new HinweisFehler(T.X("Diese Spielweise gibt es nicht: ", "No such play style: ") + a[0]);
            if (w == null)
            {
                foreach (var x in alle)
                    aus.WriteLine((x.Id == g.AktivIn(o) ? "* " : "  ") + x.Name.PadRight(28) + Spielweisen.Ziel(x, da).Count + " Mods");
                return 0;
            }
            if (!Allein.Nehmen())
                throw new HinweisFehler(
                    T.X("Die Zentrale ist gerade offen. Bitte erst schließen.", "Ancaria-Zentrale is open. Please close it first.")
                );
            Sicherungen.Anlegen(o, "start", "", w.Name);
            Spielweisen.Umstellen(g, w, o, da);
            aus.WriteLine(w.Name + ": " + string.Join(", ", Spielweisen.Ziel(w, da).OrderBy(x => x, StringComparer.Ordinal)));
            return 0;
        }
    }
}
