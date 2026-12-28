using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Rettung
{
    public enum Urteil
    {
        Gut,
        Schlecht,
        SchonVorher,
        NichtGeprueft,
    }

    public sealed class Probewunsch
    {
        public ICollection<string> Neu = new string[0];

        public IDictionary<string, string> AusOrdner = new Dictionary<string, string>();

        public ICollection<string> An;
        public string Stand;
        public double Sekunden = 8;
        public bool Immer;
    }

    public sealed class Probeergebnis
    {
        public Urteil Urteil;
        public string Satz = "";
        public List<ModFehler> Fehler = new List<ModFehler>();
        public string Protokolle,
            Stelle;
        public int Starts;
        public double Sekunden;

        public bool ZurueckAnbieten => Urteil == Urteil.Schlecht;
    }

    public static class Probelauf
    {
        public static bool Eingeschaltet
        {
            get => Merkzettel.Lesen().ProbelaufNachUpdate;
            set => Merkzettel.Aendern(m => m.ProbelaufNachUpdate = value);
        }

        public static Task<Probeergebnis> MachenAsync(string spiel, Probewunsch w = null, CancellationToken ab = default) =>
            Task.Run(() => Machen(spiel, w, ab), ab);

        public static Probeergebnis Machen(string spiel, Probewunsch w = null, CancellationToken ab = default)
        {
            w = w ?? new Probewunsch();
            var r = new Probeergebnis { Urteil = Urteil.NichtGeprueft };
            if (!w.Immer && !Eingeschaltet)
            {
                r.Satz = T.X("Der Probelauf nach Updates ist ausgeschaltet.", "The test run after updates is switched off.");
                return r;
            }
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                using (Probeschloss.Nehmen(spiel))
                {
                    Probekopie.AllesWeg(spiel);
                    var da = ModListe.VomSpiel(spiel).Where(m => !m.Kaputt).ToList();
                    foreach (var x in w.AusOrdner)
                    {
                        var neu = ModListe.Einer(x.Value);
                        if (neu.Kaputt)
                        {
                            r.Urteil = Urteil.Schlecht;
                            r.Satz = "„" + x.Key + "“: " + neu.Fehler;
                            return r;
                        }
                        var alt = da.FindIndex(m => m.Id == x.Key);
                        if (alt >= 0)
                        {
                            neu.Ordner = da[alt].Ordner;
                            da[alt] = neu;
                        }
                        else
                            da.Add(neu);
                    }
                    var neue = new HashSet<string>(w.Neu.Concat(w.AusOrdner.Keys));
                    var an = ModListe.MitBedarf((w.An ?? GearZustand.Lesen(spiel).Angeschaltet(da)).Concat(w.AusOrdner.Keys), da);
                    var stand = w.Stand ?? Spielstaende.Neuester(spiel);
                    var k = Probekopie.Anlegen(spiel, 1);
                    try
                    {
                        Startbericht Lauf(ICollection<string> mods, Probekopie wo)
                        {
                            ab.ThrowIfCancellationRequested();
                            r.Starts++;
                            var b = Probestart.Laufen(
                                wo,
                                new Startauftrag
                                {
                                    Mods = mods,
                                    Da = da,
                                    Stand = stand,
                                    Sekunden = w.Sekunden,
                                    Instanz = "rettung-probe",
                                },
                                ab
                            );
                            ab.ThrowIfCancellationRequested();
                            return b;
                        }
                        var eins = Lauf(an, k);
                        r.Fehler = eins.Fehler;
                        r.Stelle = eins.Stelle;
                        string N(string id) => da.FirstOrDefault(m => m.Id == id)?.Anzeigename ?? id;
                        if (eins.Ausgang == Ausgang.KeinStart)
                        {
                            r.Satz = T.X(
                                "Der Probelauf klappte auf diesem PC nicht. Ob alles läuft, siehst du beim nächsten Spielen.",
                                "The test run did not work on this PC. You will see when you next play."
                            );
                            return r;
                        }
                        var schwer = eins.Fehler.Where(f => f.Schwer).ToList();
                        if (!eins.Schlecht && schwer.Count == 0)
                        {
                            r.Urteil = Urteil.Gut;
                            r.Satz = T.X("Kurz probegestartet: Das Spiel läuft.", "Quick test start: the game runs.");
                            return r;
                        }

                        r.Protokolle = Ablegen(eins);
                        var ohne = new HashSet<string>(an);
                        foreach (var id in neue)
                        {
                            foreach (var a in ModListe.Abhaengige(id, da, ohne))
                                ohne.Remove(a.Id);
                            ohne.Remove(id);
                        }
                        bool bekannt = neue.Count > 0;
                        if (!eins.Schlecht)
                        {
                            var daran = bekannt ? schwer.Where(f => neue.Contains(f.Id)).ToList() : schwer;
                            r.Urteil = daran.Count > 0 ? Urteil.Schlecht : Urteil.SchonVorher;
                            r.Satz =
                                string.Join(" ", (daran.Count > 0 ? daran : schwer).Take(2).Select(f => f.Satz(N(f.Id))))
                                + T.X(" Das Spiel selbst läuft.", " The game itself runs.");
                            return r;
                        }
                        var was =
                            eins.Ausgang == Ausgang.Haenger ? T.X("friert das Spiel ein", "the game freezes")
                            : eins.Ausgang == Ausgang.Beendet ? T.X("geht das Spiel von selbst zu", "the game closes by itself")
                            : T.X("stürzt das Spiel ab", "the game crashes");
                        r.Stelle = eins.Stelle;

                        var grundlage = w.Neu.Where(id => da.All(m => m.Id != id)).ToList();
                        if (grundlage.Count > 0)
                        {
                            r.Urteil = Urteil.Schlecht;
                            r.Satz = T.X(
                                "Seit dem Update von " + string.Join(" und ", grundlage) + " " + was + ".",
                                "Since the update of " + string.Join(" and ", grundlage) + ", " + was + "."
                            );
                            return r;
                        }
                        var zwei = Lauf(ohne, k);
                        if (zwei.Schlecht)
                        {
                            r.Urteil = Urteil.SchonVorher;
                            r.Satz = bekannt
                                ? T.X(
                                    "Im Probelauf " + was + ", aber auch ohne die neuen Mods. Am Update liegt es nicht.",
                                    "In the test run " + was + ", but also without the new mods. It is not the update."
                                )
                                : T.X("Im Probelauf " + was + ", auch ohne Mods.", "In the test run " + was + ", even without mods.");
                            if (!bekannt)
                                r.Satz = T.X("Im Probelauf " + was + ".", "In the test run " + was + ".");
                            if (!bekannt)
                                r.Urteil = Urteil.Schlecht;
                            return r;
                        }
                        if (!bekannt)
                        {
                            r.Urteil = Urteil.Gut;
                            r.Satz = T.X(
                                "Der erste Probestart ging schief, der zweite lief. Behalte es im Auge.",
                                "The first test start failed, the second one ran. Keep an eye on it."
                            );
                            return r;
                        }
                        r.Urteil = Urteil.Schlecht;
                        r.Satz =
                            neue.Count == 1
                                ? T.X(
                                    "Mit der neuen Fassung von „" + N(neue.First()) + "“ " + was + ". Ohne sie läuft es.",
                                    "With the new version of “" + N(neue.First()) + "”, " + was + ". Without it, it runs."
                                )
                                : T.X(
                                    "Mit den neuen Mods " + was + ". Ohne sie läuft es.",
                                    "With the new mods " + was + ". Without them, it runs."
                                );
                        return r;
                    }
                    finally
                    {
                        k.Weg();
                        r.Sekunden = uhr.Elapsed.TotalSeconds;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
            {
                r.Urteil = Urteil.NichtGeprueft;
                r.Satz = T.X("Der Probelauf ging nicht: ", "The test run did not work: ") + e.Message;
                r.Sekunden = uhr.Elapsed.TotalSeconds;
                return r;
            }
        }

        public static string Ablegen(Startbericht b)
        {
            if (b == null || b.Gear == "")
                return null;
            try
            {
                var o = Path.Combine(Ablage.Einstellungen, "Probeprotokolle");
                var z = Path.Combine(o, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                Dateien.Schreiben(Path.Combine(z, "SacredGear.log"), b.Gear);
                Dateien.Schreiben(Path.Combine(z, "SacredBild.log"), b.Bild);
                foreach (var x in Directory.GetDirectories(o).OrderByDescending(x => x, StringComparer.Ordinal).Skip(5))
                    Directory.Delete(x, true);
                return z;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }
    }

    public sealed class Probeschloss : IDisposable
    {
        readonly Semaphore s;

        Probeschloss(Semaphore s)
        {
            this.s = s;
        }

        public static void Aufraeumen(string spiel)
        {
            if (!Directory.Exists(Path.Combine(Dateien.Normal(spiel), Probekopie.Sammelordner)))
                return;
            try
            {
                using (Nehmen(spiel))
                    Probekopie.AllesWeg(spiel);
            }
            catch (HinweisFehler) { }
        }

        public static Probeschloss Nehmen(string spiel)
        {
            var s = new Semaphore(1, 1, @"Local\Ancaria-Probe-" + Ablage.Kennung(spiel));
            if (s.WaitOne(300))
                return new Probeschloss(s);
            s.Dispose();
            throw new HinweisFehler(
                T.X(
                    "Es läuft gerade schon ein Probestart. Bitte warte, bis er fertig ist.",
                    "A test start is already running. Please wait until it is done."
                )
            );
        }

        public void Dispose()
        {
            Probestart.FlaecheWeg();
            s.Release();
            s.Dispose();
        }
    }

    public sealed class ProbelaufBefehl : IBefehl
    {
        public string Name => "probelauf";
        public string Hilfe =>
            T.X(
                "prüft nach einem Update, ob das Spiel noch läuft [--spiel ORDNER] [--neu a,b] [--ordner ID=ORDNER] [--stand GAME03.PAK]",
                "checks after an update whether the game still runs [--spiel FOLDER] [--neu a,b] [--ordner ID=FOLDER] [--stand GAME03.PAK]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var o = Zeile.Spielordner(a);
            var w = new Probewunsch
            {
                Neu = Zeile.Liste(a, "--neu"),
                Stand = Zeile.Nach(a, "--stand"),
                Immer = !a.Contains("--nur-wenn-an"),
            };
            for (int i = 0; i + 1 < a.Length; i++)
                if (a[i] == "--ordner")
                {
                    var t = a[i + 1].Split(new[] { '=' }, 2);
                    w.AusOrdner[t[0]] = t[1];
                }
            var r = Probelauf.Machen(o, w, Zeile.Abbruch().Token);
            aus.WriteLine(r.Urteil + ": " + r.Satz + (r.Stelle == null ? "" : " [" + r.Stelle + "]"));
            foreach (var f in r.Fehler.Take(6))
                aus.WriteLine("  " + f.Satz(f.Id) + " " + Protokoll.Kurz(f.Roh));
            aus.WriteLine(string.Format("{0} Starts, {1:0.0} s", r.Starts, r.Sekunden) + (r.Protokolle == null ? "" : ", " + r.Protokolle));
            return r.Urteil == Urteil.Gut ? 0
                : r.Urteil == Urteil.Schlecht ? 1
                : r.Urteil == Urteil.SchonVorher ? 3
                : 2;
        }
    }
}
