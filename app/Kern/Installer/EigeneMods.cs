using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Installer
{
    public sealed class Fund : IDisposable
    {
        public string Eingabe,
            Spiel;
        public IQuelle Quelle;
        public Quellenstand Stand;
        public Angebot Angebot;
        public string Datei;
        public Paketbefund Befund;
        public Fassung Fassung;
        public AnnahmeErgebnis Annahme;
        public GemerkteQuelle Gemerkt;
        internal string Sha,
            Leihgabe;
        internal Dictionary<string, string> Dateistand;
        public bool Lokal => Quelle?.Id == "ordner";
        public bool IstOrdner => Lokal && Datei != null && Directory.Exists(Datei);
        public string Liste;

        public bool Geprueft =>
            Angebot != null
            && (
                !string.IsNullOrEmpty(Angebot.Sha256) && Annahme == null
                || Annahme?.Urteil == Urteil.Passt && (!string.IsNullOrEmpty(Angebot.Sha256) || !string.IsNullOrEmpty(Angebot.Md5))
            );
        public string Titel =>
            Gemerkt?.Rufname
            ?? (Befund?.Teile.Count == 1 && Befund.Teile[0].Art == PaketArt.GearMod ? Befund.Teile[0].Name : null)
            ?? Angebot?.Name
            ?? (Befund?.Teile.Count == 1 ? Befund.Teile[0].Name : null)
            ?? Stand?.Titel
            ?? Befund?.Titel
            ?? Eingabe;

        public void Dispose()
        {
            if (Leihgabe != null)
                try
                {
                    Vorgang.Weg(Leihgabe);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            Leihgabe = null;
        }
    }

    public sealed class Ziel
    {
        public string Nach;
        public long Groesse;
        public Zielart Art;
        public string Wem;
    }

    public enum Zielart
    {
        Neu,
        Ersetzt,
        Ueber,
        Eigen,
        Unter,
    }

    public sealed class Bedenken
    {
        public string Text;
        public bool Ernst;
    }

    public static class EigeneMods
    {
        public const long Hoechstens = 2L << 30;
        static string Lager => Path.Combine(Ablage.Einstellungen, "Pakete");
        static string Eingang => Path.Combine(Lager, "eingang");

        static bool Hier(GemerkteQuelle g, string spiel) => g.Spiel == null || spiel != null && g.Spiel == Ablage.Kennung(spiel);

        public static List<GemerkteQuelle> Fuer(string spiel)
        {
            try
            {
                return EigeneQuellen.Lesen().Liste.Where(g => Hier(g, spiel)).ToList();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return new List<GemerkteQuelle>();
            }
        }

        public static GemerkteQuelle Zu(IEnumerable<GemerkteQuelle> l, Stueck s)
        {
            var q = s?.Vermerk?.Quelle;
            if (q == null)
                return null;
            var p = l.Where(g => g.Eingabe.Equals(q, StringComparison.OrdinalIgnoreCase)).ToList();
            return p.FirstOrDefault(g => g.Teile?.Contains(s.Id) == true) ?? (p.Count == 1 ? p[0] : null);
        }

        public static List<Stueck> Eingebaute(GemerkteQuelle g, IEnumerable<GemerkteQuelle> alle, IEnumerable<Stueck> stuecke) =>
            stuecke.Where(s => Zu(alle, s) == g).ToList();

        public static string Herkunft(string eingabe)
        {
            var q = QuellenWahl.Fuer(eingabe);
            if (q == null)
                return eingabe;
            if (q.Id == "nexus")
            {
                var n = Nexus.Zerlegen(eingabe, out _);
                return "Nexus Mods" + (n == null ? "" : ", Mod " + n);
            }
            if (q.Id == "moddb")
                return "ModDB";
            if (q.Id == "ordner")
                return Regex.IsMatch(
                    eingabe,
                    @"\.(zip|7z|rar|tar|gz|tgz|dll|asi|pak|res|bin|lua)\z",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
                )
                    ? T.X("Datei ", "File ") + Kurz(Path.GetFileName(eingabe))
                    : T.X("Ordner ", "Folder ") + Kurz(eingabe);
            var g = GitHub.Zerlegen(eingabe, out _);
            return g == null
                ? Kurz(Uri.TryCreate(eingabe, UriKind.Absolute, out var u) ? u.Host + u.AbsolutePath : eingabe)
                : "GitHub: " + g.Projekt;
        }

        static string Kurz(string s) => s.Length <= 60 ? s : s.Substring(0, 18) + "…" + s.Substring(s.Length - 40);

        public static async Task<Fund> Lesen(string eingabe, string spiel, IHoler holer, CancellationToken ct)
        {
            var e = QuellenWahl.Bereinigen(eingabe);
            var f = new Fund
            {
                Eingabe = e,
                Spiel = spiel,
                Quelle = QuellenWahl.Fuer(e),
            };
            if (f.Lokal)
                return await Task.Run(
                        () =>
                        {
                            f.Eingabe = f.Datei = Ordner.Pfad(e);
                            if (Directory.Exists(f.Datei))
                                Ordner.MussTaugen(f.Datei, spiel);
                            Pruefen(f, ct);
                            return f;
                        },
                        ct
                    )
                    .ConfigureAwait(false);
            f.Stand = await QuellenWahl.Lesen(e, null, holer, ct).ConfigureAwait(false);
            if (f.Quelle.Id == "gear-liste")
                f.Liste = GearListe.Adresse(e);
            else if (f.Stand.Etag?.StartsWith("liste:") == true && GitHub.Zerlegen(e, out _) is GitHubLink g)
                f.Liste = "https://raw.githubusercontent.com/" + g.Projekt + "/HEAD/mod-index.json";
            if (f.Liste == null && f.Stand.Angebote.Count == 1)
                f.Angebot = f.Stand.Angebote[0];
            return f;
        }

        public static async Task<Fund> Neueste(GemerkteQuelle g, string spiel, IHoler holer, CancellationToken ct)
        {
            var f = await Lesen(g.Eingabe, spiel, holer, ct).ConfigureAwait(false);
            f.Gemerkt = g;
            if (!f.Lokal && g.Wahl != null)
                f.Angebot = f.Stand.Angebote.FirstOrDefault(a => a.Id == g.Wahl);
            return f;
        }

        public static void Holen(Fund f, Holer holer, Action<long, long> fortschritt, CancellationToken ct)
        {
            var a = f.Angebot;
            if (a?.PaketUrl == null)
                throw new HinweisFehler(
                    T.X("Diese Datei lädst du selbst im Browser herunter.", "You download this file yourself in the browser.")
                );
            Aufraeumen();
            f.Dispose();
            f.Leihgabe = Path.Combine(Eingang, Guid.NewGuid().ToString("N"));
            var name = Path.GetFileName((a.DateiName ?? Uri.UnescapeDataString(new Uri(a.PaketUrl).AbsolutePath)).Replace('/', '\\'));
            if (Archiv.NameSchlecht(name) != null || name.Length > 100)
                name = "paket.zip";
            var z = Path.Combine(f.Leihgabe, name);
            f.Sha = holer.Laden(a.PaketUrl, z, Hoechstens, fortschritt, ct);
            if (!string.IsNullOrEmpty(a.Sha256) && !f.Sha.Equals(a.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                f.Dispose();
                throw new PaketFehler(
                    T.X(
                        "Das heruntergeladene Paket stimmt nicht mit seiner Prüfsumme überein. Ich habe es weggeworfen und nichts eingebaut. Versuch es später noch einmal.",
                        "The downloaded package does not match its checksum. I threw it away and installed nothing. Try again later."
                    )
                );
            }
            f.Annahme = null;
            f.Datei = z;
            f.Fassung = Fassung.Aus(a);
            f.Fassung.Sha256 = f.Sha;
            Pruefen(f, ct);
        }

        public static void Annehmen(Fund f, string datei, CancellationToken ct)
        {
            if (Directory.Exists(datei))
                throw new HinweisFehler(
                    T.X("Zieh die heruntergeladene Datei hierher, keinen Ordner.", "Drop the downloaded file here, not a folder.")
                );
            f.Annahme = Annahme.Pruefen(f.Angebot, datei);
            f.Datei = datei;
            f.Fassung = f.Annahme.Fassung;
            f.Sha = f.Fassung.Sha256;
            Pruefen(f, ct);
        }

        static void Pruefen(Fund f, CancellationToken ct)
        {
            if (Directory.Exists(f.Datei))
            {
                f.Dateistand = Ordner.Stand(f.Datei);
                if (f.Dateistand.Count == 0)
                    throw new HinweisFehler(T.X("Der Ordner ist leer.", "The folder is empty."));
            }
            f.Befund = PaketPruefung.Pruefen(f.Datei, f.Spiel, ct);
            if (!f.Lokal)
                return;
            if (f.Dateistand != null)
                f.Fassung = new Fassung
                {
                    Marke = Ordner.Kennzeichen(f.Dateistand),
                    Datum = f
                        .Dateistand.Values.Select(v => new DateTime(long.Parse(v.Substring(v.IndexOf('|') + 1)), DateTimeKind.Utc))
                        .Max(),
                    DateiName = Path.GetFileName(f.Datei),
                };
            else
            {
                var s = PaketPruefung.Summen(f.Datei);
                f.Sha = s.Item1;
                f.Fassung = new Fassung
                {
                    DateiName = Path.GetFileName(f.Datei),
                    Sha256 = s.Item1,
                    Md5 = s.Item2,
                    Datum = File.GetLastWriteTimeUtc(f.Datei),
                };
            }
            f.Fassung.Version =
                f.Befund.Teile.Count == 1 && !string.IsNullOrEmpty(f.Befund.Teile[0].Version) ? f.Befund.Teile[0].Version : null;
        }

        public static string Id(Fund f, PaketTeil t, int zahl)
        {
            var i = PaketPruefung.Kennung(t, f.Angebot, zahl > 1);
            return i == Bestand.Bild || i == Bestand.Gear ? QuellenWahl.Id("eigen:" + i) : i;
        }

        public static List<PaketTeil> Vorauswahl(Fund f)
        {
            var l = PaketPruefung.Passende(f.Befund, f.Angebot);
            var da = f.Gemerkt?.Teile;
            if (da?.Count > 0)
            {
                var w = l.Where(t => da.Contains(Id(f, t, da.Count)) || da.Contains(Id(f, t, 1))).ToList();
                if (w.Count > 0 && Doppelt(w) == null)
                    return w;
            }
            if (f.Befund.Auswahl && Doppelt(l) != null)
                return new List<PaketTeil>();
            return l.Any(t => !t.Test) ? l.Where(t => !t.Test).ToList() : l;
        }

        public static string Doppelt(IEnumerable<PaketTeil> teile) =>
            teile.SelectMany(t => t.Dateien).GroupBy(d => d.Nach, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1)?.Key;

        public static bool HatDll(PaketTeil t) => t.Art != PaketArt.GearMod && t.Dateien.Any(d => PaketPruefung.IstDll(d.Nach));

        static Dictionary<string, string> Darueber(string spiel, string id)
        {
            var r = Vermerk.Neu();
            if (spiel != null)
                foreach (var x in Bestand.Lesen(spiel).Eintraege.Values)
                foreach (var u in x.Unter.Where(u => u.Value == id))
                    r[u.Key] = x.Name ?? x.Id;
            return r;
        }

        public static List<Ziel> Ziele(Fund f, PaketTeil t, int zahl)
        {
            var id = Id(f, t, zahl);
            var wir =
                f.Spiel == null ? null
                : Bestand.Lesen(f.Spiel).Eintraege.TryGetValue(id, out var e) ? e
                : null;
            var fremd = Einbau
                .Ueberschneidung(f.Spiel, id, t.Dateien.Select(d => d.Nach))
                .ToDictionary(d => d.Datei, StringComparer.OrdinalIgnoreCase);
            var ersetzt = new HashSet<string>(t.Ersetzt, StringComparer.OrdinalIgnoreCase);
            var oben = Darueber(f.Spiel, id);
            return t
                .Dateien.Select(d => new Ziel
                {
                    Nach = d.Nach,
                    Groesse = d.Groesse,
                    Art =
                        oben.ContainsKey(d.Nach) ? Zielart.Unter
                        : wir?.Dateien.ContainsKey(d.Nach) == true ? Zielart.Eigen
                        : fremd.ContainsKey(d.Nach) ? Zielart.Ueber
                        : ersetzt.Contains(d.Nach) ? Zielart.Ersetzt
                        : Zielart.Neu,
                    Wem =
                        oben.TryGetValue(d.Nach, out var ob) ? ob
                        : fremd.TryGetValue(d.Nach, out var w) ? w.Wem
                        : null,
                })
                .ToList();
        }

        public static string Sperre(Fund f, List<PaketTeil> teile)
        {
            if (f.Befund.Teile.Count == 0)
                return f.Befund.Hindernis;
            if (teile.Count == 0)
                return T.X("Such dir aus, was du einbauen willst.", "Pick what you want to install.");
            var d = Doppelt(teile);
            if (d != null)
                return T.X("Diese Teile wollen dieselbe Datei ersetzen: ", "These parts want to replace the same file: ")
                    + d
                    + T.X(". Nimm nur einen davon.", ". Take only one of them.");
            if (teile.Any(t => t.Art == PaketArt.GearMod && (t.Id == Bestand.Bild || t.Id == Bestand.Gear)))
                return T.X(
                    "Dieser Mod gibt sich als SacredBild oder Sacred Gear aus. Den baue ich nicht ein.",
                    "This mod pretends to be SacredBild or Sacred Gear. I will not install it."
                );
            var fest = teile
                .Where(t => t.Art != PaketArt.GearMod)
                .SelectMany(t => Einbau.Ueberschneidung(f.Spiel, Id(f, t, teile.Count), t.Dateien.Select(x => x.Nach)))
                .Where(x => x.Fest)
                .ToList();
            if (fest.Count > 0)
                return Einbau.SperreFest(fest);
            return
                teile.Any(t =>
                    t.Art != PaketArt.GearMod
                    && t.Dateien.Any(x =>
                        x.Nach.Equals("ddraw.dll", StringComparison.OrdinalIgnoreCase)
                        || x.Nach.Equals("version.dll", StringComparison.OrdinalIgnoreCase)
                    )
                ) && SacraAncaria.ImSpiel(f.Spiel).Eingebaut
                ? SacraAncaria.Sperre
                : null;
        }

        public static List<Bedenken> Warnungen(Fund f, List<PaketTeil> teile)
        {
            var l = new List<Bedenken>();
            void Sag(string t, bool ernst = false)
            {
                if (!string.IsNullOrWhiteSpace(t) && l.All(x => x.Text != t))
                    l.Add(new Bedenken { Text = t, Ernst = ernst });
            }
            if (f.Annahme != null && f.Annahme.Urteil != Urteil.Passt)
                Sag(f.Annahme.Text, f.Annahme.Urteil == Urteil.Andere);
            foreach (var t in teile)
            foreach (var w in t.Warnungen.Where(w => !w.StartsWith(PaketPruefung.ErsetztSatz) && w != PaketPruefung.GearSatz))
                Sag(w, HatDll(t) && w == t.Warnungen[0]);
            if (!f.Lokal && !f.Geprueft)
                Sag(
                    T.X(
                        "Die Seite nennt keine Prüfsumme. Ob die Datei genau so vom Autor kommt, lässt sich nicht nachprüfen.",
                        "The page gives no checksum. There is no way to check that the file is exactly what the author published."
                    )
                );
            var da = f.Spiel == null ? new List<Stueck>() : Bestand.Lesen(f.Spiel).Alles(f.Spiel);
            var quellen = Fuer(f.Spiel);
            foreach (var t in teile.Where(t => t.Art == PaketArt.GearMod))
            {
                var s = da.FirstOrDefault(x => x.Id == t.Id);
                if (s != null && !(s.Vermerk?.Quelle ?? "").Equals(f.Eingabe, StringComparison.OrdinalIgnoreCase))
                    Sag(
                        T.X("Tauscht deinen Mod „", "Swaps your mod “")
                            + s.Name
                            + T.X("“ ", "” ")
                            + s.Version
                            + " ("
                            + (Zu(quellen, s) is GemerkteQuelle g ? Herkunft(g.Eingabe) : s.Herkunft)
                            + T.X(") gegen diese Fassung. Mit „Zurück“ holst du ihn wieder.", ") for this version. “Back” brings it back.")
                    );
            }
            if (teile.Any(t => t.Art == PaketArt.GearMod) && f.Spiel != null && Spiel.Info(f.Spiel).Gear == null)
                Sag(T.X("Sacred Gear fehlt noch und wird mit eingebaut.", "Sacred Gear is missing and is installed along with it."));
            foreach (
                var g in teile
                    .Where(t => t.Art != PaketArt.GearMod)
                    .SelectMany(t =>
                    {
                        var ob = Darueber(f.Spiel, Id(f, t, teile.Count));
                        return t.Dateien.Where(d => ob.ContainsKey(d.Nach)).Select(d => new { Datei = d.Nach, Wem = ob[d.Nach] });
                    })
                    .GroupBy(x => x.Wem)
            )
                Sag(
                    "„"
                        + g.Key
                        + T.X("“ liegt bei diesen Dateien darüber: ", "” lies on top of this for: ")
                        + PaketPruefung.Liste(g.Select(x => x.Datei))
                        + T.X(". Die neue Fassung wirkt dort erst, wenn du „", ". There the new version only shows once you remove “")
                        + g.Key
                        + T.X("“ entfernst.", "”.")
                );
            foreach (
                var g in teile
                    .Where(t => t.Art != PaketArt.GearMod)
                    .SelectMany(t => Einbau.Ueberschneidung(f.Spiel, Id(f, t, teile.Count), t.Dateien.Select(x => x.Nach)))
                    .Where(x => !x.Fest)
                    .GroupBy(x => x.Wem)
            )
                Sag(
                    "„"
                        + g.Key
                        + T.X("“ hat schon ersetzt: ", "” already replaced: ")
                        + PaketPruefung.Liste(g.Select(x => x.Datei))
                        + T.X(
                            ". Im Spiel gilt dann diese neue Fassung. Du kannst später jedes von beiden einzeln entfernen, das andere bleibt heil.",
                            ". The game then uses this new version. Later you can remove either one on its own, the other stays intact."
                        )
                );
            if (f.Stand?.Hinweis != null && f.Angebot?.AusQuelltext == true)
                Sag(f.Stand.Hinweis);
            foreach (var w in f.Befund.Warnungen)
                Sag(w);
            return l;
        }

        public static List<Eintrag> Vorbereiten(Fund f, List<PaketTeil> teile, Action<double> fortschritt, CancellationToken ct)
        {
            var s = Sperre(f, teile);
            if (s != null)
                throw new HinweisFehler(s);
            if (f.Sha != null && PaketPruefung.Summen(f.Datei).Item1 != f.Sha)
                throw new HinweisFehler(
                    T.X(
                        "Die Datei hat sich seit der Vorschau geändert. Bitte sieh sie dir noch einmal an.",
                        "The file has changed since the preview. Please look at it again."
                    )
                );
            var q = new Quelle { Eingabe = f.Eingabe, Titel = f.Titel };
            var l = PaketPruefung.InsLager(f.Datei, teile, Lager, f.Angebot, fortschritt, ct);
            for (int i = 0; i < l.Count; i++)
            {
                var a = l[i];
                a.Id = Id(f, teile[i], teile.Count);
                if (a.Art == PaketArt.GearMod)
                    a.Braucht.Add(Bestand.Gear);
                if (string.IsNullOrWhiteSpace(a.Version))
                    a.Version = f.Fassung?.Version ?? f.Fassung?.Datum?.ToLocalTime().ToString("yyyy-MM-dd") ?? "1";
                if (a.Name == null)
                    a.Name = f.Titel;
            }
            return l.Select(a => new Eintrag
                {
                    Angebot = a,
                    Quelle = q,
                    Rufname = teile.Count == 1 ? f.Gemerkt?.Rufname : null,
                })
                .ToList();
        }

        public static GemerkteQuelle Eingebaut(Fund f, List<PaketTeil> teile, List<Eintrag> eingebaut, bool achten)
        {
            GemerkteQuelle g = null;
            var sha = eingebaut[0].Angebot.Sha256;
            if (f.Lokal && eingebaut.Count == 1)
                f.Fassung.Version = eingebaut[0].Angebot.Version;
            EigeneQuellen.Aendern(l =>
            {
                g = l.Merken(f.Eingabe, f.Stand, f.Angebot, Ablage.Kennung(f.Spiel));
                if (f.Lokal)
                {
                    g.Titel = eingebaut.Count == 1 ? eingebaut[0].Angebot.Name : Path.GetFileName(f.Datei);
                    g.Wahl = null;
                    g.Autor = eingebaut.Select(e => e.Angebot.Autor).FirstOrDefault(a => !string.IsNullOrEmpty(a));
                    g.Verbunden = f.IstOrdner && achten;
                    g.Letzte = f.Fassung;
                    EigeneQuellen.Uebernommen(g, f.Fassung, f.IstOrdner ? f.Datei : null, f.Dateistand);
                }
                else
                {
                    g.Modname = eingebaut.Count == 1 && eingebaut[0].Angebot.Art == PaketArt.GearMod ? eingebaut[0].Angebot.Name : null;
                    g.Pause = !achten;
                    EigeneQuellen.Uebernommen(g, f.Fassung);
                }
                if (f.Lokal)
                    g.Pause = false;
                g.Beobachten = false;
                g.Fehler = null;
                g.NurMods = teile.All(t => t.Art == PaketArt.GearMod);
                g.Teile = (g.Teile ?? new List<string>()).Concat(eingebaut.Select(e => e.Id)).Distinct().ToList();
                g.Bekannt = g.Bekannt ?? new Dictionary<string, Fassung>();
                g.Bekannt.Remove(sha);
                while (g.Bekannt.Count > 7)
                    g.Bekannt.Remove(g.Bekannt.Keys.First());
                g.Bekannt[sha] = f.Fassung;
            });
            try
            {
                File.Delete(Path.Combine(Lager, sha + ".zip"));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return g;
        }

        public static GemerkteQuelle Beobachten(Fund f)
        {
            GemerkteQuelle g = null;
            EigeneQuellen.Aendern(l =>
            {
                g = l.Merken(f.Eingabe, f.Stand, f.Angebot, Ablage.Kennung(f.Spiel));
                g.Beobachten = true;
                g.Pause = false;
                if (f.Angebot != null)
                    EigeneQuellen.Uebernommen(g, Fassung.Aus(f.Angebot));
            });
            return g;
        }

        public static void Aendern(GemerkteQuelle g, Action<GemerkteQuelle> tu) =>
            EigeneQuellen.Aendern(l =>
            {
                foreach (var x in l.Liste.Where(x => x.Eingabe == g.Eingabe && x.Wahl == g.Wahl && x.Spiel == g.Spiel))
                    tu(x);
            });

        public static void Vergessen(GemerkteQuelle g) =>
            EigeneQuellen.Aendern(l => l.Liste.RemoveAll(x => x.Eingabe == g.Eingabe && x.Wahl == g.Wahl && x.Spiel == g.Spiel));

        public static async Task Nachsehen(string spiel, IHoler holer, CancellationToken ct, GemerkteQuelle nur = null)
        {
            var l = EigeneQuellen.Lesen();
            var m = l
                .Liste.Where(g => Hier(g, spiel) && !g.Pause && (nur == null || g.Eingabe == nur.Eingabe && g.Wahl == nur.Wahl))
                .ToList();
            if (m.Count == 0)
                return;
            await l.Nachsehen(holer, ct, m).ConfigureAwait(false);
            EigeneQuellen.Eintragen(m);
        }

        public static bool IstNeu(GemerkteQuelle g, Vermerk v)
        {
            if (g.Pause || g.Letzte == null)
                return false;
            Fassung da = null;
            if (v?.PaketSha == null || g.Bekannt == null || !g.Bekannt.TryGetValue(v.PaketSha, out da))
                da = g.Da;
            if (da == null)
                return false;
            return g.Quelle == "ordner"
                ? g.Verbunden && da.Marke != null && g.Letzte.Marke != null && da.Marke != g.Letzte.Marke
                : Versionen.Neuer(g.Letzte.AlsAngebot(), da);
        }

        public static bool VonAlleinMoeglich(GemerkteQuelle g) =>
            g != null
            && !g.Pause
            && !g.Beobachten
            && !g.NurBrowser
            && g.Quelle != "ordner"
            && g.NurMods
            && !string.IsNullOrEmpty(g.Letzte?.Sha256);

        internal static bool VonAllein(GemerkteQuelle g, Stueck s) => VonAlleinMoeglich(g) && s.Art == PaketArt.GearMod;

        public static Eintrag AlsEintrag(GemerkteQuelle g, Stueck s, bool neu)
        {
            var f = neu ? g.Letzte : null;
            var v =
                f == null ? s?.Version
                : string.IsNullOrEmpty(f.Version) || f.Version == s?.Version
                    ? (
                        f.Datum != null && g.Quelle != "ordner"
                            ? T.X("Fassung vom ", "version of ")
                                + f.Datum.Value.ToLocalTime()
                                    .ToString(T.Deutsch ? "dd.MM.yyyy" : "d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture)
                            : T.X("geänderte Dateien", "changed files")
                    )
                : f.Version;
            return new Eintrag
            {
                Rufname = (g.Teile?.Count ?? 0) > 1 && neu ? g.Anzeige : g.Rufname ?? s?.Name ?? g.Anzeige,
                Angebot = new Angebot
                {
                    Id = s?.Id ?? "quelle",
                    Name = s?.Name ?? g.Anzeige,
                    Version = v ?? "",
                    Autor = string.IsNullOrEmpty(s?.Autor) ? g.Autor : s.Autor,
                    Beschreibung = s?.Mod?.Kurz ?? "",
                    Seite = g.Seite,
                    Aenderungen = g.Aenderungen,
                    Art = s?.Art ?? PaketArt.Unbekannt,
                    NurBrowser = g.NurBrowser,
                },
                Quelle = new Quelle { Eingabe = g.Eingabe, Titel = Herkunft(g.Eingabe) },
            };
        }

        internal static List<Neuheit> Neues(string spiel, Einstellung e)
        {
            var l = new List<Neuheit>();
            var alle = Fuer(spiel);
            if (alle.Count == 0)
                return l;
            var da = Bestand.Lesen(spiel).Alles(spiel);
            foreach (var g in alle.Where(g => !g.Pause))
            {
                var teile = Eingebaute(g, alle, da);
                if (teile.Count == 0)
                {
                    if (g.Beobachten && IstNeu(g, null))
                    {
                        var s = new Stueck
                        {
                            Id = "quelle-" + QuellenWahl.Id(g.Eingabe),
                            Name = g.Anzeige,
                            Version = g.Da.Version ?? "",
                            Autor = g.Autor ?? "",
                        };
                        l.Add(
                            new Neuheit
                            {
                                Stueck = s,
                                Eigen = g,
                                Eintrag = AlsEintrag(g, s, true),
                                Regel = Regel.Melden,
                            }
                        );
                    }
                    continue;
                }
                var alt = teile.FirstOrDefault(s => IstNeu(g, s.Vermerk));
                if (alt != null)
                    l.Add(
                        new Neuheit
                        {
                            Stueck = alt,
                            Eigen = g,
                            Eintrag = AlsEintrag(g, alt, true),
                            Regel = e.Fuer(spiel, alt.Id, g.Eingabe),
                        }
                    );
            }
            return l;
        }

        public static bool Unbedenklich(Fund f, List<PaketTeil> teile)
        {
            var g = f.Gemerkt;
            return g?.Teile != null
                && f.Geprueft
                && f.Annahme == null
                && teile.Count > 0
                && !f.Befund.Auswahl
                && f.Befund.Teile.All(t => t.Art == PaketArt.GearMod)
                && teile.All(t => t.Art == PaketArt.GearMod && g.Teile.Contains(t.Id))
                && Sperre(f, teile) == null;
        }

        public static List<Neuheit> Automatisch(
            string spiel,
            Katalog k,
            Holer holer,
            CancellationToken ct,
            IEnumerable<Neuheit> welche,
            bool gewollt = false
        )
        {
            var fertig = new List<Neuheit>();
            foreach (var n in welche.Where(n => n.Eigen != null && (n.VonAllein || gewollt && VonAllein(n.Eigen, n.Stueck))).ToList())
            {
                if (Spiel.Laeuft(spiel))
                    break;
                ct.ThrowIfCancellationRequested();
                using (var f = Neueste(n.Eigen, spiel, holer, ct).GetAwaiter().GetResult())
                {
                    if (f.Angebot?.PaketUrl == null || string.IsNullOrEmpty(f.Angebot.Sha256))
                        continue;
                    Holen(f, holer, null, ct);
                    var teile = Vorauswahl(f);
                    if (!Unbedenklich(f, teile))
                        continue;
                    var w = Vorbereiten(f, teile, null, ct);
                    var p = Einbau.Planen(spiel, k, w);
                    if (p.GehtNicht.Count > 0 || p.Streit.Count > 0 || p.Posten.Any(x => x.Vorher == null))
                        continue;
                    Einbau.Ausfuehren(spiel, p, holer, null, ct, !gewollt);
                    Eingebaut(f, teile, w, true);
                    fertig.Add(n);
                }
            }
            return fertig;
        }

        public static int Befehl(string was, string spiel, string wahl, string teil, bool ja, TextWriter aus)
        {
            var h = new Holer();
            var ct = CancellationToken.None;
            var alt = Fuer(spiel)
                .FirstOrDefault(g =>
                    g.Eingabe.Equals(QuellenWahl.Bereinigen(was), StringComparison.OrdinalIgnoreCase) && (wahl == null || g.Wahl == wahl)
                );
            using (var f = (alt != null ? Neueste(alt, spiel, h, ct) : Lesen(was, spiel, h, ct)).GetAwaiter().GetResult())
            {
                if (f.Liste != null)
                {
                    aus.WriteLine(
                        T.X(
                            "Das ist eine Mod-Liste. Hinzufügen mit: ancaria mods quelle ",
                            "This is a mod list. Add it with: ancaria mods quelle "
                        ) + f.Liste
                    );
                    return 1;
                }
                if (!f.Lokal)
                {
                    if (wahl != null)
                        f.Angebot = f.Stand.Angebote.FirstOrDefault(a => a.Id == wahl);
                    if (f.Angebot == null)
                    {
                        foreach (var a in f.Stand.Angebote)
                            aus.WriteLine("  " + a.Id + "  " + a.Name + " " + a.Version);
                        aus.WriteLine(
                            f.Stand.Angebote.Count == 0
                                ? f.Stand.Hinweis
                                : T.X("Bitte mit --wahl ID eine Datei nennen.", "Please name one file with --wahl ID.")
                        );
                        return 1;
                    }
                    if (f.Angebot.PaketUrl == null)
                    {
                        aus.WriteLine(
                            (
                                f.Stand.Hinweis
                                ?? T.X(
                                    "Diese Datei lädst du selbst im Browser herunter.",
                                    "You download this file yourself in the browser."
                                )
                            )
                                + "  "
                                + f.Angebot.Seite
                        );
                        return 1;
                    }
                    Holen(f, h, null, ct);
                }
                var teile = teil == null ? Vorauswahl(f) : f.Befund.Teile.Where(t => t.Id == teil || t.PfadImPaket == teil).ToList();
                foreach (var t in f.Befund.Teile)
                {
                    aus.WriteLine(
                        (teile.Contains(t) ? "[x] " : "[ ] ")
                            + t.Id
                            + "  "
                            + t.Name
                            + " "
                            + t.Version
                            + "  ("
                            + t.Art
                            + ", "
                            + t.Dateien.Count
                            + T.X(" Dateien, ", " files, ")
                            + Dateien.Groesse(t.Groesse)
                            + ")"
                    );
                    if (t.Art != PaketArt.GearMod)
                        foreach (var z in Ziele(f, t, teile.Count).Take(12))
                            aus.WriteLine("      " + z.Nach + "  " + z.Art + (z.Wem == null ? "" : " " + z.Wem));
                }
                foreach (var w in Warnungen(f, teile))
                    aus.WriteLine((w.Ernst ? "!! " : "!  ") + w.Text);
                var s = Sperre(f, teile);
                if (s != null)
                {
                    aus.WriteLine(s);
                    return 1;
                }
                if (!ja)
                {
                    aus.WriteLine(
                        T.X(
                            "Noch nichts eingebaut. Mit --ja baue ich es so ein.",
                            "Nothing installed yet. Add --ja to install it like this."
                        )
                    );
                    return 1;
                }
                var l = Vorbereiten(f, teile, null, ct);
                var k = Katalog.Laden();
                if (
                    l.Any(e =>
                        e.Angebot.Braucht.Select(Bedarf.Von).Any(b => b != null && Bestand.Lesen(spiel).Alles(spiel).All(x => x.Id != b.Id))
                    )
                )
                    k.Aktualisieren(h, ct).GetAwaiter().GetResult();
                var p = Einbau.Planen(spiel, k, l);
                foreach (var x in p.Posten)
                    x.DarfUeberdecken = x.FremdesErlaubt = true;
                foreach (var x in p.Streit)
                    x.Key.An = false;
                var r = Einbau.Ausfuehren(spiel, p, h);
                Eingebaut(f, teile, l, true);
                foreach (var x in p.Posten)
                    aus.WriteLine("+ " + x.Id + " " + x.Version);
                foreach (var x in r.Hinweise)
                    aus.WriteLine("! " + x);
                return 0;
            }
        }

        static void Aufraeumen()
        {
            if (Directory.Exists(Eingang))
                foreach (var o in Directory.GetDirectories(Eingang))
                    try
                    {
                        if (Directory.GetCreationTimeUtc(o) < DateTime.UtcNow.AddHours(-12))
                            Vorgang.Weg(o);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }
}
