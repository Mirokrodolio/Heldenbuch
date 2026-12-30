using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Installer
{
    public sealed class Posten
    {
        public Eintrag Eintrag;
        public Angebot Angebot;

        public string Vorher;

        public string Weil;

        public bool An = true;

        public bool ProgrammeErlaubt;

        public bool DarfUeberdecken;

        public bool FremdesErlaubt;
        public string Id => Eintrag.Id;
        public string Name => Eintrag.Name;
        public string Version => Angebot.Version;
    }

    public sealed class Plan
    {
        public List<Posten> Posten = new List<Posten>();
        public List<string> GehtNicht = new List<string>();
        public List<Eintrag> Empfohlen = new List<Eintrag>();

        public List<KeyValuePair<Posten, ModInfo>> Streit = new List<KeyValuePair<Posten, ModInfo>>();

        public List<Deckung> Ueberdeckt = new List<Deckung>();

        public HashSet<string> Ausschalten = new HashSet<string>();
        public IEnumerable<Posten> Dazu => Posten.Where(p => p.Weil != null);
    }

    public sealed class Deckung
    {
        public string Id,
            Datei,
            Wem,
            WemId;
        public bool Fest;
    }

    public sealed class Ergebnis
    {
        public List<string> Hinweise = new List<string>();
        public string Erholt,
            Version;
        public int Teile;
    }

    public sealed class EinbauEreignis
    {
        public string Spiel,
            Art;
        public List<string> Ordner = new List<string>();
        public List<string> WarDeutsch = new List<string>();
    }

    public static class Einbau
    {
        public static event Action<EinbauEreignis> Fertig;

        public static Func<string, Angebot, List<PaketDatei>> DateienBestimmen;
        static readonly ConcurrentDictionary<string, DateTime> startet = new ConcurrentDictionary<string, DateTime>();

        public static string VorDemStart(string spiel)
        {
            startet[Ablage.Kennung(spiel)] = DateTime.UtcNow.AddSeconds(60);
            using (Vorgang.Allein(spiel, 30000))
                return Vorgang.Erholen(spiel);
        }

        static bool Startet(string spiel) => startet.TryGetValue(Ablage.Kennung(spiel), out var t) && t > DateTime.UtcNow;

        public static string Erholen(string spiel)
        {
            if (!Vorgang.Reste(spiel) || Spiel.Laeuft(spiel))
                return null;
            using (Vorgang.Allein(spiel, 5000))
                return Vorgang.Erholen(spiel);
        }

        public static Plan Planen(string spiel, Katalog k, IEnumerable<Eintrag> wunsch, string version = null)
        {
            var p = new Plan();
            var mods = ModListe.VomSpiel(spiel);
            var da = Bestand.Lesen(spiel).Alles(spiel, mods).GroupBy(s => s.Id).ToDictionary(g => g.Key, g => g.First());
            var sacra = SacraAncaria.ImSpiel(spiel);
            var bild = Spiel.Info(spiel).Bild;
            var weg = new HashSet<string>();
            void Dazu(Eintrag e, Angebot a, string weil)
            {
                var schon = p.Posten.FirstOrDefault(x => x.Id == e.Id);
                if (schon != null)
                {
                    if (weil == null)
                        schon.Weil = null;
                    return;
                }
                if (!weg.Add(e.Id))
                    return;
                da.TryGetValue(e.Id, out var s);
                if (e.Id.Equals("entfernt", StringComparison.OrdinalIgnoreCase))
                {
                    p.GehtNicht.Add(
                        T.X(
                            "Der Name „entfernt“ ist belegt: So heißen die Ordner, in denen ich entfernte Mods aufhebe. Diesen Mod baue ich nicht ein.",
                            "The name “entfernt” is taken: it is used for the folders in which I keep removed mods. I will not install this mod."
                        )
                    );
                    return;
                }
                if (
                    sacra.Eingebaut
                    && (
                        e.Id == Bestand.Bild
                        || a.Dateien != null
                            && a.Dateien.Any(d => Regex.IsMatch(d.Nach, @"\A(ddraw|version)\.dll\z", RegexOptions.IgnoreCase))
                    )
                )
                {
                    p.GehtNicht.Add(SacraAncaria.Sperre);
                    return;
                }
                if (a.Art == PaketArt.Unbekannt && DateienBestimmen == null || a.PaketUrl == null && e.Ordner == null && !Paketlager.Da(a))
                {
                    p.GehtNicht.Add(
                        e.Name
                            + T.X(
                                " lässt sich nicht von hier aus einbauen. Du bekommst es auf der Webseite.",
                                " cannot be installed from here. You get it on the website."
                            )
                    );
                    return;
                }
                foreach (var b in a.Braucht.Select(Bedarf.Von).Where(b => b != null))
                {
                    if (da.TryGetValue(b.Id, out var h) && b.Erfuellt(h.Version))
                        continue;
                    var o = k.Beste.FirstOrDefault(x => x.Id == b.Id);
                    if (o == null || !b.Erfuellt(o.Angebot.Version))
                        p.GehtNicht.Add(
                            o == null && h == null && !k.Alle.Any(x => x.Quelle.Eingabe != Quelle.Beilage)
                                ? e.Name
                                    + T.X(" braucht ", " needs ")
                                    + Bestand.Klarname(b.Id)
                                    + T.X(
                                        ". Dafür muss ich einmal die Liste der Mods laden, und gerade komme ich nicht ins Internet.",
                                        ". For that I have to load the list of mods once, and right now I have no internet connection."
                                    )
                                : e.Name
                                    + T.X(" braucht ", " needs ")
                                    + (o?.Name ?? Bestand.Klarname(b.Id))
                                    + (b.Mindestens != null ? T.X(" ab Version ", " version ") + b.Mindestens + T.X("", " or newer") : "")
                                    + (
                                        h != null
                                            ? T.X(". Bei dir ist ", ". You have ") + h.Version + "."
                                            : T.X(". Das bietet keine Quelle an.", ". No source offers it.")
                                    )
                        );
                    else
                        Dazu(o, o.Angebot, weil ?? e.Name);
                }
                if (e.Id == Bestand.Gear && bild == null && !sacra.Eingebaut && s == null)
                {
                    var o = k.Beste.FirstOrDefault(x => x.Id == Bestand.Bild);
                    if (o != null)
                        Dazu(o, o.Angebot, e.Name);
                }
                p.Posten.Add(
                    new Posten
                    {
                        Eintrag = e,
                        Angebot = a,
                        Vorher = s?.Version,
                        Weil = weil,
                    }
                );
            }
            foreach (var e in wunsch)
            {
                var a =
                    version == null || e.Angebot.Version == version
                        ? e.Angebot
                        : e.Angebot.Aeltere.FirstOrDefault(x => x.Version == version);
                if (a == null)
                    p.GehtNicht.Add(e.Name + T.X(": Diese Version gibt es nicht: ", ": There is no such version: ") + version);
                else
                    Dazu(e, a, null);
            }
            var plan = new HashSet<string>(p.Posten.Select(x => x.Id));
            foreach (var x in p.Posten.Where(x => x.Vorher == null))
            foreach (var b in x.Angebot.Empfohlen.Select(Bedarf.Von).Where(b => b != null))
                if (!da.ContainsKey(b.Id) && !plan.Contains(b.Id) && p.Empfohlen.All(y => y.Id != b.Id))
                {
                    var o = k.Beste.FirstOrDefault(y => y.Id == b.Id);
                    if (o != null && b.Erfuellt(o.Angebot.Version))
                        p.Empfohlen.Add(o);
                }
            HashSet<string> an;
            try
            {
                an = GearZustand.Lesen(spiel).Angeschaltet(mods);
            }
            catch (HinweisFehler)
            {
                an = new HashSet<string>();
            }
            foreach (var x in p.Posten.Where(x => x.Angebot.Art == PaketArt.GearMod))
            foreach (
                var m in mods.Where(m =>
                    m.Id != x.Id && an.Contains(m.Id) && (x.Angebot.Unvertraeglich.Contains(m.Id) || m.VertraegtNicht.Contains(x.Id))
                )
            )
                if (x.Vorher == null || !an.Contains(x.Id))
                    p.Streit.Add(new KeyValuePair<Posten, ModInfo>(x, m));
            foreach (var x in p.Posten)
            foreach (var y in p.Posten)
                if (x != y && x.Vorher == null && y.Vorher == null && x.Angebot.Unvertraeglich.Contains(y.Id))
                    p.GehtNicht.Add(
                        x.Name
                            + T.X(" und ", " and ")
                            + y.Name
                            + T.X(" vertragen sich nicht. Bau nur eines davon ein.", " do not go together. Install only one of them.")
                    );
            foreach (var x in p.Posten.Where(x => x.Angebot.Art != PaketArt.GearMod && x.Angebot.Dateien != null))
            {
                var g = x
                    .Angebot.Dateien.Select(d => Schutz.Grund(spiel, d.Nach, x.Eintrag.Quelle?.Fest != true))
                    .FirstOrDefault(y => y != null);
                if (g != null)
                    p.GehtNicht.Add(x.Name + ": " + g);
            }

            var wer = new Dictionary<string, Posten>(StringComparer.OrdinalIgnoreCase);
            foreach (var x in p.Posten.Where(x => x.Angebot.Art != PaketArt.GearMod && x.Angebot.Dateien != null))
            {
                da.TryGetValue(x.Id, out var hier);
                foreach (
                    var f in x
                        .Angebot.Dateien.Select(d => d.Nach)
                        .Concat(hier?.Gilt?.Dateien.Keys.ToList() ?? new List<string>())
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                )
                    if (!wer.TryGetValue(f, out var y))
                        wer[f] = x;
                    else if (y != x)
                    {
                        p.GehtNicht.Add(
                            x.Name
                                + T.X(" und ", " and ")
                                + y.Name
                                + T.X(" ändern dieselbe Datei (", " change the same file (")
                                + f
                                + T.X("). Bau sie nacheinander ein.", "). Install them one after the other.")
                        );
                        break;
                    }
                p.Ueberdeckt.AddRange(Ueberschneidung(spiel, x.Id, x.Angebot.Dateien.Select(d => d.Nach)));
            }
            if (p.Ueberdeckt.Any(d => d.Fest))
                p.GehtNicht.Add(SperreFest(p.Ueberdeckt));
            return p;
        }

        internal static Vermerk Besitzer(Bestand b, string spiel, string id, string datei, out bool fest)
        {
            var i = Spiel.Info(spiel);
            var l = b
                .Eintraege.Values.Where(x =>
                    x.Id != id
                    && x.PaketArt != PaketArt.GearMod
                    && x.Dateien.ContainsKey(datei)
                    && !(x.Id == Bestand.Bild && i.Bild == null)
                    && !(x.Id == Bestand.Gear && i.Gear == null)
                )
                .ToList();
            var oben = l.FirstOrDefault(x => l.All(y => !(y.Unter.TryGetValue(datei, out var u) && u == x.Id))) ?? l.FirstOrDefault();
            if (oben != null)
            {
                fest = oben.Id == Bestand.Bild || oben.Id == Bestand.Gear;
                return oben;
            }
            oben = Bestand
                .VerwalterLesen(spiel)
                .Values.FirstOrDefault(x => x.Id != id && x.PaketArt != PaketArt.GearMod && x.Dateien.ContainsKey(datei));
            fest = oben != null;
            if (oben != null)
                return oben;
            if (id != Bestand.Bild && i.Bild != null && datei.Equals("ddraw.dll", StringComparison.OrdinalIgnoreCase))
            {
                fest = true;
                return new Vermerk { Id = Bestand.Bild, Name = "SacredBild" };
            }
            if (id != Bestand.Gear && i.Gear != null && datei.Equals("SacredGear.dll", StringComparison.OrdinalIgnoreCase))
            {
                fest = true;
                return new Vermerk { Id = Bestand.Gear, Name = "Sacred Gear" };
            }
            return null;
        }

        public static List<Deckung> Ueberschneidung(string spiel, string id, IEnumerable<string> dateien)
        {
            var r = new List<Deckung>();
            if (spiel == null)
                return r;
            var b = Bestand.Lesen(spiel);
            b.Eintraege.TryGetValue(id, out var wir);
            foreach (var f in dateien)
            {
                if (wir != null && wir.Dateien.ContainsKey(f))
                    continue;
                var w = Besitzer(b, spiel, id, f, out bool fest);
                if (w != null)
                    r.Add(
                        new Deckung
                        {
                            Id = id,
                            Datei = f,
                            WemId = w.Id,
                            Wem = w.Name ?? w.Id,
                            Fest = fest,
                        }
                    );
            }
            return r;
        }

        public static string SperreFest(IEnumerable<Deckung> l)
        {
            var x = l.First(d => d.Fest);
            return x.Datei
                + T.X(" gehört zu ", " belongs to ")
                + x.Wem
                + (
                    x.WemId == Bestand.Bild || x.WemId == Bestand.Gear
                        ? T.X(
                            ". Würde ich die Datei ersetzen, liefen deine Mods nicht mehr. Wenn du das willst, entferne erst ",
                            ". If I replaced this file, your mods would no longer run. If you want that, first remove "
                        )
                            + x.Wem
                            + "."
                        : T.X(
                            ". Das hat der Gear Mod Manager eingebaut. Entferne es zuerst dort.",
                            ". Gear Mod Manager installed it. Remove it there first."
                        )
                );
        }

        public static Ergebnis Ausfuehren(
            string spiel,
            Plan plan,
            Holer holer,
            Action<string, double> fortschritt = null,
            CancellationToken ct = default(CancellationToken),
            bool automatisch = false
        )
        {
            if (plan.GehtNicht.Count > 0)
                throw new HinweisFehler(string.Join("\n\n", plan.GehtNicht));
            if (plan.Posten.Count == 0)
                return new Ergebnis();
            if (!Spiel.Ordner(spiel))
                throw new HinweisFehler(T.X("In diesem Ordner liegt keine sacred.exe.", "There is no sacred.exe in this folder."));
            if (automatisch && plan.Posten.Any(p => p.Angebot.Sha256 == null && p.Eintrag.Ordner == null))
                throw new HinweisFehler(
                    T.X("Ohne Prüfsumme baue ich nichts von allein ein.", "I do not install anything on my own without a checksum.")
                );

            Spiel.MussAusSein(spiel);
            var pakete = new Dictionary<string, Paket>();
            try
            {
                var laden = plan
                    .Posten.Where(p => p.Eintrag.Ordner == null)
                    .GroupBy(p => p.Angebot.Sha256 ?? p.Angebot.PaketUrl ?? "")
                    .ToList();
                int nr = 0;
                foreach (var g in laden)
                {
                    nr++;
                    var kopf =
                        T.X("Lade ", "Downloading ")
                        + (g.Count() == 1 ? g.First().Name : g.Count() + T.X(" Mods", " mods"))
                        + (laden.Count > 1 ? " (" + nr + T.X(" von ", " of ") + laden.Count + ")" : "")
                        + " …";
                    fortschritt?.Invoke(kopf, -1);
                    var f = Paketlager.Holen(
                        g.First().Angebot,
                        holer,
                        (n, soll) => fortschritt?.Invoke(kopf, soll > 0 ? (double)n / soll : -1),
                        ct,
                        out var sha
                    );
                    pakete[g.Key] = new Paket { Sha = sha, Zip = new Archiv(f, g.First().Angebot.Lokal != null) };
                }
                fortschritt?.Invoke(T.X("Mods werden geprüft und vorbereitet …", "Checking and preparing mods …"), -1);
                using (Vorgang.Allein(spiel, 20000))
                using (Grafikwahl.Modlader.Pause(spiel))
                {
                    var r = new Ergebnis { Teile = plan.Posten.Count, Erholt = Vorgang.Erholen(spiel) };
                    Spiel.MussAusSein(spiel);
                    Werk w = null;
                    try
                    {
                        w = new Werk(
                            spiel,
                            plan.Posten.Count == 1 ? plan.Posten[0].Name + " " + plan.Posten[0].Version : plan.Posten.Count + " Mods",
                            ct,
                            automatisch
                        );
                        Dateien.Schritt?.Invoke("beginn");
                        w.Platz(
                            plan.Posten.Sum(p =>
                                p.Eintrag.Ordner != null
                                    ? Dateien.Alle(p.Eintrag.Ordner).Sum(d => new FileInfo(d.Value).Length)
                                    : (
                                        p.Angebot.Art == PaketArt.GearMod
                                            ? pakete[p.Angebot.Sha256 ?? p.Angebot.PaketUrl ?? ""].Zip.Unter(p.Angebot.PfadImPaket)
                                            : pakete[p.Angebot.Sha256 ?? p.Angebot.PaketUrl ?? ""].Zip.Unter("")
                                    ).Sum(d => d.Value.Groesse)
                            )
                                + plan.Posten.Where(p => p.Angebot.Art != PaketArt.GearMod && p.Angebot.Dateien != null)
                                    .SelectMany(p => p.Angebot.Dateien)
                                    .Select(d => new FileInfo(Path.Combine(spiel, d.Nach.Replace('/', '\\'))))
                                    .Where(f => f.Exists)
                                    .Sum(f => 2 * f.Length)
                        );
                        foreach (var p in plan.Posten)
                        {
                            Paket q = null;
                            if (p.Eintrag.Ordner == null)
                                q = pakete[p.Angebot.Sha256 ?? p.Angebot.PaketUrl ?? ""];
                            if (p.Angebot.Art == PaketArt.GearMod)
                                w.Mod(p, q);
                            else
                                w.Erweiterung(p, q);
                        }
                        w.ModListeSchreiben(plan);
                        w.Sichern();
                        w.Los(r);
                        var halten = plan.Posten.Where(p => p.Angebot != p.Eintrag.Angebot).ToList();
                        var e = Einstellung.Lesen();
                        if (halten.Count > 0 || plan.Posten.Any(p => e.ModRegel(spiel, p.Id) == Regel.Behalten))
                            Merken(r, x =>
                            {
                                foreach (var p in plan.Posten)
                                    if (halten.Contains(p))
                                        x.Setzen(spiel, p.Id, Regel.Behalten);
                                    else if (x.ModRegel(spiel, p.Id) == Regel.Behalten)
                                        x.Setzen(spiel, p.Id, null);
                            });
                        return r;
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                    {
                        Vorgang.Verwerfen(spiel);
                        throw new HinweisFehler(
                            Vorgang.Grund(e, spiel) + T.X("\n\nEs ist noch nichts verändert.", "\n\nNothing has been changed yet."),
                            e
                        );
                    }
                    catch (Exception e) when (e is HinweisFehler || e is OperationCanceledException)
                    {
                        Vorgang.Verwerfen(spiel);
                        throw;
                    }
                }
            }
            finally
            {
                foreach (var x in pakete.Values)
                    x.Zip.Dispose();
            }
        }

        static void Merken(Ergebnis r, Action<Einstellung> tu)
        {
            try
            {
                Einstellung.Aendern(tu);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                r.Hinweise.Add(
                    T.X(
                        "Alles ist eingebaut, aber die Regel für Updates konnte ich nicht speichern: ",
                        "Everything is installed, but I could not save the update rule: "
                    ) + e.Message
                );
            }
        }

        sealed class Paket
        {
            public string Sha;
            public Archiv Zip;
        }

        public static string ZurueckZu(string spiel, string id)
        {
            var a = ModEinbau.Alte(spiel, id).FirstOrDefault();
            return a == null ? null : ModEinbau.AlteVersion(a);
        }

        public static Ergebnis Zurueck(string spiel, string id) =>
            Einzeln(
                spiel,
                id,
                T.X("Zurück: ", "Back: "),
                (w, s) =>
                {
                    var alt = ModEinbau.Alte(spiel, id).FirstOrDefault()
                        ?? throw new HinweisFehler(
                            T.X("Von diesem Mod gibt es keine ältere Fassung.", "There is no older version of this mod.")
                        );
                    w.Zurueck(s, Path.GetFileName(alt));
                    return ModEinbau.AlteVersion(alt);
                },
                "zurueck",
                r => Merken(r, e => e.Setzen(spiel, id, Regel.Behalten))
            );

        public static Ergebnis Entfernen(string spiel, string id) =>
            Einzeln(
                spiel,
                id,
                T.X("Entfernen: ", "Remove: "),
                (w, s) =>
                {
                    w.Entfernen(s);
                    return null;
                },
                "entfernt"
            );

        static Ergebnis Einzeln(
            string spiel,
            string id,
            string was,
            Func<Werk, Stueck, string> tu,
            string art,
            Action<Ergebnis> danach = null
        )
        {
            Spiel.MussAusSein(spiel);
            using (Vorgang.Allein(spiel, 20000))
            using (Grafikwahl.Modlader.Pause(spiel))
            {
                var r = new Ergebnis { Teile = 1, Erholt = Vorgang.Erholen(spiel) };
                var s = Bestand.Lesen(spiel).Alles(spiel).FirstOrDefault(x => x.Id == id)
                    ?? throw new HinweisFehler(T.X("Das ist nicht eingebaut: ", "This is not installed: ") + id);
                if (id == Bestand.Bild && SacraAncaria.ImSpiel(spiel).Eingebaut)
                    throw new HinweisFehler(SacraAncaria.Sperre);
                try
                {
                    var w = new Werk(spiel, was + s.Name, CancellationToken.None, false) { Art = art };
                    r.Version = tu(w, s);
                    w.Sichern();
                    w.Los(r);
                    danach?.Invoke(r);
                    return r;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Vorgang.Verwerfen(spiel);
                    throw new HinweisFehler(
                        Vorgang.Grund(e, spiel) + T.X("\n\nEs ist noch nichts verändert.", "\n\nNothing has been changed yet."),
                        e
                    );
                }
                catch (HinweisFehler)
                {
                    Vorgang.Verwerfen(spiel);
                    throw;
                }
            }
        }

        sealed class Werk
        {
            readonly string spiel;
            public readonly Vorgang V;
            readonly Bestand b;
            readonly DeutscheTexte deutsch;
            readonly Dictionary<string, Stueck> da;
            readonly List<ModInfo> mods,
                neueMods = new List<ModInfo>();
            readonly Dictionary<string, Vermerk> neu = new Dictionary<string, Vermerk>();
            readonly CancellationToken ct;
            readonly bool automatisch;
            readonly EinbauEreignis ereignis;
            readonly HashSet<string> abweichend = new HashSet<string>();
            public string Art = "einbau";

            public Werk(string spiel, string was, CancellationToken ct, bool automatisch)
            {
                this.spiel = spiel;
                this.ct = ct;
                this.automatisch = automatisch;
                b = Bestand.Lesen(spiel);
                deutsch = DeutscheTexte.Lesen(spiel);
                mods = ModListe.VomSpiel(spiel);
                da = b.Alles(spiel, mods).GroupBy(s => s.Id).ToDictionary(g => g.Key, g => g.First());
                ereignis = new EinbauEreignis { Spiel = spiel };
                V = Vorgang.Neu(spiel, was);
            }

            string O(string rel) => Vorgang.Ort(spiel, rel);

            void Weiter()
            {
                ct.ThrowIfCancellationRequested();
                if (automatisch && Startet(spiel))
                    throw new OperationCanceledException();
            }

            public void Platz(long bedarf)
            {
                try
                {
                    var d = new DriveInfo(Path.GetPathRoot(spiel));
                    if (d.AvailableFreeSpace < bedarf + (64 << 20))
                        throw new HinweisFehler(
                            T.X("Auf Laufwerk ", "There is too little free space on drive ")
                                + d.Name
                                + T.X(" ist zu wenig Platz. Gebraucht werden etwa ", ". About ")
                                + Dateien.Groesse(bedarf + (64 << 20))
                                + T.X(".", " are needed.")
                        );
                }
                catch (Exception e) when (e is IOException || e is ArgumentException) { }
            }

            public void Mod(Posten p, Paket q)
            {
                da.TryGetValue(p.Id, out var alt);
                var o = alt?.Ordner;
                if (o == null)
                {
                    o = p.Angebot.PfadImPaket.Split('/').Last();
                    if (!ModInfo.IdGut(o) || Directory.Exists(O("mods/" + o)))
                        o = p.Id;
                    if (Directory.Exists(O("mods/" + o)))
                        throw new HinweisFehler(
                            T.X("Im Ordner mods liegt schon etwas mit dem Namen ", "There is already something in the mods folder named ")
                                + o
                                + T.X(". Schau dort bitte nach.", ". Please check there.")
                        );
                }
                var n = V.Arbeit + "/neu/mods/" + o;
                var sha = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (q == null)
                    foreach (var d in Dateien.Alle(p.Eintrag.Ordner))
                    {
                        Weiter();
                        Dateien.Schritt?.Invoke("auspacken");
                        Vorgang.Kopie(d.Value, O(n + "/" + d.Key));
                        sha[d.Key] = Bestand.Sha(O(n + "/" + d.Key));
                    }
                else
                {
                    var l = q.Zip.Unter(p.Angebot.PfadImPaket).ToList();
                    if (!l.Any(d => d.Key.Equals("mod.lua", StringComparison.OrdinalIgnoreCase)))
                        throw new PaketFehler(T.X("Im Paket fehlt dieser Mod: ", "The package lacks this mod: ") + p.Name);
                    foreach (var d in l)
                    {
                        Weiter();
                        if (IstProgramm(d.Key) || !p.Eintrag.Quelle.Fest && PaketPruefung.IstDll(d.Key))
                        {
                            weggelassen.Add(o + "/" + d.Key);
                            continue;
                        }
                        Laenge("mods/" + o + "/" + d.Key);
                        sha[d.Key] = q.Zip.Auspacken(d.Value, O(n + "/" + d.Key));
                    }
                }
                var m = ModListe.Einer(O(n));
                if (m.Kaputt)
                    throw new PaketFehler(p.Name + ": " + m.Fehler);
                if (m.Id != p.Id)
                    throw new PaketFehler(
                        T.X("Im Paket steckt ein anderer Mod als angekündigt: ", "The package contains a different mod than announced: ")
                            + m.Id
                            + T.X(" statt ", " instead of ")
                            + p.Id
                    );
                m.Ordner = o;
                m.Pfad = O("mods/" + o);
                if (alt != null)
                {
                    Daten(O("mods/" + o), o, alt.Gilt, n, sha, false, false);
                    AltesWeg(alt, o);
                }
                else
                {
                    var fort = Directory.Exists(O(Vorgang.Rueckweg))
                        ? Directory
                            .GetDirectories(O(Vorgang.Rueckweg), "entfernt " + p.Id + " *")
                            .OrderByDescending(x => x, StringComparer.Ordinal)
                            .FirstOrDefault()
                        : null;
                    if (fort != null)
                    {
                        b.Alte.TryGetValue(Path.GetFileName(fort), out var v);
                        Daten(fort, o, v, n, sha, true, false);
                    }
                    V.Ordner(n, "mods/" + o, null);
                }
                neueMods.Add(m);
                neu[p.Id] = new Vermerk
                {
                    Id = p.Id,
                    Art = PaketArt.GearMod.ToString(),
                    Name = p.Name,
                    Version = m.Version,
                    AngebotVersion = p.Angebot.Version,
                    Quelle = p.Eintrag.Quelle?.Eingabe,
                    PaketUrl = p.Angebot.PaketUrl,
                    PaketSha = q?.Sha,
                    Zeit = DateTime.Now.ToString("s"),
                    Ordner = o,
                    Autor = p.Angebot.Autor,
                    Dateien = Vermerk.Neu(sha),
                };
                ereignis.Ordner.Add(o);
            }

            void Laenge(string rel)
            {
                if (O(rel).Length > 250)
                    throw new HinweisFehler(
                        T.X(
                            "Der Spielordner liegt zu tief in anderen Ordnern, der Name einer Datei würde zu lang: ",
                            "The game folder is nested too deeply, a file name would be too long: "
                        ) + rel
                    );
            }

            void AltesWeg(Stueck alt, string o, string platz = null)
            {
                platz = platz ?? Bestand.Platz(spiel, alt.Id, alt.Version);
                if (alt.Gilt != null)
                    b.Alte[platz.Substring(Vorgang.Rueckweg.Length + 1)] = alt.Gilt;
                if (deutsch.Aktiv(spiel, o))
                {
                    ereignis.WarDeutsch.Add(o);
                    var k = V.Arbeit + "/alt/mods/" + o;
                    Dateien.Schritt?.Invoke("sichern");
                    foreach (var d in Dateien.Alle(O("mods/" + o)))
                        Vorgang.Kopie(deutsch.Original(o, d.Key, Bestand.Sha(d.Value)) ?? d.Value, O(k + "/" + d.Key));
                    V.Ordner(k, platz, null);
                    platz = V.Arbeit + "/weg/mods/" + o;
                }
                var n = V.Arbeit + "/neu/mods/" + o;
                V.Ordner(Directory.Exists(O(n)) ? n : null, "mods/" + o, platz);
            }

            void Daten(
                string von,
                string ordner,
                Vermerk vermerk,
                string nach,
                Dictionary<string, string> neueSha,
                bool nurEigenes,
                bool zurueck
            )
            {
                var gab = vermerk == null ? null : new Dictionary<string, string>(vermerk.Dateien, StringComparer.OrdinalIgnoreCase);
                var lua = Path.Combine(von, "mod.lua");
                var stand = File.Exists(lua) ? File.GetLastWriteTimeUtc(lua).AddMinutes(2) : DateTime.MaxValue;
                foreach (var d in Dateien.Alle(von).ToList())
                {
                    Weiter();
                    string rel = d.Key,
                        basis = null;
                    bool geliefert = gab != null && gab.TryGetValue(rel, out basis),
                        drin = neueSha.TryGetValue(rel, out var ziel);
                    if (!drin && rel.StartsWith("cache/", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var sha = deutsch.Eigentlich(ordner, rel, Bestand.Sha(d.Value));
                    bool nimm;
                    if (drin && sha == ziel)
                        continue;
                    if (!drin)
                        nimm = geliefert ? sha != basis && !Bestand.IstCode(rel) : gab != null || !nurEigenes || !Bestand.IstCode(rel);
                    else if (Regex.IsMatch(rel, @"\A(saves?/|config\.lua\z)", RegexOptions.IgnoreCase))
                        nimm = !geliefert || sha != basis;
                    else if (Bestand.IstCode(rel))
                    {
                        nimm = false;
                        if (geliefert && sha != basis)
                            abweichend.Add(ordner + "/" + rel);
                    }
                    else if (geliefert)
                    {
                        nimm = sha != basis && (basis == ziel || zurueck);
                        if (sha != basis && !nimm)
                            abweichend.Add(ordner + "/" + rel);
                    }
                    else
                        nimm = gab != null || File.GetLastWriteTimeUtc(d.Value) > stand;
                    if (nimm)
                    {
                        Dateien.Schritt?.Invoke("daten");
                        Vorgang.Kopie(d.Value, O(nach + "/" + rel));
                    }
                }
            }

            static readonly Regex Programm = new Regex(
                @"\.(exe|com|scr|msi|msp|bat|cmd|ps1|psm1|psd1|vbs|vbe|js|jse|wsf|wsh|hta|lnk|reg|cpl|jar|sh|pif|gadget|inf|url)\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
            );

            static bool IstProgramm(string n) => Programm.IsMatch(n) || PaketPruefung.IstProgramm(n);

            public void Erweiterung(Posten p, Paket q)
            {
                if (q == null)
                    throw new HinweisFehler(
                        T.X("Dieses Paket lässt sich so nicht einbauen: ", "This package cannot be installed this way: ") + p.Name
                    );
                var l = p.Angebot.Dateien ?? DateienBestimmen?.Invoke(q.Zip.Pfad, p.Angebot);
                if (l == null || l.Count == 0)
                    throw new HinweisFehler(
                        T.X(
                            "Ich weiß nicht, wohin die Dateien dieses Pakets gehören: ",
                            "I do not know where the files of this package belong: "
                        ) + p.Name
                    );
                l = l.ToList();
                bool fremder = p.Eintrag.Quelle?.Fest != true;
                if (!p.FremdesErlaubt && Schutz.Frage(p) is Tuple<string, string> frage)
                    throw new HinweisFehler(frage.Item2);
                var vor = string.IsNullOrEmpty(p.Angebot.PfadImPaket) || p.Angebot.Dateien == null ? "" : p.Angebot.PfadImPaket + "/";

                foreach (
                    var x in p.Id == Bestand.Bild ? new[] { "SacredBild_version.txt", "SacredBild/LICENSE", "SacredBild.ini" }
                    : p.Id == Bestand.Gear ? new[] { "SacredGear_version.txt" }
                    : new string[0]
                )
                    if (q.Zip.Suche(vor + x) != null && l.All(d => !d.Nach.Equals(x, StringComparison.OrdinalIgnoreCase)))
                        l.Add(new PaketDatei { Von = x, Nach = x });
                l.RemoveAll(d => d.Nach.EndsWith("SacredBild.ini", StringComparison.OrdinalIgnoreCase) && File.Exists(O(d.Nach)));
                da.TryGetValue(p.Id, out var alt);
                var gab = alt?.Gilt;
                b.Eintraege.TryGetValue(p.Id, out var e0);
                var kopie = V.Arbeit + "/fassung/" + p.Id;
                bool hatKopie = false;
                var ziele = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var v = new Vermerk
                {
                    Id = p.Id,
                    Art = p.Angebot.Art.ToString(),
                    Name = p.Name,
                    Version = p.Angebot.Version,
                    AngebotVersion = p.Angebot.Version,
                    Quelle = p.Eintrag.Quelle?.Eingabe,
                    PaketUrl = p.Angebot.PaketUrl,
                    PaketSha = q.Sha,
                    Zeit = DateTime.Now.ToString("s"),
                    Autor = p.Angebot.Autor,
                    Originale = e0?.Originale.ToList() ?? new List<string>(),
                    Unter = Vermerk.Neu(e0?.Unter),
                };
                foreach (var d in l)
                {
                    Weiter();
                    var nach = d.Nach.Replace('\\', '/');
                    if (Archiv.NameSchlecht(nach) != null)
                        throw new PaketFehler(
                            T.X(
                                "Das Paket will eine Datei ändern, die tabu ist: ",
                                "The package wants to change a file that is off limits: "
                            ) + nach
                        );
                    if (Schutz.Grund(spiel, nach, fremder) is string warum)
                        throw new PaketFehler(warum);
                    if (IstProgramm(nach) && !p.ProgrammeErlaubt)
                        throw new PaketFehler(
                            T.X(
                                "Das Paket enthält ein Programm oder Skript. So etwas baue ich nicht ein: ",
                                "The package contains a program or script. I do not install those: "
                            ) + nach
                        );
                    if (!ziele.Add(nach))
                        throw new PaketFehler(
                            T.X("Zwei Dateien des Pakets haben dasselbe Ziel: ", "Two files of the package have the same target: ") + nach
                        );
                    Laenge(nach);
                    var ein = q.Zip.Suche(vor + d.Von)
                        ?? throw new PaketFehler(T.X("Im Paket fehlt eine Datei: ", "A file is missing in the package: ") + d.Von);
                    var n = V.Arbeit + "/neu/" + nach;
                    var sha = q.Zip.Auspacken(ein, O(n));
                    if (!nach.EndsWith("SacredBild.ini", StringComparison.OrdinalIgnoreCase))
                        v.Dateien[nach] = sha;
                    bool unser =
                        gab != null && gab.Dateien.ContainsKey(nach)
                        || alt != null
                            && (p.Id == Bestand.Bild || p.Id == Bestand.Gear)
                            && nach.IndexOf(p.Id == Bestand.Bild ? "bild" : "gear", StringComparison.OrdinalIgnoreCase) >= 0
                        || alt != null && p.Id == Bestand.Bild && nach.Equals("ddraw.dll", StringComparison.OrdinalIgnoreCase);
                    if (!unser)
                    {
                        Dazulegen(v, nach, n, sha, p.DarfUeberdecken);
                        continue;
                    }
                    var ort = Lage(p.Id, nach);
                    if (!File.Exists(O(ort)))
                    {
                        V.Datei(n, ort);
                        continue;
                    }
                    var jetzt = Bestand.Sha(O(ort));
                    var eng =
                        p.Id == Bestand.Gear && nach.Equals("SacredGear.dll", StringComparison.OrdinalIgnoreCase)
                            ? deutsch.Original(DeutscheTexte.Gear, "SacredGear.dll", jetzt)
                            : null;
                    if (jetzt != sha && eng == null)
                        FremdPruefen(gab, nach, ort, jetzt);
                    Dateien.Schritt?.Invoke("sichern");
                    Vorgang.Kopie(eng ?? O(ort), O(kopie + "/" + nach));
                    hatKopie = true;
                    if (jetzt != sha)
                        V.Datei(n, ort);
                    if (eng != null)
                        ereignis.WarDeutsch.Add(DeutscheTexte.Gear);
                }
                if (gab != null)
                    foreach (var f in gab.Dateien.Where(f => !ziele.Contains(f.Key)).ToList())
                        hatKopie |= Wegnehmen(v, f.Key, f.Value, kopie);
                if (hatKopie)
                {
                    var z = Bestand.Platz(spiel, p.Id, alt?.Version ?? "x");
                    V.Ordner(kopie, z, null);
                    if (gab != null)
                        b.Alte[z.Substring(Vorgang.Rueckweg.Length + 1)] = gab;
                }
                OriginaleAblegen(p.Id);
                neu[p.Id] = v;
                if (p.Id == Bestand.Gear)
                    ereignis.Ordner.Add(DeutscheTexte.Gear);
            }

            void FremdPruefen(Vermerk gilt, string f, string ort, string jetzt = null)
            {
                if (
                    ort != f
                    || gilt == null
                    || gilt.Id == Bestand.Gear
                    || !gilt.Dateien.TryGetValue(f, out var soll)
                    || !File.Exists(O(f))
                    || (jetzt ?? Bestand.Sha(O(f))) == soll
                )
                    return;
                fremd.Add(f);
            }

            readonly List<string> fremd = new List<string>(),
                weggelassen = new List<string>();

            static string OrigOrt(string id, string f) => Vorgang.Rueckweg + "/original " + id + "/" + f;

            Vermerk Drueber(string id, string f) =>
                b.Eintraege.Values.FirstOrDefault(x => x.Id != id && x.Unter.TryGetValue(f, out var u) && u == id);

            string Lage(string id, string f) => Drueber(id, f) is Vermerk x ? OrigOrt(x.Id, f) : f;

            void Dazulegen(Vermerk v, string f, string n, string sha, bool erlaubt)
            {
                var wem = Besitzer(b, spiel, v.Id, f, out bool fest);
                if (wem != null && (fest || !erlaubt))
                    throw new HinweisFehler(
                        f
                            + T.X(" gehört schon zu „", " already belongs to “")
                            + (wem.Name ?? wem.Id)
                            + T.X("“. Entferne das zuerst, wenn du tauschen willst.", "”. Remove that first if you want to swap.")
                    );
                if (wem != null)
                    v.Unter[f] = wem.Id;
                if (!File.Exists(O(f)))
                {
                    V.Datei(n, f);
                    return;
                }

                if (!v.Originale.Contains(f, StringComparer.OrdinalIgnoreCase))
                {
                    Dateien.Schritt?.Invoke("sichern");
                    v.Originale.Add(f);
                    bool schon = File.Exists(O(OrigOrt(v.Id, f)));
                    Vorgang.Kopie(O(f), O(V.Arbeit + (schon ? "/gerettet/" : "/original/") + v.Id + "/" + f));
                }
                if (Bestand.Sha(O(f)) != sha)
                    V.Datei(n, f);
            }

            void OriginaleAblegen(string id)
            {
                var g = V.Arbeit + "/gerettet/" + id;
                if (Directory.Exists(O(g)))
                    V.Ordner(g, Bestand.Platz(spiel, id, null), null);
                var o = V.Arbeit + "/original/" + id;
                var z = Vorgang.Rueckweg + "/original " + id;
                if (!Directory.Exists(O(o)))
                    return;
                if (!Directory.Exists(O(z)))
                    V.Ordner(o, z, null);
                else
                    foreach (var d in Dateien.Alle(O(o)).ToList())
                        V.Datei(o + "/" + d.Key, z + "/" + d.Key);
            }

            bool Wegnehmen(Vermerk v, string f, string soll, string kopie)
            {
                var x = Drueber(v.Id, f);
                var ort = x == null ? f : OrigOrt(x.Id, f);
                var original = Original(v.Id, f);
                bool da = File.Exists(O(ort));
                v.Unter.TryGetValue(f, out var tiefer);
                if (x == null && original == null && soll != null && da && Bestand.Sha(O(ort)) != soll)
                    return false;
                if (da)
                    Vorgang.Kopie(O(ort), O(kopie + "/" + f));
                if (original != null)
                {
                    Dateien.Schritt?.Invoke("daten");
                    var n = V.Arbeit + (x == null ? "/neu/" : "/unter/" + x.Id + "/") + f;
                    Vorgang.Kopie(original, O(n));
                    V.Datei(n, ort);
                }
                else if (da)
                    V.Datei(null, ort);
                if (x != null)
                {
                    if (original == null)
                        x.Originale.RemoveAll(y => y.Equals(f, StringComparison.OrdinalIgnoreCase));
                    else if (!x.Originale.Contains(f, StringComparer.OrdinalIgnoreCase))
                        x.Originale.Add(f);
                    if (tiefer != null)
                        x.Unter[f] = tiefer;
                    else
                        x.Unter.Remove(f);
                }
                if (File.Exists(O(OrigOrt(v.Id, f))))
                    V.Datei(null, OrigOrt(v.Id, f));
                v.Originale.RemoveAll(y => y.Equals(f, StringComparison.OrdinalIgnoreCase));
                v.Unter.Remove(f);
                return da;
            }

            public void Zurueck(Stueck s, string fassung)
            {
                var alt = Vorgang.Rueckweg + "/" + fassung;
                b.Alte.TryGetValue(fassung, out var v);
                var fort = Bestand.Platz(spiel, s.Id, null);
                if (s.Art == PaketArt.GearMod)
                {
                    var n = V.Arbeit + "/neu/mods/" + s.Ordner;
                    var sha = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var d in Dateien.Alle(O(alt)).ToList())
                    {
                        Dateien.Schritt?.Invoke("daten");
                        Vorgang.Kopie(d.Value, O(n + "/" + d.Key));
                        sha[d.Key] = Bestand.Sha(d.Value);
                    }
                    var m = ModListe.Einer(O(n));
                    if (m.Kaputt || m.Id != s.Id)
                        throw new HinweisFehler(
                            T.X("Die alte Fassung ist nicht mehr vollständig: ", "The old version is no longer complete: ") + O(alt)
                        );
                    Daten(O("mods/" + s.Ordner), s.Ordner, s.Gilt, n, sha, true, true);
                    AltesWeg(s, s.Ordner, fort);
                    ereignis.Ordner.Add(s.Ordner);
                }
                else
                {
                    var l = Dateien.Alle(O(alt)).ToList();
                    if (l.FirstOrDefault(d => Schutz.Gesperrt(spiel, d.Key)).Key is string tabu)
                        throw new HinweisFehler(
                            T.X(
                                "Die alte Fassung hole ich nicht zurück. Sie will eine Datei ändern, die tabu ist: ",
                                "I will not bring back the old version. It wants to change a file that is off limits: "
                            ) + tabu
                        );
                    if (l.Count == 0)
                        throw new HinweisFehler(
                            T.X("Die alte Fassung ist nicht mehr vollständig: ", "The old version is no longer complete: ") + O(alt)
                        );
                    var k = V.Arbeit + "/fassung/" + s.Id;
                    bool hat = false;
                    var akt = new Vermerk
                    {
                        Id = s.Id,
                        Originale = s.Vermerk?.Originale.ToList() ?? new List<string>(),
                        Unter = Vermerk.Neu(s.Vermerk?.Unter),
                    };
                    foreach (var d in l)
                    {
                        var n = V.Arbeit + "/neu/" + d.Key;
                        Dateien.Schritt?.Invoke("daten");
                        Vorgang.Kopie(d.Value, O(n));
                        if (s.Gilt != null && !s.Gilt.Dateien.ContainsKey(d.Key))
                        {
                            Dazulegen(akt, d.Key, n, Bestand.Sha(d.Value), false);
                            continue;
                        }
                        var ort = Lage(s.Id, d.Key);
                        if (File.Exists(O(ort)))
                        {
                            Vorgang.Kopie(O(ort), O(k + "/" + d.Key));
                            hat = true;
                        }
                        V.Datei(n, ort);
                    }
                    foreach (
                        var f in (s.Gilt?.Dateien.Keys.ToList() ?? new List<string>()).Where(f =>
                            l.All(d => !d.Key.Equals(f, StringComparison.OrdinalIgnoreCase))
                        )
                    )
                        hat |= Wegnehmen(akt, f, null, k);
                    if (hat)
                        V.Ordner(k, fort, null);
                    OriginaleAblegen(s.Id);
                    GearDeutsch(s);
                    v = v ?? Gezaehlt(s, alt);
                    if (s.Vermerk != null)
                    {
                        v.Originale = akt.Originale;
                        v.Unter = akt.Unter;
                    }
                }
                V.Ordner(null, alt, V.Arbeit + "/weg/" + fassung);
                b.Alte.Remove(fassung);
                neu[s.Id] = v ?? Gezaehlt(s, alt);
            }

            Vermerk Gezaehlt(Stueck s, string alt)
            {
                var v = new Vermerk
                {
                    Id = s.Id,
                    Art = s.Art.ToString(),
                    Version = ModEinbau.AlteVersion(alt),
                    Ordner = s.Ordner,
                    Name = s.Name,
                    Autor = s.Autor,
                    Quelle = s.Vermerk?.Quelle,
                };
                foreach (var d in Dateien.Alle(O(alt)))
                    v.Dateien[d.Key] = Bestand.Sha(d.Value);
                if (s.Art == PaketArt.GearMod || s.Id == Bestand.Bild || s.Id == Bestand.Gear)
                    vonHand.Add(s.Id);
                return v;
            }

            readonly HashSet<string> vonHand = new HashSet<string>();

            void GearDeutsch(Stueck s)
            {
                if (s.Id != Bestand.Gear)
                    return;
                ereignis.Ordner.Add(DeutscheTexte.Gear);
                if (deutsch.Aktiv(spiel, DeutscheTexte.Gear))
                    ereignis.WarDeutsch.Add(DeutscheTexte.Gear);
            }

            public void Entfernen(Stueck s)
            {
                var fort = Bestand.Platz(spiel, s.Id, null);
                if (s.Art == PaketArt.GearMod)
                {
                    if (s.Gilt != null)
                        b.Alte[fort.Substring(Vorgang.Rueckweg.Length + 1)] = s.Gilt;
                    V.Ordner(null, "mods/" + s.Ordner, fort);
                    ereignis.Ordner.Add(s.Ordner);
                }
                else
                {
                    var l = s.Gilt?.Dateien.Keys.ToList()
                        ?? (
                            s.Id == Bestand.Bild
                                ? new List<string> { "ddraw.dll", "SacredBild_version.txt" }
                                : new List<string> { "SacredGear.dll", "SacredGear_version.txt" }
                        );
                    var k = V.Arbeit + "/fassung/" + s.Id;
                    bool etwas = false;
                    var akt = s.Vermerk ?? new Vermerk { Id = s.Id };
                    foreach (var f in l)
                    {
                        FremdPruefen(s.Gilt, f, Lage(akt.Id, f));
                        etwas |= Wegnehmen(akt, f, null, k);
                    }
                    if (etwas)
                    {
                        V.Ordner(k, fort, null);
                        if (s.Gilt != null)
                            b.Alte[fort.Substring(Vorgang.Rueckweg.Length + 1)] = s.Gilt;
                    }
                    var oz = Vorgang.Rueckweg + "/original " + s.Id;
                    if (Directory.Exists(O(oz)))
                        V.Ordner(null, oz, V.Arbeit + "/weg/original " + s.Id);
                    GearDeutsch(s);
                }
                neu[s.Id] = null;
            }

            string Original(string id, string f)
            {
                var a = O(OrigOrt(id, f));
                if (File.Exists(a))
                    return a;
                if (Bestand.VerwalterLesen(spiel).TryGetValue(id, out var v) && v.Originale.Contains(f, StringComparer.OrdinalIgnoreCase))
                {
                    a = Bestand.VerwalterOriginal(id, f);
                    if (File.Exists(a))
                        return a;
                }
                return null;
            }

            public void ModListeSchreiben(Plan plan)
            {
                var frisch = plan.Posten.Where(p => p.Vorher == null && p.Angebot.Art == PaketArt.GearMod).ToList();
                if (frisch.Count == 0 && plan.Ausschalten.Count == 0)
                    return;
                var z = GearZustand.Lesen(spiel);
                var an = z.Angeschaltet(mods);
                an.ExceptWith(plan.Ausschalten);
                an.UnionWith(frisch.Where(p => p.An).Select(p => p.Id));
                GearZustand.Aufheben(spiel);
                var nach = mods.Where(m => neueMods.All(x => x.Id != m.Id)).Concat(neueMods).ToList();
                z.Setzen(nach, ModListe.MitBedarf(an, nach.Where(m => !m.Kaputt)));
                V.Text("mods/gear_mods.json", Js.Schreiben(z.Alles));
            }

            public void Sichern()
            {
                try
                {
                    Sicherungen.Anlegen(spiel, "start", T.X("Vor dem Einbauen von Mods", "Before installing mods"));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    throw new HinweisFehler(
                        T.X(
                            "Ich konnte deine Spielstände vorher nicht sichern und habe deshalb nichts eingebaut: ",
                            "I could not back up your saves first, so I installed nothing: "
                        ) + e.Message,
                        e
                    );
                }
            }

            public void Los(Ergebnis r)
            {
                var vt = Bestand.VerwalterText(spiel, neu);
                if (vt != null)
                    V.Text(Bestand.Verwalterdatei, vt);
                foreach (var x in neu)
                    if (x.Value == null || vonHand.Contains(x.Key))
                        b.Eintraege.Remove(x.Key);
                    else
                        b.Eintraege[x.Key] = x.Value;
                var bleibt = new HashSet<string>(
                    V.Schritte.Select(s => s.Ziel)
                        .Concat(V.Schritte.Select(s => s.Weg))
                        .Where(x => x != null && x.StartsWith(Vorgang.Rueckweg + "/"))
                        .Select(x => x.Substring(Vorgang.Rueckweg.Length + 1)),
                    StringComparer.OrdinalIgnoreCase
                );
                foreach (var k in b.Alte.Keys.Where(k => !bleibt.Contains(k) && !Directory.Exists(O(Vorgang.Rueckweg + "/" + k))).ToList())
                    b.Alte.Remove(k);
                var st = b.AlsText();
                V.Text(Bestand.Datei, st);
                if (b.Alte.Count > 0 || b.Eintraege.Values.Any(x => x.PaketArt != PaketArt.GearMod))
                    V.Text(Bestand.Zweitdatei, st);
                else if (File.Exists(O(Bestand.Zweitdatei)))
                    V.Datei(null, Bestand.Zweitdatei);
                Weiter();
                Spiel.MussAusSein(spiel);
                V.Ausfuehren();
                ereignis.Art = Art;
                foreach (var id in neu.Keys)
                foreach (var x in ModEinbau.Alte(spiel, id))
                    try
                    {
                        var c = Path.Combine(x, "cache");
                        if (Directory.Exists(c) && Directory.EnumerateFiles(c, "*.key", SearchOption.AllDirectories).Any())
                            Vorgang.Weg(c);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                foreach (var id in neu.Keys)
                foreach (var x in ModEinbau.Alte(spiel, id).Skip(3))
                    try
                    {
                        Vorgang.Weg(x);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                if (abweichend.Count > 0)
                    r.Hinweise.Add(
                        T.X(
                            "Diese Dateien hattest du geändert, sie sind jetzt neu. Deine Fassung liegt im Spielordner unter Ancaria-Rueckweg: ",
                            "You had changed these files; they are new now. Your version is in the game folder under Ancaria-Rueckweg: "
                        )
                            + string.Join(", ", abweichend.Take(8))
                            + (abweichend.Count > 8 ? " …" : "")
                    );
                if (fremd.Count > 0)
                    r.Hinweise.Add(
                        T.X(
                            "Diese Spieldateien hat nach dem Einbau noch etwas anderes geändert, zum Beispiel ein Sprachpatch: ",
                            "Something else changed these game files after they were installed, for example a language patch: "
                        )
                            + PaketPruefung.Liste(fremd, 8)
                            + T.X(
                                ". Die geänderte Fassung liegt im Spielordner unter Ancaria-Rueckweg.",
                                ". The changed version is in the game folder under Ancaria-Rueckweg."
                            )
                    );
                if (weggelassen.Count > 0)
                    r.Hinweise.Add(
                        T.X(
                            "Nicht eingebaut, weil es Programme oder Skripte sind: ",
                            "Not installed because they are programs or scripts: "
                        )
                            + PaketPruefung.Liste(weggelassen, 8)
                            + "."
                    );
                foreach (Action<EinbauEreignis> h in Fertig?.GetInvocationList() ?? new Delegate[0])
                    try
                    {
                        h(ereignis);
                    }
                    catch (Exception e)
                    {
                        r.Hinweise.Add(e.Message);
                    }
            }
        }
    }
}
