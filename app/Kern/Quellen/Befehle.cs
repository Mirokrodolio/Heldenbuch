using System;
using System.IO;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class QuelleBefehl : IBefehl
    {
        public string Name => "quelle";
        public string Hilfe =>
            T.X(
                "eigene Mod-Quellen: pruefen LINK|ORDNER|PAKET, merken LINK [--wahl ID], liste, nachsehen, annehmen LINK DATEI, einbauen LINK|ORDNER|PAKET --spiel ORDNER [--wahl ID] [--teil ID] [--ja], weg LINK [--spiel ORDNER] [--daten ORDNER]",
                "own mod sources: pruefen LINK|FOLDER|PACKAGE, merken LINK [--wahl ID], liste, nachsehen, annehmen LINK FILE, einbauen LINK|FOLDER|PACKAGE --spiel FOLDER [--wahl ID] [--teil ID] [--ja], weg LINK [--spiel FOLDER] [--daten FOLDER]"
            );

        public static IHoler Holer;

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var daten = Nach(a, "--daten");
            if (daten != null)
                Ablage.Setzen(daten);
            var spiel = Nach(a, "--spiel");
            if (spiel != null && !Spiel.Ordner(spiel))
                throw new HinweisFehler(T.X("Dort liegt keine sacred.exe: ", "No sacred.exe there: ") + spiel);
            var frei = a.Where((x, i) => !x.StartsWith("--") && (i == 0 || !a[i - 1].StartsWith("--") || a[i - 1] == "--ja")).ToList();
            var was = frei.FirstOrDefault();
            string Arg(int i) => i < frei.Count ? frei[i] : throw new HinweisFehler(Hilfe);
            var h = Holer ?? QuellenWahl.NeuerHoler();
            var ct = CancellationToken.None;
            switch (was)
            {
                case "pruefen":
                    return Pruefen(Arg(1), spiel, h, aus);
                case "merken":
                {
                    Allein_();
                    var s = QuellenWahl.Lesen(Arg(1), null, h, ct).GetAwaiter().GetResult();
                    var w = Nach(a, "--wahl");
                    var g =
                        w != null
                            ? s.Angebote.FirstOrDefault(x => x.Id == w)
                                ?? throw new HinweisFehler(T.X("Diese Auswahl gibt es dort nicht: ", "There is no such choice: ") + w)
                        : s.Angebote.Count == 1 ? s.Angebote[0]
                        : null;
                    if (g == null && s.Angebote.Count > 1)
                    {
                        Zeigen(s, aus);
                        aus.WriteLine(T.X("Bitte mit --wahl ID eine Datei nennen.", "Please name one file with --wahl ID."));
                        return 1;
                    }
                    var l = EigeneQuellen.Lesen();
                    var e = l.Merken(Arg(1), s, g);
                    if (e.Quelle == "ordner" && Directory.Exists(e.Eingabe))
                        EigeneQuellen.Uebernommen(e, Fassung.Aus(g ?? new Angebot()), e.Eingabe);
                    l.Schreiben();
                    aus.WriteLine(T.X("Gemerkt: ", "Kept: ") + e.Titel + (string.IsNullOrEmpty(g?.Version) ? "" : " " + g.Version));
                    return 0;
                }
                case "liste":
                    foreach (var g in EigeneQuellen.Lesen().Liste)
                        aus.WriteLine(
                            (g.Neu != null ? "* " : "  ")
                                + g.Titel.PadRight(32)
                                + (g.Da?.Version ?? "-")
                                + (g.Neu != null ? " -> " + g.Neu.Version : "")
                                + "  "
                                + g.Eingabe
                                + (g.Fehler != null ? "  !! " + g.Fehler : "")
                        );
                    return 0;
                case "nachsehen":
                {
                    Allein_();
                    var l = EigeneQuellen.Lesen();
                    var neu = l.Nachsehen(h, ct).GetAwaiter().GetResult();
                    l.Schreiben();
                    foreach (var g in neu)
                        aus.WriteLine(
                            T.X("Neu: ", "New: ")
                                + g.NeuName
                                + " "
                                + (g.Da?.Version ?? "-")
                                + " -> "
                                + g.Neu.Version
                                + (g.NurBrowser ? "  " + g.Seite : "")
                        );
                    foreach (var g in l.Liste.Where(x => x.Fehler != null))
                        aus.WriteLine("!! " + g.Titel + ": " + g.Fehler);
                    if (neu.Count == 0)
                        aus.WriteLine(T.X("Nichts Neues.", "Nothing new."));
                    return 0;
                }
                case "annehmen":
                {
                    Allein_();
                    var l = EigeneQuellen.Lesen();
                    var g = l.Suchen(Arg(1)) ?? throw new HinweisFehler(T.X("Dieser Link ist nicht gemerkt.", "This link is not kept."));
                    var s = QuellenWahl.Lesen(g.Eingabe, null, h, ct).GetAwaiter().GetResult();
                    var e = Annahme.Pruefen(s.Angebote.FirstOrDefault(x => x.Id == g.Wahl), Arg(2));
                    aus.WriteLine(e.Text);
                    if (e.Urteil == Urteil.Andere)
                        return 1;
                    EigeneQuellen.Uebernommen(g, e.Fassung);
                    l.Schreiben();
                    return Pruefen(Arg(2), spiel, h, aus);
                }
                case "einbauen":
                    Allein_();
                    if (spiel == null)
                        throw new HinweisFehler(
                            T.X("Bitte mit --spiel ORDNER sagen, in welches Spiel.", "Please say which game with --spiel FOLDER.")
                        );
                    return Installer.EigeneMods.Befehl(Arg(1), spiel, Nach(a, "--wahl"), Nach(a, "--teil"), a.Contains("--ja"), aus);
                case "weg":
                {
                    Allein_();
                    var l = EigeneQuellen.Lesen();
                    var g = l.Suchen(Arg(1)) ?? throw new HinweisFehler(T.X("Dieser Link ist nicht gemerkt.", "This link is not kept."));
                    l.Liste.Remove(g);
                    l.Schreiben();
                    aus.WriteLine(T.X("Entfernt: ", "Removed: ") + g.Titel);
                    return 0;
                }
                default:
                    aus.WriteLine(Hilfe);
                    return 2;
            }
        }

        static string Nach(string[] a, string n)
        {
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        static void Allein_()
        {
            if (!Allein.Nehmen())
                throw new HinweisFehler(
                    T.X("Die Zentrale ist gerade offen. Bitte erst schließen.", "Ancaria-Zentrale is open. Please close it first.")
                );
        }

        static int Pruefen(string was, string spiel, IHoler h, TextWriter aus)
        {
            was = QuellenWahl.Bereinigen(was);
            var q = QuellenWahl.Fuer(File.Exists(was) || Directory.Exists(was) ? was = Path.GetFullPath(was) : was);
            aus.WriteLine(T.X("Quelle: ", "Source: ") + (q?.Id ?? "-"));
            if (q == null || q.Id != "ordner")
            {
                Zeigen(QuellenWahl.Lesen(was, null, h, CancellationToken.None).GetAwaiter().GetResult(), aus);
                return 0;
            }
            if (Directory.Exists(was))
                Ordner.MussTaugen(was, spiel);
            var b = PaketPruefung.Pruefen(was, spiel);
            aus.WriteLine(b.Titel + ": " + b.Art);
            foreach (var t in b.Teile)
            {
                aus.WriteLine(
                    "  ["
                        + t.Art
                        + "] "
                        + t.Name
                        + " "
                        + t.Version
                        + "  "
                        + t.Id
                        + "  "
                        + t.Dateien.Count
                        + T.X(" Dateien, ", " files, ")
                        + Dateien.Groesse(t.Groesse)
                );
                foreach (var d in t.Dateien.Take(8))
                    aus.WriteLine("      " + d.Von + " -> " + d.Nach);
                if (t.Dateien.Count > 8)
                    aus.WriteLine("      ...");
                foreach (var w in t.Warnungen)
                    aus.WriteLine("    ! " + w);
            }
            foreach (var w in b.Warnungen)
                aus.WriteLine("  ! " + w);
            if (b.Hindernis != null)
                aus.WriteLine(b.Hindernis);
            return b.Teile.Count > 0 ? 0 : 1;
        }

        static void Zeigen(Quellenstand s, TextWriter aus)
        {
            aus.WriteLine(s.Titel);
            foreach (var a in s.Angebote)
                aus.WriteLine(
                    "  "
                        + a.Name
                        + "  "
                        + a.Version
                        + "  "
                        + a.Datum?.ToString("yyyy-MM-dd HH:mm")
                        + "  "
                        + a.Id
                        + (
                            a.NurBrowser
                                ? T.X("  (nur im Browser)  ", "  (browser only)  ") + a.Seite
                                : "  " + a.PaketUrl + (a.Sha256 != null ? "  sha256 " + a.Sha256.Substring(0, 12) + "…" : "")
                        )
                );
            if (s.Hinweis != null)
                aus.WriteLine(s.Hinweis);
        }
    }
}
