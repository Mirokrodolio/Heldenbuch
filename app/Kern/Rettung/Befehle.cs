using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Rettung
{
    static class Zeile
    {
        public static string Nach(string[] a, string n)
        {
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        public static string Spielordner(string[] a)
        {
            var d = Nach(a, "--daten");
            if (d != null)
                Ablage.Setzen(d);
            var sp = Nach(a, "--sprache");
            if (sp != null)
                T.Deutsch = sp == "de";
            var s = Nach(a, "--spiel");
            if (s != null && !Spiel.Ordner(s))
                throw new HinweisFehler(T.X("Dort liegt keine sacred.exe: ", "No sacred.exe there: ") + s);
            return s
                ?? Spiel.Gemerktes()
                ?? throw new HinweisFehler(
                    T.X("Kein Spielordner gefunden. Nenn ihn mit --spiel ORDNER.", "No game folder found. Name it with --spiel FOLDER.")
                );
        }

        public static double Zahl(string[] a, string n, double sonst) =>
            double.TryParse(
                Nach(a, n),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out var v
            )
                ? v
                : sonst;

        public static List<string> Liste(string[] a, string n) =>
            (Nach(a, n) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();

        public static CancellationTokenSource Abbruch()
        {
            var c = new CancellationTokenSource();
            Console.CancelKeyPress += (o, e) =>
            {
                e.Cancel = true;
                c.Cancel();
            };
            return c;
        }
    }

    public sealed class ProbestartBefehl : IBefehl
    {
        public string Name => "probestart";
        public string Hilfe =>
            T.X(
                "startet das Spiel einmal unsichtbar mit den eingeschalteten Mods [--mods a,b|alle|keine] [--stand GAME03.PAK|kein] [--sekunden 8]",
                "starts the game once, invisibly, with the mods that are on [--mods a,b|alle|keine] [--stand GAME03.PAK|kein] [--sekunden 8]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var o = Zeile.Spielordner(a);
            var da = ModListe.VomSpiel(o).Where(m => !m.Kaputt).ToList();
            var w = Zeile.Nach(a, "--mods");
            var an =
                w == null ? GearZustand.Lesen(o).Angeschaltet(da)
                : w == "alle" ? new HashSet<string>(da.Select(m => m.Id))
                : w == "keine" ? new HashSet<string>()
                : ModListe.MitBedarf(Zeile.Liste(a, "--mods"), da);
            var s = Zeile.Nach(a, "--stand");
            s = s == "kein" ? null : s ?? Spielstaende.Neuester(o);
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            if (a.Contains("--ohne-flaeche"))
                Probestart.EigeneFlaeche = false;
            if (a.Contains("--kopieren"))
                Probekopie.NurKopieren = true;
            using (Probeschloss.Nehmen(o))
            {
                Probekopie.AllesWeg(o);
                uhr.Restart();
                var k = Probekopie.Anlegen(o, 1);
                aus.WriteLine(
                    "Probekopie: {0:0.0} s, {1}{2}",
                    uhr.Elapsed.TotalSeconds,
                    Dateien.Groesse(k.Belegt),
                    k.OhneVerknuepfung ? ", ohne Verknüpfungen" : ""
                );
                try
                {
                    var b = Probestart.Laufen(
                        k,
                        new Startauftrag
                        {
                            Mods = an,
                            Da = da,
                            Stand = s,
                            Sekunden = Zeile.Zahl(a, "--sekunden", 8),
                            Instanz = Zeile.Nach(a, "--name") ?? "rettung",
                            Bild = Zeile.Nach(a, "--bild"),
                        },
                        Zeile.Abbruch().Token
                    );
                    uhr.Restart();
                    aus.WriteLine(
                        "{0} (Code {1:x}, {2}) nach {3:0.0} s, Menü {4:0.0} s, Welt {5:0.0} s, im Spiel {6:0.0} s, {7} Bilder, {8} Mods geladen",
                        b.Was,
                        b.Code,
                        b.Stelle ?? b.Stufe,
                        b.Dauer,
                        b.BisMenue,
                        b.BisWelt,
                        b.ImSpiel,
                        b.Bilder,
                        b.Geladen.Count
                    );
                    foreach (var f in b.Fehler)
                        aus.WriteLine("  " + f.Satz(f.Id) + " " + Protokoll.Kurz(f.Roh));
                    if (a.Contains("--log"))
                        aus.WriteLine(b.Gear);
                    return b.Ausgang == Ausgang.Gut ? 0
                        : b.Schlecht ? 1
                        : 2;
                }
                finally
                {
                    uhr.Restart();
                    if (!a.Contains("--behalten"))
                        aus.WriteLine("Aufgeräumt: {0} ({1:0.0} s)", k.Weg(), uhr.Elapsed.TotalSeconds);
                }
            }
        }
    }

    public static class Spielstaende
    {
        public static List<StandInfo> Liste(string spiel) =>
            StandInfo
                .Alle(spiel)
                .Where(s =>
                    !s.IstHeld
                    && !s.Netz
                    && s.Fehler == null
                    && System.Text.RegularExpressions.Regex.IsMatch(
                        s.Datei,
                        @"^GAME\d\d\.PAK$",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase
                    )
                )
                .OrderByDescending(s => File.GetLastWriteTimeUtc(Path.Combine(Spielart.Ordner(spiel), s.Datei)))
                .ToList();

        public static string Neuester(string spiel) => Liste(spiel).FirstOrDefault()?.Datei;
    }

    public static class Eingriff
    {
        public static List<string> Ausschalten(string spiel, IEnumerable<string> ids)
        {
            var da = ModListe.VomSpiel(spiel);
            var z = GearZustand.Lesen(spiel);
            var an = z.Angeschaltet(da);
            var weg = new HashSet<string>(ids.Where(an.Contains));
            foreach (var id in weg.ToList())
            foreach (var a in ModListe.Abhaengige(id, da, an))
                weg.Add(a.Id);
            if (weg.Count == 0)
                return new List<string>();
            an.ExceptWith(weg);
            z.Setzen(da, an);
            z.Schreiben(spiel);
            return weg.ToList();
        }

        public static void Einschalten(string spiel, IEnumerable<string> ids)
        {
            var da = ModListe.VomSpiel(spiel);
            var z = GearZustand.Lesen(spiel);
            z.Setzen(da, ModListe.MitBedarf(z.Angeschaltet(da).Concat(ids), da.Where(m => !m.Kaputt)));
            z.Schreiben(spiel);
        }
    }
}
