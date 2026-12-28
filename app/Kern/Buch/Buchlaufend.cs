using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Held;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        public const int Laufplatz = 96;
        public const string Laufdatei = "GAME96.PAK";
        const string Bote = "ancaria-start";
        static int auftragsnummer = (int)(DateTime.UtcNow.Ticks / 10000000 % 1000000000);

        static string Botenordner(string o) => Path.Combine(o, "mods", Bote);

        void Laufwerkzeuge()
        {
            werkzeuge["laeuft"] = d =>
            {
                bool l = Spiel.Ordner(Spielordner) && Spiel.Laeuft(Spielordner);
                Laufart(l);
                return l;
            };
            werkzeuge["standkopie"] = d => StandKopieren(S(d, "datei"));
            werkzeuge["standweg"] = d => StandLoeschen(S(d, "datei"));
            werkzeuge["laufend"] = d => Laufend();
            werkzeuge["zurueckoffen"] = d => Zurueckoffen(O);
            werkzeuge["zurueckfertig"] = d =>
            {
                var o = O;
                if (B(d, "ja"))
                    Sicherungen.ZuEndeBringen(o);
                else
                    Sicherungen.OffenLassen(o);
                return Lage();
            };
            werkzeuge["laufendholen"] = d => Gang(T.X("Sacred speichert deine Partie …", "Sacred is saving your game …"), g =>
                {
                    var a = Auftrag1("sichern", 60, g);
                    if (!Wahr(a, "ok"))
                        throw new HinweisFehler(LaufGrund(a));
                    return T1("staende", Staende(), "datei", Laufdatei, "zeit", Ms(DateTime.Now));
                });
            werkzeuge["laufendladen"] = d =>
                Gang(
                    T.X("Sacred lädt deine Partie …", "Sacred is loading your game …"),
                    g =>
                    {
                        var a = Auftrag1("laden", 90, g);
                        if (!Wahr(a, "ok"))
                            throw new HinweisFehler(LaufGrund(a));
                        return true;
                    },
                    true
                );
            werkzeuge["nachladen"] = d =>
            {
                var o = O;
                if (!Direktstart.BoteDa(o) && (L(d, "quests").Any() || L(d, "ort").Any()) && !Spiel.Laeuft(o) && Spiel.Info(o).ModsMoeglich)
                    Verbinden(o);
                Direktstart.Nachladen(
                    O,
                    S(d, "datei"),
                    L(d, "quests").Select(Convert.ToInt32).ToList(),
                    L(d, "ort").Select(Convert.ToInt32).ToArray()
                );
                return NachladenLesen(O, S(d, "datei"));
            };
        }

        static bool Wahr(Dictionary<string, object> a, string n) => a != null && a.TryGetValue(n, out var v) && v is bool b && b;

        static string LaufGrund(Dictionary<string, object> a)
        {
            var w =
                a == null ? "stumm"
                : a.TryGetValue("warum", out var x) ? x as string
                : null;
            return w == "netz"
                    ? T.X(
                        "Im Netzwerkspiel geht das nicht. Dort gehört die Partie allen.",
                        "This does not work in a network game, it belongs to everyone."
                    )
                : w == "keinheld"
                    ? T.X(
                        "Sacred ist noch im Hauptmenü. Lade erst einen Spielstand oder fang ein neues Spiel an.",
                        "Sacred is still in the main menu. Load a save or start a new game first."
                    )
                : w == "stumm"
                    ? T.X(
                        "Sacred antwortet nicht. Wechsle kurz ins Spiel und versuch es noch einmal.",
                        "Sacred does not answer. Switch to the game for a moment and try again."
                    )
                : T.X(
                    "Sacred kann gerade nicht speichern. Schließ im Spiel alle Fenster und das Menü und versuch es noch einmal.",
                    "Sacred cannot save right now. Close all windows and the menu in the game and try again."
                );
        }

        Dictionary<string, object> Auftrag1(string tu, int sekunden, Arbeitsgang g = null)
        {
            var o = O;
            if (!Spiel.Laeuft(o))
                throw new HinweisFehler(T.X("Sacred läuft gerade nicht.", "Sacred is not running."));
            Laufwache(o);
            var p = Botenordner(o);
            if (!File.Exists(Path.Combine(p, "mod.lua")))
                throw new HinweisFehler(
                    T.X(
                        "Die Verbindung zum Spiel fehlt noch. Starte Sacred einmal über „Spielen“, dann ist sie da.",
                        "The link to the game is missing. Start Sacred once with “Play” and it will be there."
                    )
                );
            int nr = Interlocked.Increment(ref auftragsnummer);
            Dateien.Schreiben(
                Path.Combine(p, "auftrag.json"),
                Js.Schreiben(T1("nr", nr, "tu", tu, "zeit", DateTimeOffset.UtcNow.ToUnixTimeSeconds()))
            );
            var antwort = Path.Combine(p, "antwort.json");
            var ende = DateTime.UtcNow.AddSeconds(sekunden);
            while (DateTime.UtcNow < ende)
            {
                g?.Halt.Token.ThrowIfCancellationRequested();
                Thread.Sleep(200);
                if (!File.Exists(antwort))
                {
                    if (!Spiel.Laeuft(o))
                        throw new HinweisFehler(T.X("Sacred wurde beendet.", "Sacred was closed."));
                    continue;
                }
                try
                {
                    var a = Js.Lesen(Dateien.TextLesen(antwort));
                    if (a.TryGetValue("nr", out var n) && Convert.ToInt32(n) == nr)
                        return a;
                }
                catch (Exception e)
                    when (e is IOException || e is FormatException || e is ArgumentException || e is UnauthorizedAccessException) { }
            }
            return null;
        }

        string laufart;

        void Laufwache(string o)
        {
            Laufart(Spiel.Laeuft(o));
            if (laufart != null && laufart != Spielart.Haupt(o, Spielart.Aktiv(o)))
                throw new HinweisFehler(
                    T.X(
                        "Die Grafik wurde umgestellt, während Sacred lief. Beende Sacred und starte es neu, dann geht es wieder.",
                        "The graphics were changed while Sacred was running. Quit Sacred and start it again, then it works."
                    )
                );
        }

        void Laufart(bool laeuft)
        {
            if (!laeuft)
                laufart = null;
            else if (laufart == null)
                laufart = Spielart.Haupt(Spielordner, Spielart.Aktiv(Spielordner));
        }

        object Laufend()
        {
            var o = O;
            if (!Spiel.Laeuft(o))
                return T1("laeuft", false);
            if (!File.Exists(Path.Combine(Botenordner(o), "mod.lua")))
                return T1("laeuft", true, "da", false, "warum", "ohne");
            var a = Auftrag1("wer", 4);
            return T1("laeuft", true, "da", Wahr(a, "da"), "netz", Wahr(a, "netz"), "warum", a == null ? "stumm" : null);
        }

        static bool Laufstand(string datei) => string.Equals(datei, Laufdatei, StringComparison.OrdinalIgnoreCase);

        static object NachladenLesen(string o, string datei)
        {
            var e = Direktstart.Merkblatt(o).Tafel(Direktstart.Kennung(o, datei));
            return T1("quests", e.Liste("quests").ToArray(), "ort", e.Liste("ort").ToArray());
        }

        object StandKopieren(string datei)
        {
            var o = O;
            var p = Heldenamt.Pfad(o, datei);
            var s = Path.GetDirectoryName(p);
            int n = 1;
            while (n < 90 && File.Exists(Path.Combine(s, "GAME" + n.ToString("00") + ".PAK")))
                n++;
            if (n >= 90 || !datei.StartsWith("GAME", StringComparison.OrdinalIgnoreCase))
                throw new HinweisFehler(T.X("Dafür ist kein Platz frei.", "There is no free slot for this."));
            var neu = "GAME" + n.ToString("00") + ".PAK";
            Beiwerk(o, neu, null);
            File.Copy(p, Path.Combine(s, neu), false);
            Beiwerk(o, datei, neu);
            return T1("staende", Staende(), "datei", neu);
        }

        static void Beiwerk(string o, string datei, string ziel)
        {
            var m = Path.Combine(o, "mods");
            var von = Spielart.Kennung(o, datei);
            if (Directory.Exists(m))
                foreach (var d in Directory.GetDirectories(m).Select(x => Path.Combine(x, "saves", von)).Where(Directory.Exists).ToList())
                    if (ziel == null)
                    {
                        foreach (var f in Dateien.Alle(d))
                            Schreibbar(f.Value);
                        Directory.Delete(d, true);
                    }
                    else
                        foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories))
                        {
                            var z = Path.Combine(Path.GetDirectoryName(d), Spielart.Kennung(o, ziel), f.Substring(d.Length + 1));
                            Directory.CreateDirectory(Path.GetDirectoryName(z));
                            File.Copy(f, z, true);
                        }
            Direktstart.MerkblattKopieren(o, datei, ziel);
        }

        static void Schreibbar(string p)
        {
            var a = File.GetAttributes(p);
            if ((a & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(p, a & ~FileAttributes.ReadOnly);
        }

        object StandLoeschen(string datei)
        {
            var o = O;
            Spiel.MussAusSein(o);
            var p = Heldenamt.Pfad(o, datei);
            Schreibbar(p);
            using (Dateien.Oeffnen(p, FileAccess.ReadWrite, FileShare.None)) { }
            Sicherungen.Anlegen(o, "loeschen", datei);
            File.Delete(p);
            Beiwerk(o, datei, null);
            try
            {
                if (Directory.GetFiles(Sicherungen.Ordner, "*_loeschen*.zip").Length > 10)
                    Sicherungen.Aufraeumen(o);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return Staende();
        }

        static object Zurueckoffen(string o)
        {
            var x = Sicherungen.Unterbrochen(o);
            if (x == null)
                return null;
            var s = File.Exists(x.Datei)
                ? Sicherungen.Alle().FirstOrDefault(y => y.Info != null && Dateien.Gleich(y.Datei, x.Datei))
                : null;
            int n = x.Staende.Count(y => y != Sicherungen.Truhe);
            return T1("n", n, "zeit", s == null ? (object)null : Ms(s.Info.Zeit), "da", s != null);
        }
    }
}
