using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Rettung
{
    public enum FundArt
    {
        Schuldig,
        Paar,
        ModFehler,
        AuchOhneMods,
        Spielstand,
        KeinFund,
        Abgebrochen,
        GehtNicht,
    }

    public sealed class Fund
    {
        public FundArt Art;
        public List<string> Mods = new List<string>();
        public double Sicher,
            Haeufig;
        public int Mit,
            MitSchlecht,
            Ohne,
            OhneGut;
        public Ausgang Was;
        public string Stelle,
            Stand;
        public List<ModFehler> Fehler = new List<ModFehler>();
        public Fund Weiterer;
        public int Starts;
        public TimeSpan Dauer;
        public double Spielzeit;
        public string Protokolle,
            Grund;
        public bool OhneAuchSchlecht;

        public string Vorschlag => Mods.LastOrDefault();

        public List<string> Ausschalten
        {
            get
            {
                var l = new List<string>();
                for (var f = this; f != null; f = f.Weiterer)
                    if (f.Art == FundArt.Schuldig || f.Art == FundArt.Paar)
                        l.Add(f.Vorschlag);
                    else if (f.Art == FundArt.ModFehler)
                        l.AddRange(f.Mods);
                return l.Distinct().ToList();
            }
        }

        string Name(string id) => Namen != null && Namen.TryGetValue(id, out var n) ? n : id;

        public Dictionary<string, string> Namen;
        string Tat =>
            Was == Ausgang.Haenger ? T.X("fror das Spiel", "the game froze")
            : Was == Ausgang.Beendet ? T.X("ging das Spiel", "the game closed by itself")
            : T.X("stürzte das Spiel", "the game crashed");
        string TatEnde =>
            Was == Ausgang.Haenger ? T.X(" ein", "")
            : Was == Ausgang.Beendet ? T.X(" von selbst zu", "")
            : T.X(" ab", "");

        static string Mal(int n) => T.X(n == 1 ? "einmal" : n + "-mal", n == 1 ? "once" : n + " times");

        static string Von(int a, int b) =>
            a == b
                ? T.X(
                    b == 1 ? "beim Probestart"
                        : b == 2 ? "bei beiden Probestarts"
                        : "bei allen " + b + " Probestarts",
                    b == 1 ? "in the test start"
                        : b == 2 ? "in both test starts"
                        : "in all " + b + " test starts"
                )
                : T.X("bei " + a + " von " + b + " Probestarts", "in " + a + " of " + b + " test starts");

        public string Titel =>
            Art == FundArt.Schuldig ? T.X("„" + Name(Mods[0]) + "“ ist schuld.", "“" + Name(Mods[0]) + "” is the culprit.")
            : Art == FundArt.Paar
                ? T.X(
                    "„" + Name(Mods[0]) + "“ und „" + Name(Mods[1]) + "“ vertragen sich nicht.",
                    "“" + Name(Mods[0]) + "” and “" + Name(Mods[1]) + "” do not get along."
                )
            : Art == FundArt.ModFehler
                ? (
                    Mods.Count == 1
                        ? T.X("„" + Name(Mods[0]) + "“ funktioniert nicht richtig.", "“" + Name(Mods[0]) + "” does not work properly.")
                        : T.X(Mods.Count + " Mods funktionieren nicht richtig.", Mods.Count + " mods do not work properly.")
                )
            : Art == FundArt.AuchOhneMods ? T.X("Es liegt nicht an den Mods.", "It is not the mods.")
            : Art == FundArt.Spielstand ? T.X("Es liegt am Spielstand, nicht an den Mods.", "It is the save, not the mods.")
            : Art == FundArt.KeinFund ? T.X("Ich habe keinen Schuldigen gefunden.", "I did not find a culprit.")
            : Art == FundArt.Abgebrochen ? T.X("Suche abgebrochen.", "Search stopped.")
            : T.X("Die Suche ging hier nicht.", "The search did not work here.");
        public string Satz
        {
            get
            {
                if (Art == FundArt.Schuldig)
                    return T.X(
                        "Mit ihm " + Tat + " " + Von(MitSchlecht, Mit) + TatEnde + ". " + OhneSatz,
                        "With it, " + Tat + " " + Von(MitSchlecht, Mit) + ". " + OhneSatz
                    );
                if (Art == FundArt.Paar)
                    return T.X(
                            "Zusammen "
                                + Tat
                                + " "
                                + Von(MitSchlecht, Mit)
                                + TatEnde
                                + ". Fehlt einer von beiden, passiert das nicht. Einer muss also aus.",
                            "Together, "
                                + Tat
                                + " "
                                + Von(MitSchlecht, Mit)
                                + ". Without one of them it does not happen. So one has to be off."
                        ) + (OhneAuchSchlecht ? " " + OhneSatz : "");
                if (Art == FundArt.ModFehler)
                    return T.X(
                            "Das Spiel selbst lief " + Mal(MitGutZahl) + " ohne Absturz. ",
                            "The game itself ran " + Mal(MitGutZahl) + " without a crash. "
                        ) + string.Join(" ", Fehler.Where(f => Mods.Contains(f.Id)).Take(3).Select(f => f.Satz(Name(f.Id))));
                if (Art == FundArt.AuchOhneMods)
                    return T.X(
                        "Auch ganz ohne Mods " + Tat + " " + Von(MitSchlecht, Mit) + TatEnde + ".",
                        "Even without any mods, " + Tat + " " + Von(MitSchlecht, Mit) + "."
                    );
                if (Art == FundArt.Spielstand)
                    return T.X(
                        "Mit „" + StandName + "“ " + Tat + " auch ganz ohne Mods" + TatEnde + ". Ohne Spielstand startet es ordentlich.",
                        "With “" + StandName + "”, " + Tat + " even without any mods. Without a save it starts fine."
                    );
                if (Art == FundArt.KeinFund)
                    return Grund
                        ?? T.X(
                            "Mit allen Mods lief das Spiel " + Mal(MitGutZahl) + " ohne Absturz, zusammen " + Zeit(Spielzeit) + ".",
                            "With all mods the game ran " + Mal(MitGutZahl) + " without a crash, " + Zeit(Spielzeit) + " in total."
                        );
                return Grund
                    ?? (
                        Art == FundArt.Abgebrochen
                            ? T.X("An deinem Spiel wurde nichts verändert.", "Nothing was changed in your game.")
                            : ""
                    );
            }
        }
        string OhneSatz =>
            OhneAuchSchlecht
                ? T.X("Ohne ihn gab es aber noch einen zweiten Fehler.", "But without it there was still a second problem.")
                : T.X("Ohne ihn lief es " + Mal(OhneGut) + " gut.", "Without it, it ran fine " + Mal(OhneGut) + ".");
        public int MitGutZahl => Mit - MitSchlecht;
        public string StandName => Stand == null ? "" : new StandInfo { Datei = Stand }.Titel;

        static string Zeit(double s) =>
            s < 90
                ? T.X((int)s + " Sekunden", (int)s + " seconds")
                : T.X((int)Math.Round(s / 60) + " Minuten", (int)Math.Round(s / 60) + " minutes");

        public string Rat =>
            Art == FundArt.KeinFund
                ? T.X(
                    "Passiert es erst nach einer Weile oder an einer bestimmten Stelle? Dann speichere kurz davor, beende das Spiel und such noch einmal mit diesem Stand.",
                    "Does it only happen after a while or at a certain spot? Then save shortly before it, quit the game and search again with that save."
                )
            : Art == FundArt.AuchOhneMods
                ? T.X(
                    "Die Mods kannst du also anlassen. Die Fehler-Sprechstunde liest dein Protokoll und nennt den nächsten Schritt.",
                    "So you can leave the mods on. The error check reads your log and tells you the next step."
                )
            : Art == FundArt.Spielstand
                ? T.X(
                    "Hol unter Hilfe bei „Spielstand zurückholen“ eine ältere Sicherung davon zurück.",
                    "Restore an older backup of it under Help, “Restore a save”."
                )
            : Art == FundArt.Schuldig || Art == FundArt.Paar
                ? T.X(
                    "Schau, ob es eine neuere Fassung gibt, und sag dem Autor Bescheid.",
                    "Check for a newer version and tell the author."
                )
            : Art == FundArt.ModFehler
                ? Mods.Count == 1
                        ? T.X(
                            "Dein Spiel läuft auch mit ihm. Du verlierst nichts, wenn du ihn ausschaltest.",
                            "Your game runs with it too. You lose nothing by switching it off."
                        )
                    : T.X(
                        "Dein Spiel läuft auch mit ihnen. Du verlierst nichts, wenn du sie ausschaltest.",
                        "Your game runs with them too. You lose nothing by switching them off."
                    )
            : "";
    }

    public sealed class Suchstand
    {
        public string Text;
        public int Starts,
            Laufend,
            Verdaechtig,
            Gesamt;
        public Dictionary<string, double> Verdacht = new Dictionary<string, double>();
        public TimeSpan Zeit;
        public double Anteil;
    }

    public sealed class Suchwunsch
    {
        public string Stand;
        public bool Gruendlich;
        public int Gleichzeitig;
        public string Instanz = "rettung";
        public ICollection<string> Verdaechtig = new string[0];
        public ICollection<string> An;
        public Action<string> Mitschrift;
    }

    public sealed class Schuldsuche
    {
        const int HoechstensStarts = 56;
        readonly string spiel;
        readonly Suchwunsch w;
        readonly IProgress<Suchstand> anzeige;
        readonly CancellationToken ab;
        readonly Stopwatch uhr = Stopwatch.StartNew();
        readonly List<Probekopie> frei = new List<Probekopie>();
        readonly List<Probekopie> kopien = new List<Probekopie>();
        readonly List<Lauf> laufend = new List<Lauf>();
        readonly List<Lauf> alle = new List<Lauf>();
        List<ModInfo> da;
        List<string> ids;
        int[][] braucht;
        string stand;
        double sekunden = 8,
            gStart = 90,
            gLaden = 90;
        int plaetze,
            technisch;
        string text = "";
        Verdacht v;
        List<int> rest;
        double anteil;
        Startbericht schlechtester;

        sealed class Lauf
        {
            public HashSet<string> Mods;
            public Startauftrag Auftrag;
            public Task<Startbericht> Aufgabe;
            public CancellationTokenSource Halt;
            public Probekopie Kopie;
            public Startbericht Bericht;
        }

        Schuldsuche(string spiel, Suchwunsch w, IProgress<Suchstand> p, CancellationToken ab)
        {
            this.spiel = spiel;
            this.w = w;
            anzeige = p;
            this.ab = ab;
        }

        public static Fund Suchen(
            string spiel,
            Suchwunsch w = null,
            IProgress<Suchstand> fortschritt = null,
            CancellationToken ab = default
        )
        {
            var s = new Schuldsuche(Dateien.Normal(spiel), w ?? new Suchwunsch(), fortschritt, ab);
            Fund f;
            using (Probeschloss.Nehmen(s.spiel))
                try
                {
                    f = s.Los();
                }
                catch (OperationCanceledException)
                {
                    f = new Fund { Art = FundArt.Abgebrochen };
                }
                finally
                {
                    s.Schluss();
                }
            f.Namen = s.da?.ToDictionary(m => m.Id, m => m.Anzeigename);
            for (var x = f; x != null; x = x.Weiterer)
                x.Namen = f.Namen;
            f.Dauer = s.uhr.Elapsed;
            f.Starts = s.alle.Count;
            f.Stand = s.stand;
            if (f.Fehler.Count == 0)
                f.Fehler = s.alle.Where(l => l.Bericht != null)
                    .Select(l => l.Bericht.Fehler)
                    .OrderByDescending(x => x.Count)
                    .FirstOrDefault()
                    ?? f.Fehler;
            if (f.Art != FundArt.Abgebrochen)
                f.Protokolle = Probelauf.Ablegen(s.schlechtester ?? s.alle.LastOrDefault(l => l.Bericht != null)?.Bericht);
            return f;
        }

        Fund Los()
        {
            var info = Spiel.Info(spiel);
            if (!info.ModsMoeglich)
                throw new HinweisFehler(
                    T.X(
                        "Gerade laufen keine Mods, also gibt es auch keinen Schuldigen. Dafür braucht es Sacred Gear.",
                        "No mods are running, so there is no culprit either. Mods need Sacred Gear."
                    )
                );
            Spiel.MussAusSein(spiel);
            Probekopie.AllesWeg(spiel);
            var installiert = ModListe.VomSpiel(spiel);
            da = installiert.Where(m => !m.Kaputt).ToList();
            var an = new HashSet<string>(w.An ?? GearZustand.Lesen(spiel).Angeschaltet(da));
            an.IntersectWith(da.Select(m => m.Id));
            bool weg = true;
            while (weg)
            {
                weg = false;
                foreach (var m in da.Where(m => an.Contains(m.Id) && !m.Braucht.All(an.Contains)).ToList())
                {
                    an.Remove(m.Id);
                    weg = true;
                }
            }
            ids = da.Where(m => an.Contains(m.Id)).Select(m => m.Id).ToList();
            if (ids.Count == 0)
                return new Fund
                {
                    Art = FundArt.GehtNicht,
                    Grund = T.X(
                        "Es ist kein Mod eingeschaltet. Also kann auch keiner schuld sein.",
                        "No mod is switched on, so none can be the culprit."
                    ),
                };
            var nach = ids.Select((id, i) => new { id, i }).ToDictionary(x => x.id, x => x.i);
            braucht = ids.Select(id => da.First(m => m.Id == id).Braucht.Select(b => nach[b]).ToArray()).ToArray();
            rest = Enumerable.Range(0, ids.Count).ToList();
            stand = w.Stand ?? Spielstaende.Neuester(spiel);
            plaetze =
                w.Gleichzeitig > 0 ? Math.Min(2, w.Gleichzeitig)
                : Environment.ProcessorCount >= 4 && FreierSpeicher() > 5000 ? 2
                : 1;
            if (w.Gruendlich)
                sekunden = 25;

            Sagen(
                T.X(
                    "Ich starte das Spiel einmal ohne Mods und einmal mit allen.",
                    "I start the game once without mods and once with all of them."
                ),
                0.03
            );
            var leer = new HashSet<string>();
            var voll = new HashSet<string>(ids);
            Treiben(Reihe(leer, voll), null);
            var ohne = Berichte(leer);
            var mit = Berichte(voll);
            if (ohne[0].Ausgang == Ausgang.KeinStart)
                return ohne[0].Code == 4
                    ? OhneStand(leer)
                    : new Fund
                    {
                        Art = FundArt.GehtNicht,
                        Grund = T.X(
                            "Der unsichtbare Probestart klappt auf diesem PC nicht. Vielleicht hilft eine neuere Fassung von SacredBild und Sacred Gear.",
                            "The invisible test start does not work on this PC. A newer version of SacredBild and Sacred Gear may help."
                        ),
                    };
            bool standBrauchtMods = ohne[0].Schlecht && mit.Count > 0 && mit[0].Ausgang == Ausgang.Gut;
            if (ohne[0].Schlecht && !standBrauchtMods)
                return AuchOhne(leer);

            for (int runde = 1; runde <= (w.Gruendlich ? 4 : 2) && !Berichte(voll).Any(b => b.Schlecht); runde++)
            {
                if (runde == 1 && Berichte(voll).SelectMany(b => b.Fehler).Any(f => f.Schwer) && !w.Gruendlich)
                    sekunden = 8;
                else
                    sekunden = Math.Min(150, sekunden * 3);
                Sagen(
                    T.X(
                        "Bis jetzt lief alles. Ich probiere es noch einmal und schaue länger zu.",
                        "So far everything ran. I try again and watch for longer."
                    ),
                    0.1 + 0.2 * runde
                );
                Treiben(Reihe(voll, voll), b => b.Schlecht);
            }
            if (!Berichte(voll).Any(b => b.Schlecht))
            {
                var f = NurFehler(voll);
                if (standBrauchtMods && f.Art == FundArt.KeinFund)
                    f.Grund = T.X(
                        "Mit allen Mods läuft das Spiel. Ohne Mods lässt sich dieser Spielstand aber nicht laden, er braucht also einen von ihnen. Schalte nichts auf Verdacht aus.",
                        "The game runs with all mods. But without mods this save cannot be loaded, so it needs one of them. Do not switch anything off on suspicion."
                    );
                return f;
            }

            Fund erster = null,
                letzter = null;
            for (int n = 0; n < 4; n++)
            {
                var f = Eingrenzen();
                if (f == null)
                    break;
                if (erster == null)
                    erster = f;
                else
                    letzter.Weiterer = f;
                letzter = f;
                if (!f.OhneAuchSchlecht)
                    break;
                var fort = Ohne(f.Vorschlag);
                rest = rest.Where(i => fort.Contains(ids[i])).ToList();
                if (rest.Count == 0)
                    break;
            }
            if (erster != null)
                return erster;
            var top = v.JeMod()
                .Select((g, i) => new { g, i })
                .OrderByDescending(x => x.g)
                .Take(3)
                .Where(x => x.g > 0.1)
                .Select(x => "„" + da.First(m => m.Id == ids[rest[x.i]]).Anzeigename + "“")
                .ToList();
            var gz = Berichte(voll);
            schlechtester = alle.Where(l => l.Bericht?.Schlecht == true).Select(l => l.Bericht).First();
            return new Fund
            {
                Art = FundArt.KeinFund,
                Mit = gz.Count,
                MitSchlecht = gz.Count(b => b.Schlecht),
                Was = schlechtester.Ausgang,
                Stelle = schlechtester.Stelle,
                Grund =
                    T.X("Der Fehler kommt zu selten, um sicher zu sein.", "The problem is too rare to be sure.")
                    + (top.Count == 0 ? "" : T.X(" Am verdächtigsten sind ", " The main suspects are ") + string.Join(", ", top) + "."),
            };
        }

        Fund Eingrenzen()
        {
            int n = rest.Count;
            var ort = rest.Select((i, k) => new { i, k }).ToDictionary(x => x.i, x => x.k);
            var auffaellig = new HashSet<string>(Berichte(new HashSet<string>(ids)).SelectMany(b => b.Fehler).Select(f => f.Id));
            var neuV = new Verdacht(
                n,
                rest.Select(i => braucht[i].Select(b => ort[b]).ToArray()).ToArray(),
                rest.Select(i => (w.Verdaechtig.Contains(ids[i]) ? 6.0 : 1) * (auffaellig.Contains(ids[i]) ? 3 : 1)).ToArray()
            );
            v = neuV;
            bool[] Satz(HashSet<string> m) => rest.Select(i => m.Contains(ids[i])).ToArray();
            HashSet<string> Menge(bool[] s) => new HashSet<string>(rest.Where((i, k) => s[k]).Select(i => ids[i]));
            var hier = Menge(Enumerable.Repeat(true, n).ToArray());
            foreach (var l in alle.Where(l => l.Bericht != null && Zaehlt(l.Bericht)))
                if (!l.Bericht.Schlecht || l.Mods.IsSubsetOf(hier))
                    v.Merken(Satz(l.Mods), l.Bericht.Schlecht);
            Sagen(T.X("Der Fehler ist da. Jetzt grenze ich ein.", "The problem shows. Now I narrow it down."), 0.2);
            int anfang = alle.Count;
            Fund fund = null;
            bool Fertig(out HashSet<string> naechste, List<HashSet<string>> unterwegs)
            {
                naechste = null;
                var b = v.Bester();
                int unter = v.JeMod().Count(g => g > 0.004);
                if (b.Zahl == 0 || b.Sicher < 0.97)
                {
                    if (b.Zahl > 0)
                        Sagen(
                            unter > 12 ? T.X("Ich probiere die Mods in Gruppen aus.", "I try the mods in groups.")
                                : unter > 3 ? T.X("Nur noch wenige Mods kommen infrage.", "Only a few mods are left.")
                                : T.X("Fast geschafft.", "Almost there."),
                            0.2 + 0.55 * (1 - Math.Log(Math.Max(1, unter)) / Math.Log(Math.Max(2, n)))
                        );
                    if (alle.Count >= HoechstensStarts || uhr.Elapsed.TotalMinutes > (w.Gruendlich ? 40 : 20))
                        return true;
                    naechste = Menge(v.Naechster(unterwegs.Select(Satz).ToList()));
                    return false;
                }
                var tat = (b.Zahl == 1 ? new[] { b.A } : new[] { b.A, b.B }).Select(k => ids[rest[k]]).ToList();
                if (tat.Count == 2)
                    tat = tat.OrderByDescending(id => Ohne(id).Count)
                        .ThenBy(id => w.Verdaechtig.Contains(id) ? 1 : 0)
                        .Reverse()
                        .OrderBy(id => Ohne(id).Count)
                        .ToList();
                var nur = Menge(v.Mit(tat.Select(id => ort[ids.IndexOf(id)])));
                var ohne = Ohne(tat.Last());
                ohne.IntersectWith(hier);
                int brauche = Math.Max(2, Math.Min(6, (int)Math.Ceiling(Math.Log(0.05) / Math.Log(1 - Math.Min(0.99, b.Haeufig)))));
                var o = Berichte(ohne);
                int gut = o.Count(x => x.Ausgang == Ausgang.Gut);
                bool schlecht = o.Any(x => x.Schlecht),
                    allein = v.AlleinSchlecht(Satz(nur));
                Sagen(
                    tat.Count == 1
                        ? T.X("Fast sicher: ", "Almost sure: ")
                            + "„"
                            + Anzeige(tat[0])
                            + T.X("“. Ich prüfe, ob es ohne ihn läuft.", "”. I check whether it runs without it.")
                        : T.X(
                            "Fast sicher: Zwei Mods vertragen sich nicht. Ich prüfe das noch einmal.",
                            "Almost sure: two mods do not get along. I check once more."
                        ),
                    0.85
                );
                if (allein && (gut >= brauche || schlecht) || alle.Count >= HoechstensStarts + 8)
                {
                    if (allein)
                        fund = Bauen(tat, b, ohne, schlecht);
                    return true;
                }
                if (!allein && !unterwegs.Any(u => u.SetEquals(nur)))
                    naechste = nur;
                else if (!schlecht && gut + unterwegs.Count(u => u.SetEquals(ohne)) < brauche && ohne.Count > 0)
                    naechste = ohne;
                else if (ohne.Count == 0)
                {
                    fund = allein ? Bauen(tat, b, ohne, false) : null;
                    return allein;
                }
                return false;
            }

            bool Zweites(Lauf l)
            {
                if (!l.Bericht.Schlecht)
                    return false;
                var b = v.Bester();
                if (b.Zahl == 0 || b.Sicher < 0.9)
                    return false;
                var tat = b.Zahl == 1 ? new[] { b.A } : new[] { b.A, b.B };
                return v.AlleinSchlecht(v.Mit(tat)) && !tat.All(k => l.Mods.Contains(ids[rest[k]]));
            }
            bool ende = false;
            while (!ende)
            {
                ab.ThrowIfCancellationRequested();
                while (laufend.Count < plaetze)
                {
                    ende = Fertig(out var s, laufend.Select(l => l.Mods).ToList());
                    if (ende || s == null)
                        break;
                    Starten(s);
                }
                if (ende)
                {
                    Anhalten();
                    break;
                }
                if (laufend.Count == 0)
                    break;
                foreach (var l in Warten())
                    if (Zaehlt(l.Bericht) && !Zweites(l))
                        v.Merken(Satz(l.Mods), l.Bericht.Schlecht);
                if (technisch > 4)
                    throw new HinweisFehler(
                        T.X(
                            "Mehrere Probestarts sind fehlgeschlagen. Bitte versuch es später noch einmal.",
                            "Several test starts failed. Please try again later."
                        )
                    );
            }
            return fund;
        }

        string Anzeige(string id) => da.First(m => m.Id == id).Anzeigename;

        HashSet<string> Ohne(string id)
        {
            var s = new HashSet<string>(ids);
            s.ExceptWith(ModListe.Abhaengige(id, da, s).Select(m => m.Id));
            s.Remove(id);
            return s;
        }

        Fund Bauen(List<string> tat, Verdacht.Tipp b, HashSet<string> ohne, bool schlecht)
        {
            var z = alle.Where(l => l.Bericht != null && Zaehlt(l.Bericht)).ToList();
            var mit = z.Where(l => tat.All(l.Mods.Contains)).ToList();
            var andere = z.Where(l => !tat.All(l.Mods.Contains) && l.Mods.Count > 0).ToList();
            var s = mit.Where(l => l.Bericht.Schlecht).OrderBy(l => l.Mods.Count).First().Bericht;
            schlechtester = s;
            return new Fund
            {
                Art = tat.Count == 1 ? FundArt.Schuldig : FundArt.Paar,
                Mods = tat,
                Sicher = b.Sicher,
                Haeufig = b.Haeufig,
                Mit = mit.Count,
                MitSchlecht = mit.Count(l => l.Bericht.Schlecht),
                Ohne = andere.Count,
                OhneGut = andere.Count(l => !l.Bericht.Schlecht),
                Was = s.Ausgang,
                Stelle = s.Stelle,
                OhneAuchSchlecht = schlecht,
            };
        }

        Fund AuchOhne(HashSet<string> leer)
        {
            Sagen(
                T.X(
                    "Das Spiel stürzt auch ohne Mods ab. Ich sehe noch einmal nach.",
                    "The game crashes even without mods. I check once more."
                ),
                0.5
            );
            Treiben(Reihe(leer, leer), null);
            var o = Berichte(leer);
            schlechtester = o.First(b => b.Schlecht);
            var f = new Fund
            {
                Art = FundArt.AuchOhneMods,
                Mit = o.Count,
                MitSchlecht = o.Count(b => b.Schlecht),
                Was = schlechtester.Ausgang,
                Stelle = schlechtester.Stelle,
            };
            if (stand == null || o.All(b => b.Stufe == ""))
                return f;
            var merk = stand;
            stand = null;
            int n = alle.Count;
            Treiben(Reihe(leer), null);
            stand = merk;
            if (alle.Count > n && alle[n].Bericht.Ausgang == Ausgang.Gut && f.MitSchlecht == f.Mit)
                f.Art = FundArt.Spielstand;
            return f;
        }

        Fund OhneStand(HashSet<string> leer)
        {
            return new Fund
            {
                Art = FundArt.GehtNicht,
                Grund =
                    T.X("Der Spielstand „", "The save “")
                    + new StandInfo { Datei = stand }.Titel
                    + T.X(
                        "“ lässt sich nicht laden. Such dir auf der Seite Spielstände eine Sicherung davon aus.",
                        "” cannot be loaded. Pick a backup of it on the Saves page."
                    ),
            };
        }

        Fund NurFehler(HashSet<string> voll)
        {
            var o = Berichte(voll);
            var f = o.OrderByDescending(b => b.Fehler.Count(x => x.Schwer)).First().Fehler;
            var schwer = f.Where(x => x.Schwer).ToList();
            schlechtester = o.OrderByDescending(b => b.Fehler.Count).First();
            var r = new Fund
            {
                Art = schwer.Count > 0 ? FundArt.ModFehler : FundArt.KeinFund,
                Mods = schwer.Select(x => x.Id).ToList(),
                Fehler = f,
                Mit = o.Count,
                MitSchlecht = 0,
                Spielzeit = o.Sum(b => b.ImSpiel),
                Sicher = 1,
            };
            return r;
        }

        static bool Zaehlt(Startbericht b) => b.Ausgang == Ausgang.Gut || b.Schlecht;

        List<Startbericht> Berichte(HashSet<string> m) =>
            alle.Where(l => l.Bericht != null && l.Mods.SetEquals(m) && l.Bericht.Ausgang != Ausgang.Abgebrochen)
                .Select(l => l.Bericht)
                .ToList();

        static Queue<HashSet<string>> Reihe(params HashSet<string>[] s) => new Queue<HashSet<string>>(s);

        void Treiben(Queue<HashSet<string>> reihe, Func<Startbericht, bool> genug)
        {
            while (true)
            {
                ab.ThrowIfCancellationRequested();
                while (laufend.Count < plaetze && reihe.Count > 0)
                    Starten(reihe.Dequeue());
                if (laufend.Count == 0)
                    return;
                if (Warten().Any(l => genug != null && genug(l.Bericht)))
                {
                    Anhalten();
                    return;
                }
            }
        }

        void Starten(HashSet<string> mods)
        {
            Probekopie k;
            if (frei.Count > 0)
            {
                k = frei[0];
                frei.RemoveAt(0);
            }
            else
            {
                k = Probekopie.Anlegen(spiel, kopien.Count + 1);
                kopien.Add(k);
                if (k.OhneVerknuepfung)
                    plaetze = 1;
            }
            var l = new Lauf
            {
                Mods = mods,
                Kopie = k,
                Halt = CancellationTokenSource.CreateLinkedTokenSource(ab),
                Auftrag = new Startauftrag
                {
                    Mods = mods,
                    Da = da,
                    Stand = stand,
                    Sekunden = sekunden,
                    Instanz = w.Instanz,
                    GrenzeStart = gStart,
                    GrenzeLaden = gLaden,
                },
            };
            l.Aufgabe = Task.Run(() => Probestart.Laufen(k, l.Auftrag, l.Halt.Token));
            laufend.Add(l);
            alle.Add(l);
            Zeigen();
        }

        List<Lauf> Warten()
        {
            try
            {
                while (Task.WaitAny(laufend.Select(l => (Task)l.Aufgabe).ToArray(), 1000) < 0)
                    Zeigen();
            }
            catch (AggregateException) { }
            var f = laufend.Where(l => l.Aufgabe.IsCompleted).ToList();
            foreach (var l in f)
            {
                laufend.Remove(l);
                frei.Add(l.Kopie);
                if (l.Aufgabe.IsFaulted)
                {
                    var e = l.Aufgabe.Exception.InnerException;
                    l.Bericht = new Startbericht { Ausgang = Ausgang.KeinStart };
                    if (e is HinweisFehler)
                        throw e;
                    technisch++;
                    w.Mitschrift?.Invoke("Fehler: " + e.Message);
                    if (alle.Count < 3)
                        throw new HinweisFehler(e.Message, e);
                    continue;
                }
                var b = l.Bericht = l.Aufgabe.Result;
                ab.ThrowIfCancellationRequested();
                if (b.Ausgang == Ausgang.KeinStart)
                    technisch++;
                if (b.Ausgang == Ausgang.Gut && l.Mods.Count == 0)
                {
                    gStart = Math.Max(20, Math.Min(90, 6 * b.BisMenue));
                    if (b.BisWelt > 0)
                        gLaden = Math.Max(20, Math.Min(90, 6 * (b.BisWelt - b.BisMenue)));
                    foreach (var x in laufend)
                    {
                        x.Auftrag.GrenzeStart = gStart;
                        x.Auftrag.GrenzeLaden = gLaden;
                    }
                }

                if (b.Schlecht)
                {
                    var noetig = b.Stufe == "welt" ? Math.Max(5, Math.Min(150, b.ImSpiel * 1.6 + 3)) : 3;
                    if (!alle.Any(x => x != l && x.Bericht != null && x.Bericht.Schlecht))
                        sekunden = noetig;
                    else
                        sekunden = Math.Max(sekunden, noetig);
                }
                w.Mitschrift?.Invoke(
                    string.Format(
                        "{0,3}. {1,-20} {2,2} Mods  {3,5:0.0} s  im Spiel {4,4:0.0} s  {5}",
                        alle.IndexOf(l) + 1,
                        b.Was
                            + (
                                b.Stelle == null
                                    ? b.Ausgang == Ausgang.Gut
                                        ? ""
                                        : " " + b.Code.ToString("x")
                                    : " " + b.Stelle
                            ),
                        l.Mods.Count,
                        b.Dauer,
                        b.ImSpiel,
                        (l.Mods.Count <= 4 ? string.Join(",", l.Mods) : "")
                            + (b.Neustarts > 0 ? " (Windows brauchte " + (b.Neustarts + 1) + " Anläufe)" : "")
                    )
                );
            }
            Zeigen();
            return f;
        }

        void Anhalten()
        {
            foreach (var l in laufend)
                l.Halt.Cancel();
            foreach (var l in laufend)
            {
                try
                {
                    l.Aufgabe.Wait(20000);
                    l.Bericht = null;
                }
                catch (AggregateException) { }
                frei.Add(l.Kopie);
            }
            alle.RemoveAll(laufend.Contains);
            laufend.Clear();
        }

        void Schluss()
        {
            Anhalten();
            foreach (var k in kopien)
                k.Weg();
            Probekopie.AllesWeg(spiel);
        }

        void Sagen(string t, double a)
        {
            text = t;
            anteil = Math.Max(anteil, a);
            Zeigen();
        }

        void Zeigen()
        {
            if (anzeige == null)
                return;
            var s = new Suchstand
            {
                Text = text,
                Starts = alle.Count,
                Laufend = laufend.Count,
                Gesamt = ids?.Count ?? 0,
                Verdaechtig = ids?.Count ?? 0,
                Zeit = uhr.Elapsed,
                Anteil = anteil,
            };
            if (ids != null)
                foreach (var i in ids)
                    s.Verdacht[i] = 1.0 / ids.Count;
            if (v != null)
            {
                foreach (var i in ids)
                    s.Verdacht[i] = 0;
                var g = v.JeMod();
                for (int k = 0; k < g.Length && k < rest.Count; k++)
                    s.Verdacht[ids[rest[k]]] = g[k];
                s.Verdaechtig = g.Count(x => x > 0.004);
            }
            anzeige.Report(s);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Mem
        {
            public uint L,
                Last;
            public ulong Ganz,
                Frei,
                A,
                B,
                C,
                D,
                E;
        }

        [DllImport("kernel32.dll")]
        static extern bool GlobalMemoryStatusEx(ref Mem m);

        static long FreierSpeicher()
        {
            var m = new Mem { L = (uint)Marshal.SizeOf(typeof(Mem)) };
            return GlobalMemoryStatusEx(ref m) ? (long)(m.Frei >> 20) : 0;
        }
    }

    public sealed class SchuldsucheBefehl : IBefehl
    {
        public string Name => "schuldsuche";
        public string Hilfe =>
            T.X(
                "findet den Mod, der das Spiel stört [--spiel ORDNER] [--stand GAME03.PAK] [--gruendlich] [--mods a,b|alle] [--gleichzeitig 1|2]",
                "finds the mod that breaks the game [--spiel FOLDER] [--stand GAME03.PAK] [--gruendlich] [--mods a,b|alle] [--gleichzeitig 1|2]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var o = Zeile.Spielordner(a);
            var m = Zeile.Nach(a, "--mods");
            string zuletzt = null;
            var f = Schuldsuche.Suchen(
                o,
                new Suchwunsch
                {
                    Stand = Zeile.Nach(a, "--stand"),
                    Gruendlich = a.Contains("--gruendlich"),
                    Gleichzeitig = (int)Zeile.Zahl(a, "--gleichzeitig", 0),
                    Instanz = Zeile.Nach(a, "--name") ?? "rettung",
                    An =
                        m == null ? null
                        : m == "alle" ? ModListe.VomSpiel(o).Where(x => !x.Kaputt).Select(x => x.Id).ToList()
                        : Zeile.Liste(a, "--mods"),
                    Verdaechtig = Zeile.Liste(a, "--verdacht"),
                    Mitschrift = t =>
                    {
                        lock (aus)
                            aus.WriteLine(t);
                    },
                },
                new Direkt(s =>
                {
                    if (s.Text != zuletzt)
                    {
                        zuletzt = s.Text;
                        lock (aus)
                            aus.WriteLine("     " + s.Text);
                    }
                }),
                Zeile.Abbruch().Token
            );
            for (var x = f; x != null; x = x.Weiterer)
            {
                aus.WriteLine();
                aus.WriteLine(x.Titel);
                aus.WriteLine(x.Satz);
                if (x.Rat != "")
                    aus.WriteLine(x.Rat);
                aus.WriteLine(
                    "[{0}: {1}; {2}; sicher {3:0.000}, Häufigkeit {4:0.00}]",
                    x.Art,
                    string.Join(" + ", x.Mods),
                    x.Was,
                    x.Sicher,
                    x.Haeufig
                );
            }
            foreach (var e in f.Fehler.Take(6))
                aus.WriteLine("  " + e.Satz(e.Id) + " " + Protokoll.Kurz(e.Roh));
            aus.WriteLine(
                f.Starts
                    + T.X(" Starts in ", " starts in ")
                    + (int)f.Dauer.TotalSeconds
                    + " s"
                    + (f.Protokolle == null ? "" : ", " + f.Protokolle)
            );
            return f.Art == FundArt.Schuldig || f.Art == FundArt.Paar || f.Art == FundArt.ModFehler ? 0
                : f.Art == FundArt.KeinFund ? 3
                : 1;
        }

        sealed class Direkt : IProgress<Suchstand>
        {
            readonly Action<Suchstand> t;

            public Direkt(Action<Suchstand> t)
            {
                this.t = t;
            }

            public void Report(Suchstand s) => t(s);
        }
    }
}
