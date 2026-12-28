using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Werkbank
{
    public sealed class WerkbankMerkzettel
    {
        public sealed class E
        {
            public string Ordner,
                Ziel;
        }

        public List<E> Mods = new List<E>();
        public Dictionary<string, string> Kopien = new Dictionary<string, string>();
        static string Pfad => Path.Combine(Ablage.Einstellungen, "werkbank.json");

        public static WerkbankMerkzettel Lesen()
        {
            try
            {
                return File.Exists(Pfad)
                    ? Js.Als<WerkbankMerkzettel>(Dateien.TextLesen(Pfad)) ?? new WerkbankMerkzettel()
                    : new WerkbankMerkzettel();
            }
            catch (Exception e)
                when (e is IOException || e is ArgumentException || e is InvalidOperationException || e is UnauthorizedAccessException)
            {
                return new WerkbankMerkzettel();
            }
        }

        public void Schreiben()
        {
            try
            {
                Dateien.Schreiben(Pfad, Js.Schreiben(this));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        public void Benutzt(string ordner, string ziel = null)
        {
            ordner = Dateien.Normal(ordner);
            var e = Mods.FirstOrDefault(x => Dateien.Gleich(x.Ordner, ordner)) ?? new E { Ordner = ordner };
            if (ziel != null)
                e.Ziel = Dateien.Normal(ziel);
            Mods.Remove(e);
            Mods.Insert(0, e);
            if (Mods.Count > 12)
                Mods.RemoveRange(12, Mods.Count - 12);
            Schreiben();
        }

        public string ZielFuer(string ordner) =>
            Mods.FirstOrDefault(x => Dateien.Gleich(x.Ordner, ordner))?.Ziel
            ?? Mods.Select(x => x.Ziel).FirstOrDefault(x => x != null)
            ?? Veroeffentlicher.StandardZiel;
    }

    public sealed class LiveZeile
    {
        public string Zeit,
            Text,
            Klartext,
            Datei,
            Quelltext;
        public int Nummer;
        public LogArt Art;
        public bool Kopie,
            Frueher;
        public List<string> Mehr = new List<string>();
    }

    public sealed class Beobachter
    {
        public readonly string Quelle,
            Spielordner,
            Ziel,
            Id;
        readonly string logPfad;
        readonly bool selbst;
        readonly ModLog log,
            helferLog;

        public bool Einspielen;

        public bool NeuLaden;
        public const string HelferId = "ancaria-werkbank";
        string HelferOrdner => Path.Combine(Spielordner, "mods", HelferId);

        public bool HelferDa => File.Exists(Path.Combine(HelferOrdner, "mod.lua"));
        public bool HelferLaeuft { get; private set; }
        public bool Laeuft { get; private set; }
        public string Geladen { get; private set; }
        public bool Veraltet { get; private set; }
        public bool Neustart { get; private set; }
        public bool ImSpiel { get; private set; }
        public int Offen { get; private set; }
        public string Problem { get; private set; }
        public int FehlerSeitLaden { get; private set; }

        public bool Direkt => selbst;
        Dictionary<string, string> stand;
        readonly HashSet<string> kopiert = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool gesichert,
            erster = true,
            zielWarDa;
        DateTime laeuftGeprueft,
            gebeten;
        TimeSpan letzteKopie;

        public Beobachter(string quelle, string spiel, string logDatei = null)
        {
            Quelle = Dateien.Normal(quelle);
            Spielordner = Dateien.Normal(spiel);
            var m = ModPruefung.Einlesen(Quelle).Mod;
            if (m.Kaputt)
            {
                var alt = Regex.Match(Dateien.TextLesen(Path.Combine(Quelle, "mod.lua")), @"\bid\s*=\s*['""]([A-Za-z0-9_\-]+)['""]");
                Id = alt.Success ? alt.Groups[1].Value : m.Ordner;
            }
            else
                Id = m.Id;
            var da = ModListe.VomSpiel(Spielordner).FirstOrDefault(x => x.Id == Id);
            Ziel = da?.Pfad ?? Path.Combine(Spielordner, "mods", Id);
            selbst = Dateien.Gleich(Ziel, Quelle);
            zielWarDa = Directory.Exists(Ziel);
            logPfad = logDatei ?? Path.Combine(Spielordner, "SacredGear.log");
            log = new ModLog(logPfad, Id, Path.GetFileName(Ziel));
            helferLog = new ModLog(logPfad, HelferId, HelferId);
        }

        public List<LiveZeile> Takt()
        {
            var raus = new List<LiveZeile>();
            if ((DateTime.UtcNow - laeuftGeprueft).TotalSeconds > 2)
            {
                Laeuft = Spiel.Laeuft(Spielordner);
                laeuftGeprueft = DateTime.UtcNow;
            }
            foreach (var e in log.Neues())
            {
                Merken(e);
                raus.Add(Zeile(e));
            }
            foreach (var e in helferLog.Neues())
                if (e.Art == LogArt.Geladen)
                    HelferLaeuft = true;
                else if (e.Art == LogArt.Entladen || e.Art == LogArt.NeuerStart)
                    HelferLaeuft = false;
            if (erster)
                foreach (var z in raus)
                    z.Frueher = true;
            Dictionary<string, string> neu;
            try
            {
                neu = Abdruck(Quelle);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler)
            {
                Problem = e.Message;
                erster = false;
                return raus;
            }
            if (selbst)
            {
                if (stand != null)
                {
                    var g = Unterschied(stand, neu);
                    if (g.Count > 0)
                    {
                        Geaendert(g);
                        raus.Add(
                            new LiveZeile
                            {
                                Zeit = Uhr(),
                                Kopie = true,
                                Text = T.X("Gespeichert: ", "Saved: ") + Namen(g),
                            }
                        );
                    }
                }
                stand = neu;
                Offen = 0;
                ImSpiel = true;
                erster = false;
                return raus;
            }
            Problem = null;
            var hier = Directory.Exists(Ziel) ? Abdruck(Ziel) : new Dictionary<string, string>();
            var fehlt = neu.Where(x => !hier.TryGetValue(x.Key, out var h) || h != x.Value).Select(x => x.Key).ToList();
            var weg = kopiert.Where(x => !neu.ContainsKey(x) && hier.ContainsKey(x)).ToList();
            ImSpiel = hier.Count > 0;
            Offen = fehlt.Count + weg.Count;

            bool ruhig = stand != null && Unterschied(stand, neu).Count == 0;
            stand = neu;
            if (Einspielen && Offen > 0 && ruhig)
                raus.Add(Kopieren(fehlt, weg));
            erster = false;
            return raus;
        }

        LiveZeile Kopieren(List<string> fehlt, List<string> weg)
        {
            var fertig = new List<string>();
            try
            {
                Sichern();
                bool neuerMod = !Directory.Exists(Ziel);
                foreach (var k in fehlt)
                {
                    var von = Path.Combine(Quelle, k.Replace('/', '\\'));
                    var nach = Path.Combine(Ziel, k.Replace('/', '\\'));
                    Dateien.Schreiben(nach, Dateien.Lesen(von));
                    fertig.Add(k);
                    kopiert.Add(k);
                }
                foreach (var k in weg)
                {
                    File.Delete(Path.Combine(Ziel, k.Replace('/', '\\')));
                    kopiert.Remove(k);
                    fertig.Add(k);
                }

                if (fertig.Any(IstStil) && FensterAktiv)
                    foreach (var x in Dateien.Alle(Ziel).Where(x => x.Key.EndsWith(".rml", StringComparison.OrdinalIgnoreCase)))
                        File.SetLastWriteTimeUtc(x.Value, DateTime.UtcNow);
                if (neuerMod && Laeuft)
                    Neustart = true;
                Offen = 0;
                ImSpiel = true;
                Geaendert(fertig);
                var m = WerkbankMerkzettel.Lesen();
                m.Kopien[Ziel.ToLowerInvariant()] = Fingerabdruck(Ziel);
                m.Schreiben();
                return new LiveZeile
                {
                    Zeit = Uhr(),
                    Kopie = true,
                    Text = T.X("Ins Spiel kopiert: ", "Copied into the game: ") + Namen(fertig),
                };
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                if (fertig.Count > 0)
                    Geaendert(fertig);
                Problem =
                    T.X(
                        "Eine Datei wird gerade benutzt. Ich versuche es gleich noch einmal. ",
                        "A file is in use. I will try again in a moment. "
                    ) + e.Message;
                Offen = fehlt.Count + weg.Count - fertig.Count;
                return new LiveZeile
                {
                    Zeit = Uhr(),
                    Kopie = true,
                    Art = LogArt.Hinweis,
                    Text = Problem,
                };
            }
        }

        void Sichern()
        {
            if (gesichert)
                return;
            gesichert = true;
            if (!Directory.Exists(Ziel))
                return;
            if (WerkbankMerkzettel.Lesen().Kopien.TryGetValue(Ziel.ToLowerInvariant(), out var f) && f == Fingerabdruck(Ziel))
                return;
            var v = Regex.Replace(ModListe.Einer(Ziel).Version, @"[^\w.\-]", "_");
            Dateien.OrdnerKopieren(
                Ziel,
                Path.Combine(
                    Spielordner,
                    "Ancaria-Rueckweg",
                    Id + " " + (v == "" ? "x" : v) + " " + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")
                )
            );
        }

        static bool IstStil(string x) => x.EndsWith(".rcss", StringComparison.OrdinalIgnoreCase);

        static bool IstFenster(string x) => IstStil(x) || x.EndsWith(".rml", StringComparison.OrdinalIgnoreCase);

        public bool FensterAktiv =>
            FensterSofort(Spielordner)
            && log.Beginn is DateTime b
            && File.GetLastWriteTime(Path.Combine(Spielordner, "mods", ".rml-hot")) < b;

        void Geaendert(List<string> was)
        {
            letzteKopie = DateTime.Now.TimeOfDay;
            if (!Laeuft)
                return;
            if (was.All(IstFenster) && FensterAktiv && !Veraltet)
                return;
            Veraltet = true;
            if (
                was.Any(x => Regex.IsMatch(x, @"^(overlay\.txt|(patches|constants|PAK|bin|World|scripts)/)", RegexOptions.IgnoreCase))
                || was.Any(IstStil) && !FensterAktiv
            )
                Neustart = true;
            if (NeuLaden && HelferLaeuft && !Neustart)
                Bitten();
        }

        void Bitten()
        {
            try
            {
                Dateien.Schreiben(
                    Path.Combine(HelferOrdner, "auftrag.json"),
                    Json.Schoen(new Dictionary<string, object> { ["nr"] = DateTime.UtcNow.Ticks.ToString(), ["id"] = Id })
                );
                gebeten = DateTime.UtcNow;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        void Merken(LogEintrag e)
        {
            if (e.Art == LogArt.NeuerStart)
            {
                Geladen = null;
                Veraltet = Neustart = false;
                FehlerSeitLaden = 0;
            }
            else if (e.Art == LogArt.Geladen)
            {
                Geladen = e.Version;
                FehlerSeitLaden = 0;
                var d = e.Zeit - letzteKopie;
                if (d.TotalHours < -12)
                    d += TimeSpan.FromHours(24);
                if (d.TotalMilliseconds >= 0)
                    Veraltet = false;
            }
            else if (e.Art == LogArt.Entladen)
                Geladen = null;
            else if (e.Art == LogArt.Fehler)
                FehlerSeitLaden++;
        }

        LiveZeile Zeile(LogEintrag e)
        {
            var z = new LiveZeile
            {
                Zeit = e.Zeit.ToString(@"hh\:mm\:ss"),
                Art = e.Art,
                Text = e.Art == LogArt.Fehler ? ModLog.Kern(e.Text) : e.Text,
                Klartext = e.Klartext,
                Datei = e.Datei,
                Nummer = e.Zeile,
                Mehr = e.Mehr,
            };
            if (e.Datei == null || e.Zeile < 1)
                return z;
            try
            {
                var q = Dateien.TextLesen(Path.Combine(Quelle, e.Datei.Replace('/', '\\'))).Split('\n');
                if (e.Zeile <= q.Length)
                {
                    var t = q[e.Zeile - 1].Trim();
                    z.Quelltext = t.Length > 120 ? t.Substring(0, 120) + "…" : t;
                }
            }
            catch (Exception x) when (x is IOException || x is UnauthorizedAccessException || x is ArgumentException) { }
            return z;
        }

        public string WasJetzt()
        {
            if (Problem != null)
                return Problem;
            if (Offen > 0 && !Einspielen)
                return !ImSpiel
                    ? T.X(
                        "Dein Mod ist noch nicht im Spiel. Schalte das Kopieren ein.",
                        "Your mod is not in the game yet. Switch copying on."
                    )
                    : T.X(
                        "Dein Ordner ist neuer als die Fassung im Spiel. Schalte das Kopieren ein.",
                        "Your folder is newer than the version in the game. Switch copying on."
                    );
            if (Offen > 0)
                return T.X("Kopiere gleich …", "Copying in a moment …");
            if (!Laeuft)
                return T.X("Alles bereit. Starte das Spiel und lade einen Spielstand.", "All set. Start the game and load a save.");
            if (Neustart)
                return T.X(
                    "Das hier liest Sacred nur beim Start. Bitte das Spiel einmal neu starten.",
                    "Sacred reads this only at the start. Please restart the game once."
                );
            if (Veraltet && (DateTime.UtcNow - gebeten).TotalSeconds < 6)
                return T.X("Das Spiel lädt den Mod gerade neu …", "The game is reloading the mod …");
            if (Veraltet)
                return T.X(
                    "Im Spiel läuft noch die alte Fassung. Drück dort F11, schalte den Mod aus und wieder an.",
                    "The old version is still running. Press F11 in the game and switch the mod off and on again."
                );
            if (Geladen == null)
                return T.X(
                    "Der Mod ist im Spiel nicht an. Drück dort F11 und schalte ihn ein.",
                    "The mod is not on in the game. Press F11 there and switch it on."
                );
            return FehlerSeitLaden > 0
                ? T.X(
                    "Der Mod läuft und hat Fehler gemeldet. Die Erklärung steht unten.",
                    "The mod is running and reported errors. See the explanation below."
                )
                : T.X("Die neue Fassung läuft im Spiel, Version ", "The new version is running in the game, version ") + Geladen + ".";
        }

        static string Uhr() => DateTime.Now.ToString("HH:mm:ss");

        static string Namen(List<string> l) =>
            string.Join(", ", l.Take(4)) + (l.Count > 4 ? T.X(" und ", " and ") + (l.Count - 4) + T.X(" weitere", " more") : "");

        static List<string> Unterschied(Dictionary<string, string> a, Dictionary<string, string> b) =>
            a.Keys.Union(b.Keys).Where(k => !a.TryGetValue(k, out var x) || !b.TryGetValue(k, out var y) || x != y).ToList();

        Dictionary<string, string> Abdruck(string o)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var x in ModPruefung.Einlesen(o).Drin)
            {
                var i = new FileInfo(x.Value);
                if (!i.Exists)
                    continue;
                var s = i.Length + "/" + i.LastWriteTimeUtc.Ticks;
                if (!summen.TryGetValue(x.Value, out var c) || c.Key != s)
                    summen[x.Value] = c = new KeyValuePair<string, string>(s, Dateien.Sha(Dateien.Lesen(x.Value)));
                d[x.Key] = c.Value;
            }
            return d;
        }

        readonly Dictionary<string, KeyValuePair<string, string>> summen = new Dictionary<string, KeyValuePair<string, string>>(
            StringComparer.OrdinalIgnoreCase
        );

        string Fingerabdruck(string o) =>
            Dateien
                .Sha(
                    Encoding.UTF8.GetBytes(
                        string.Join("\n", Abdruck(o).OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + " " + x.Value))
                    )
                )
                .Substring(0, 16);

        public static bool FensterSofort(string spiel) => File.Exists(Path.Combine(spiel, "mods", ".rml-hot"));

        public static void FensterSofortSetzen(string spiel, bool an)
        {
            var p = Path.Combine(spiel, "mods", ".rml-hot");
            if (an)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(p));
                if (!File.Exists(p))
                    File.WriteAllBytes(p, new byte[0]);
            }
            else if (File.Exists(p) && new FileInfo(p).Length == 0)
                File.Delete(p);
        }
    }
}
