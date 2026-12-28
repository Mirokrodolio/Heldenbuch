using System;
using System.IO;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Werkbank
{
    static class Wo
    {
        public static string Nach(string[] a, string n)
        {
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        public static string Mod(string[] a)
        {
            var d = Nach(a, "--daten");
            if (d != null)
                Ablage.Setzen(d);
            var s = Nach(a, "--sprache");
            if (s != null)
                T.Deutsch = s == "de";
            return a.Length > 0 && !a[0].StartsWith("--")
                ? a[0]
                : throw new HinweisFehler(T.X("Nenn zuerst den Ordner deines Mods.", "Name the folder of your mod first."));
        }

        public static string Spielordner(string[] a, bool noetig)
        {
            var s = Nach(a, "--spiel");
            if (s != null && !Spiel.Ordner(s))
                throw new HinweisFehler(T.X("Dort liegt keine sacred.exe: ", "No sacred.exe there: ") + s);
            s = s ?? (noetig ? Spiel.Gemerktes() : Spiel.Gilt(null, Gemerkt.Lesen(), out _));
            if (s == null && noetig)
                throw new HinweisFehler(
                    T.X("Kein Spielordner gefunden. Nenn ihn mit --spiel ORDNER.", "No game folder found. Name it with --spiel FOLDER.")
                );
            return s;
        }
    }

    public sealed class VeroeffentlichenBefehl : IBefehl
    {
        public string Name => "veroeffentlichen";
        public string Hilfe =>
            T.X(
                "prüft einen Mod und baut ZIP und mod-index.json: veroeffentlichen MODORDNER [--ziel ORDNER] [--netz https://github.com/NAME/REPO] [--neu TEXT] [--new TEXT] [--ersetzen] [--releases] [--nur-pruefen]",
                "checks a mod and builds the ZIP and mod-index.json: veroeffentlichen MODFOLDER [--ziel FOLDER] [--netz https://github.com/NAME/REPO] [--neu GERMAN] [--new ENGLISH] [--ersetzen] [--releases] [--nur-pruefen]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var o = Wo.Mod(a);
            var zettel = WerkbankMerkzettel.Lesen();
            var ziel = Wo.Nach(a, "--ziel") ?? zettel.ZielFuer(o);
            var spiel = Wo.Spielordner(a, false);
            bool ersetzen = a.Contains("--ersetzen");
            var p = Veroeffentlicher.Pruefen(o, ziel, spiel, ersetzen);
            foreach (var b in p.Befunde)
            {
                aus.WriteLine(
                    (
                        b.Stufe == Stufe.Fehler ? "[X] "
                        : b.Stufe == Stufe.Achtung ? "[!] "
                        : b.Stufe == Stufe.Hinweis ? "[i] "
                        : "[ok] "
                    )
                        + b.Art
                        + ": "
                        + b.Titel
                );
                if (b.Rat != null)
                    aus.WriteLine("       " + b.Rat);
                foreach (var s in b.Stellen.Take(8))
                    aus.WriteLine("       - " + s);
                if (b.Stellen.Count > 8)
                    aus.WriteLine("       … " + (b.Stellen.Count - 8));
            }
            if (a.Contains("--nur-pruefen"))
                return p.Geht ? 0 : 1;
            if (!p.Geht)
            {
                aus.WriteLine(T.X("Nichts gebaut. Erst die Punkte mit [X] beheben.", "Nothing built. Fix the points marked [X] first."));
                return 1;
            }
            var r = Veroeffentlicher.Bauen(
                new Auftrag
                {
                    Ordner = o,
                    Ziel = ziel,
                    Spiel = spiel,
                    Netz = Wo.Nach(a, "--netz"),
                    Sammlung = Wo.Nach(a, "--sammlung"),
                    NeuDe = Wo.Nach(a, "--neu"),
                    NeuEn = Wo.Nach(a, "--new"),
                    TextDe = Wo.Nach(a, "--text"),
                    TextEn = Wo.Nach(a, "--texten"),
                    Ersetzen = ersetzen,
                    Releases = a.Contains("--releases"),
                }
            );
            zettel.Benutzt(o, ziel);
            aus.WriteLine();
            aus.WriteLine("ZIP     " + r.Zip + "  (" + Dateien.Groesse(r.Groesse) + ")");
            aus.WriteLine("SHA-256 " + r.Sha256);
            aus.WriteLine(
                T.X("Liste   ", "List    ")
                    + r.Index
                    + "  ("
                    + r.Versionen
                    + (r.Versionen == 1 ? T.X(" Version)", " version)") : T.X(" Versionen)", " versions)"))
            );
            aus.WriteLine(T.X("Texte   ", "Texts   ") + r.TextDe);
            aus.WriteLine("        " + r.TextEn);
            aus.WriteLine();
            aus.Write(File.ReadAllText(r.Anleitung));
            return 0;
        }
    }

    public sealed class BeobachtenBefehl : IBefehl
    {
        public string Name => "beobachten";
        public string Hilfe =>
            T.X(
                "zeigt laufend, was ein Mod im Spiel meldet: beobachten MODORDNER [--spiel ORDNER] [--einspielen] [--neu-laden] [--log DATEI] [--sekunden N]; --einspielen kopiert Änderungen sofort ins Spiel, --neu-laden lädt den Mod dort auch neu (Mod ancaria-werkbank)",
                "shows live what a mod reports in the game: beobachten MODFOLDER [--spiel FOLDER] [--einspielen] [--neu-laden] [--log FILE] [--sekunden N]; --einspielen copies changes into the game at once, --neu-laden also reloads the mod there (mod ancaria-werkbank)"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var o = Wo.Mod(a);
            var b = new Beobachter(o, Wo.Spielordner(a, true), Wo.Nach(a, "--log"))
            {
                Einspielen = a.Contains("--einspielen"),
                NeuLaden = a.Contains("--neu-laden"),
            };
            var ende = int.TryParse(Wo.Nach(a, "--sekunden"), out var s) ? DateTime.UtcNow.AddSeconds(s) : DateTime.MaxValue;
            string sagte = null;
            aus.WriteLine(b.Id + ": " + b.Quelle + (b.Direkt ? "" : "  ->  " + b.Ziel));
            while (DateTime.UtcNow < ende)
            {
                foreach (var z in b.Takt())
                {
                    aus.WriteLine(
                        z.Zeit
                            + "  "
                            + (
                                z.Kopie ? ">> "
                                : z.Art == LogArt.Fehler ? "!! "
                                : z.Art == LogArt.Ausgabe ? "   "
                                : "-- "
                            )
                            + (z.Datei != null ? z.Datei + ":" + z.Nummer + "  " : "")
                            + z.Text
                    );
                    if (z.Klartext != null)
                        aus.WriteLine("             " + z.Klartext);
                    if (z.Quelltext != null)
                        aus.WriteLine("             | " + z.Quelltext);
                }
                var w = b.WasJetzt();
                if (w != sagte)
                {
                    aus.WriteLine("           => " + w);
                    sagte = w;
                }
                aus.Flush();
                Thread.Sleep(500);
            }
            return 0;
        }
    }
}
