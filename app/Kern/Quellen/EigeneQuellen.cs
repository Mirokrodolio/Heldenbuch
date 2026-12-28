using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class Fassung
    {
        public string Version,
            DateiName,
            Sha256,
            Md5;
        public DateTime? Datum;
        public string Marke;
        public bool AusQuelltext;

        public static Fassung Aus(Angebot a) =>
            new Fassung
            {
                Version = a.Version,
                DateiName = a.DateiName,
                Sha256 = a.Sha256,
                Md5 = a.Md5,
                Datum = a.Datum,
                AusQuelltext = a.AusQuelltext,
            };

        public Angebot AlsAngebot() =>
            new Angebot
            {
                Version = Version,
                DateiName = DateiName,
                Sha256 = Sha256,
                Md5 = Md5,
                Datum = Datum,
                AusQuelltext = AusQuelltext,
            };
    }

    public static class QuellenWahl
    {
        static List<IQuelle> alle;
        public static List<IQuelle> Alle =>
            alle
            ?? (
                alle = typeof(IQuelle)
                    .Assembly.GetTypes()
                    .Where(t => !t.IsAbstract && typeof(IQuelle).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null)
                    .Select(t => (IQuelle)Activator.CreateInstance(t))
                    .OrderBy(q => q.Reihenfolge)
                    .ToList()
            );

        public static string Bereinigen(string e)
        {
            e = (e ?? "").Trim().Trim('"', '<', '>', '\'', '„', '“', '”').Trim();
            var m = Regex.Match(e, @"\Agear-mod-manager:/{0,3}(?:add-index|add|install)/?\?(.*)\z", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                var q = HttpUtility.ParseQueryString(m.Groups[1].Value);
                e = (q["url"] ?? q["index"] ?? "").Trim();
                if (!e.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    e = "";
            }
            return e;
        }

        public static string Id(string roh)
        {
            if (ModInfo.IdGut(roh))
                return roh;
            var s = Regex.Replace(roh.ToLowerInvariant(), "[^a-z0-9_]+", "-").Trim('-');
            return (s.Length > 54 ? s.Substring(0, 54).Trim('-') : s) + "-" + Netz.Kennung(roh).Substring(0, 8);
        }

        public static IQuelle Fuer(string eingabe)
        {
            var e = Bereinigen(eingabe);
            return e == "" ? null : Alle.FirstOrDefault(q => q.Erkennt(e));
        }

        public static IQuelle Nach(string id) => Alle.FirstOrDefault(q => q.Id == id);

        public static async Task<Quellenstand> Lesen(string eingabe, string etag, IHoler holer, CancellationToken ct)
        {
            var e = Bereinigen(eingabe);
            var q = Fuer(e)
                ?? throw new HinweisFehler(
                    e == ""
                        ? T.X("Füge einen Link oder einen Ordner ein.", "Paste a link or a folder.")
                        : T.X(
                            "Damit kann die Zentrale nichts anfangen. Es gehen Links zu GitHub, Nexus Mods und ModDB, ein Ordner oder eine Paketdatei.",
                            "This program does not know that. Links to GitHub, Nexus Mods and ModDB work, and so do a folder or a package file."
                        )
                );
            return await q.Lesen(e, etag, holer, ct).ConfigureAwait(false);
        }

        public static IHoler NeuerHoler()
        {
            var t = typeof(IHoler)
                .Assembly.GetTypes()
                .FirstOrDefault(x =>
                    !x.IsAbstract && typeof(IHoler).IsAssignableFrom(x) && x.IsPublic && x.GetConstructor(Type.EmptyTypes) != null
                );
            return t == null ? null : (IHoler)Activator.CreateInstance(t);
        }
    }

    static class Netz
    {
        public static async Task<Antwort> Holen(IHoler h, string url, string etag, long max, CancellationToken ct)
        {
            if (h == null)
                throw new HinweisFehler(T.X("Dafür wird eine Internetverbindung gebraucht.", "This needs an internet connection."));
            try
            {
                return await h.Holen(url, etag, max, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (HinweisFehler e) when (Status(e) >= 400)
            {
                return new Antwort
                {
                    Status = Status(e),
                    EndUrl = url,
                    Daten = new byte[0],
                };
            }
            catch (HinweisFehler)
            {
                throw;
            }
            catch (Exception e)
                when (e.GetType().Name == "HttpRequestException" || e is WebException || e is IOException || e is OperationCanceledException
                )
            {
                throw new HinweisFehler(
                    T.X("Keine Verbindung zu ", "No connection to ")
                        + new Uri(url).Host
                        + T.X(". Die Zentrale versucht es später wieder.", ". This program will try again later."),
                    e
                );
            }
        }

        static int Status(Exception e) => e.GetType().GetField("Status")?.GetValue(e) is int s ? s : 0;

        public static string Text(Antwort a) => Dateien.Klartext(a.Daten ?? new byte[0]);

        public static string Klar(string html, int max = 4000)
        {
            html = html ?? "";
            if (html.Length > 40000)
                html = html.Substring(0, 40000);
            var t = Regex.Replace(html, @"(?is)<(script|style)\b.*?</\1>", "");
            t = Regex.Replace(t, @"(?i)<br\s*/?>|</(p|h\d|li|ul|div|tr)>", "\n");
            t = Regex.Replace(t, @"(?i)<li\b[^>]*>", "- ");
            t = WebUtility.HtmlDecode(Regex.Replace(t, "<[^>]*>", ""));
            t = Regex.Replace(Regex.Replace(Regex.Replace(t, @"[^\S\n]+", " "), @" ?\n ?", "\n"), @"\n{3,}", "\n\n");
            t = Regex.Replace(t, @"[\p{Cc}\p{Cf}-[\n]]", "").Trim();
            return t.Length <= max ? t : t.Substring(0, max) + "…";
        }

        public static string Zeile(string html, int max = 300) => Regex.Replace(Klar(html, max), @"\s+", " ");

        public static DateTime? Zeit(string s) =>
            DateTimeOffset.TryParse(
                s,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal,
                out var d
            )
                ? d.UtcDateTime
                : (DateTime?)null;

        public static string Kennung(params object[] werte) =>
            Dateien
                .Sha(
                    System.Text.Encoding.UTF8.GetBytes(
                        string.Join(
                            "\n",
                            werte.Select(w =>
                                w is DateTime d ? d.ToString("o") : Convert.ToString(w, System.Globalization.CultureInfo.InvariantCulture)
                            )
                        )
                    )
                )
                .Substring(0, 24);
    }

    public sealed class GemerkteQuelle
    {
        public string Eingabe,
            Quelle,
            Titel,
            Wahl,
            Etag,
            Fehler,
            Hinweis;
        public DateTime? Geprueft;
        public bool Verbunden = true;

        public Fassung Da;

        public Fassung Neu;
        public string NeuName,
            Seite;
        public bool NurBrowser;

        public Dictionary<string, string> Dateien;

        public string Spiel;
        public string Rufname;
        public string Autor,
            Aenderungen;

        public bool Pause;
        public bool Beobachten;
        public bool NurMods;
        public Fassung Letzte;
        public Dictionary<string, Fassung> Bekannt;
        public List<string> Teile;

        public string Modname { get; set; }
        public string Vorgabe => new[] { Modname, Titel, Eingabe }.First(x => !string.IsNullOrWhiteSpace(x));
        public string Anzeige => string.IsNullOrWhiteSpace(Rufname) ? Vorgabe : Rufname;
    }

    public sealed class EigeneQuellen
    {
        public List<GemerkteQuelle> Liste = new List<GemerkteQuelle>();
        static string Pfad => Path.Combine(Ablage.Einstellungen, "eigene-quellen.json");

        public static EigeneQuellen Lesen()
        {
            if (!File.Exists(Pfad))
                return new EigeneQuellen();
            var t = Startzentrale.Dateien.TextLesen(Pfad);
            try
            {
                var l = Js.Als<EigeneQuellen>(t) ?? new EigeneQuellen();
                l.Liste = (l.Liste ?? new List<GemerkteQuelle>()).Where(x => x != null && !string.IsNullOrWhiteSpace(x.Eingabe)).ToList();
                return l;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is FormatException)
            {
                File.Copy(Pfad, Pfad + ".kaputt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true);
                return new EigeneQuellen();
            }
        }

        public void Schreiben() => Startzentrale.Dateien.Schreiben(Pfad, Js.Schreiben(this));

        static readonly object Riegel = new object();

        public static EigeneQuellen Aendern(Action<EigeneQuellen> tu)
        {
            lock (Riegel)
            {
                var l = Lesen();
                tu(l);
                l.Schreiben();
                return l;
            }
        }

        public static void Eintragen(IEnumerable<GemerkteQuelle> gesehen) =>
            Aendern(l =>
            {
                foreach (var n in gesehen)
                {
                    var g = l.Liste.FirstOrDefault(x => x.Eingabe == n.Eingabe && x.Wahl == n.Wahl && x.Spiel == n.Spiel)
                        ?? l.Liste.FirstOrDefault(x => x.Eingabe == n.Eingabe && x.Wahl == null && x.Spiel == n.Spiel);
                    if (g == null)
                        continue;
                    g.Etag = n.Etag;
                    g.Fehler = n.Fehler;
                    g.Hinweis = n.Hinweis;
                    g.Geprueft = n.Geprueft;
                    g.Titel = n.Titel;
                    g.Wahl = n.Wahl;
                    g.Seite = n.Seite;
                    g.NurBrowser = n.NurBrowser;
                    g.Neu = n.Neu;
                    g.NeuName = n.NeuName;
                    g.Letzte = n.Letzte;
                    g.Autor = n.Autor;
                    g.Aenderungen = n.Aenderungen;
                }
            });

        public GemerkteQuelle Suchen(string eingabe, string wahl = null)
        {
            var e = QuellenWahl.Bereinigen(eingabe);
            return Liste.FirstOrDefault(x => x.Eingabe.Equals(e, StringComparison.OrdinalIgnoreCase) && (wahl == null || x.Wahl == wahl));
        }

        public GemerkteQuelle Merken(string eingabe, Quellenstand stand, Angebot angebot, string spiel = null)
        {
            var e = QuellenWahl.Bereinigen(eingabe);
            var g = Liste.FirstOrDefault(x =>
                x.Spiel == spiel
                && x.Eingabe.Equals(e, StringComparison.OrdinalIgnoreCase)
                && (x.Wahl == null || angebot == null || x.Wahl == angebot.Id)
            );
            if (g == null)
                Liste.Add(g = new GemerkteQuelle { Eingabe = e, Spiel = spiel });
            g.Quelle = QuellenWahl.Fuer(e)?.Id;
            g.Titel = angebot?.Name ?? stand?.Titel ?? e;
            g.Seite = angebot?.Seite;
            g.NurBrowser = angebot?.NurBrowser == true;
            if (angebot != null)
                g.Wahl = angebot.Id;
            g.Etag = stand?.Etag;
            g.Geprueft = DateTime.UtcNow;
            g.Hinweis = stand?.Hinweis;
            g.Autor = angebot?.Autor;
            g.Aenderungen = angebot?.Aenderungen;
            if (angebot != null)
                g.Letzte = Fassung.Aus(angebot);
            return g;
        }

        public static void Uebernommen(GemerkteQuelle g, Fassung da, string ordner = null, Dictionary<string, string> stand = null)
        {
            g.Da = da;
            if (
                g.Neu != null
                && !Versionen.Neuer(
                    new Angebot
                    {
                        Version = g.Neu.Version,
                        Datum = g.Neu.Datum,
                        Sha256 = g.Neu.Sha256,
                        Md5 = g.Neu.Md5,
                    },
                    da
                )
            )
            {
                g.Neu = null;
                g.NeuName = null;
            }
            if (ordner != null && Directory.Exists(ordner))
            {
                g.Dateien = stand ?? Ordner.Stand(ordner);
                g.Neu = null;
                g.NeuName = null;
                g.Etag = Ordner.Kennzeichen(g.Dateien);
            }
        }

        public async Task<List<GemerkteQuelle>> Nachsehen(IHoler holer, CancellationToken ct, IEnumerable<GemerkteQuelle> nur = null)
        {
            var l = (nur ?? Liste).Where(g => !g.Pause).ToList();
            using (var tor = new SemaphoreSlim(3))
                await Task.WhenAll(
                        l.Select(async g =>
                        {
                            await tor.WaitAsync(ct).ConfigureAwait(false);
                            try
                            {
                                await Eine(g, holer, ct).ConfigureAwait(false);
                            }
                            finally
                            {
                                tor.Release();
                            }
                        })
                    )
                    .ConfigureAwait(false);
            return l.Where(g => g.Neu != null).ToList();
        }

        static async Task Eine(GemerkteQuelle g, IHoler holer, CancellationToken ct)
        {
            try
            {
                if (g.Quelle == "ordner" && !g.Verbunden)
                    return;
                var s = await QuellenWahl.Lesen(g.Eingabe, g.Etag, holer, ct).ConfigureAwait(false);
                g.Fehler = null;
                g.Geprueft = DateTime.UtcNow;
                if (s.Unveraendert)
                    return;
                g.Etag = s.Etag;
                g.Hinweis = s.Hinweis;
                if (g.Quelle == "ordner" && g.Letzte != null)
                    g.Letzte.Marke = s.Etag;
                var a = s.Angebote.FirstOrDefault(x => x.Id == g.Wahl) ?? (g.Wahl == null && s.Angebote.Count == 1 ? s.Angebote[0] : null);
                if (a == null)
                {
                    if (s.Angebote.Count > 0 && g.Wahl != null)
                        g.Hinweis = T.X(
                            "Die gewählte Datei gibt es dort nicht mehr. Sieh dir die Seite an und wähle neu.",
                            "The chosen file is no longer there. Look at the page and pick again."
                        );
                    return;
                }
                g.Wahl = a.Id;
                g.Titel = a.Name;
                g.Seite = a.Seite;
                g.NurBrowser = a.NurBrowser;
                g.Autor = a.Autor;
                g.Aenderungen = a.Aenderungen;
                g.Letzte = Fassung.Aus(a);
                if (g.Quelle == "ordner")
                    g.Letzte.Marke = s.Etag;
                var neu =
                    g.Quelle == "ordner"
                        ? g.Dateien != null && !Ordner.Vergleichen(g.Dateien, Ordner.Stand(g.Eingabe)).Gleich
                        : Versionen.Neuer(a, g.Da);
                g.Neu = neu ? Fassung.Aus(a) : null;
                g.NeuName = neu ? a.Name : null;
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
            {
                g.Fehler = e.Message;
            }
        }
    }

    public enum Urteil
    {
        Passt,
        Unklar,
        Andere,
    }

    public sealed class AnnahmeErgebnis
    {
        public Urteil Urteil;
        public string Text;
        public Fassung Fassung;
    }

    public static class Annahme
    {
        static readonly Regex NexusName = new Regex(@"-(\d{1,7})-([0-9A-Za-z-]+?)-(\d{10})\.(zip|7z|rar)\z", RegexOptions.IgnoreCase);

        static string Ohne(string n) =>
            Regex
                .Replace(Path.GetFileName(n ?? ""), @"\s?\(\d{1,3}\)(?=\.[^.]+\z)", "")
                .Replace('+', ' ')
                .Replace('_', ' ')
                .ToLowerInvariant();

        public static AnnahmeErgebnis Pruefen(Angebot a, string datei)
        {
            var s = PaketPruefung.Summen(datei);
            var name = Path.GetFileName(datei);
            var f = new Fassung
            {
                DateiName = name,
                Sha256 = s.Item1,
                Md5 = s.Item2,
                Version = a?.Version,
                Datum = a?.Datum,
            };
            if (a == null)
            {
                f.Version = Versionen.AusText(name);
                f.Datum = File.GetLastWriteTimeUtc(datei);
                return new AnnahmeErgebnis
                {
                    Urteil = Urteil.Unklar,
                    Fassung = f,
                    Text = T.X(
                        "Die Seite war nicht lesbar. Ob das die neueste Fassung ist, lässt sich nicht sagen.",
                        "The page could not be read. There is no telling whether this is the newest version."
                    ),
                };
            }
            foreach (var x in new[] { a }.Concat(a.Aeltere))
            {
                bool alt = x != a,
                    summe =
                        !string.IsNullOrEmpty(x.Md5) && x.Md5.Equals(s.Item2, StringComparison.OrdinalIgnoreCase)
                        || !string.IsNullOrEmpty(x.Sha256) && x.Sha256.Equals(s.Item1, StringComparison.OrdinalIgnoreCase),
                    gleich =
                        !string.IsNullOrEmpty(x.DateiName)
                        && Ohne(x.DateiName) == Ohne(name)
                        && (x.DateiGroesse == 0 || x.DateiGroesse == new FileInfo(datei).Length);
                if (!summe && (!gleich || !string.IsNullOrEmpty(x.Md5) || !string.IsNullOrEmpty(x.Sha256)))
                    continue;
                f.Version = x.Version;
                f.Datum = x.Datum;
                return new AnnahmeErgebnis
                {
                    Urteil = Urteil.Passt,
                    Fassung = f,
                    Text = alt
                        ? T.X(
                            "Das ist die ältere Fassung " + x.Version + ". Neuer ist " + a.Version + ".",
                            "This is the older version " + x.Version + ". " + a.Version + " is newer."
                        )
                        : T.X("Das ist die Datei von der Seite.", "This is the file from the page."),
                };
            }
            var m = NexusName.Match(Regex.Replace(name, @"\s?\(\d{1,3}\)(?=\.[^.]+\z)", ""));
            var nr = Regex.Match(a.Seite ?? "", @"nexusmods\.com/sacred/mods/(\d+)");
            f.Version = Versionen.AusText(name);
            f.Datum = File.GetLastWriteTimeUtc(datei);
            if (m.Success && nr.Success)
            {
                f.Version = m.Groups[2].Value.Replace('-', '.');
                f.Datum = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(long.Parse(m.Groups[3].Value));
                if (m.Groups[1].Value == nr.Groups[1].Value)
                    return new AnnahmeErgebnis
                    {
                        Urteil = Urteil.Passt,
                        Fassung = f,
                        Text = T.X(
                            "Das ist eine Datei von dieser Seite, Fassung " + f.Version + ".",
                            "This is a file from that page, version " + f.Version + "."
                        ),
                    };
                return new AnnahmeErgebnis
                {
                    Urteil = Urteil.Andere,
                    Fassung = f,
                    Text = T.X(
                        "Diese Datei gehört zu einer anderen Seite auf Nexus Mods.",
                        "This file belongs to another page on Nexus Mods."
                    ),
                };
            }
            bool geprueft = !string.IsNullOrEmpty(a.Md5) || !string.IsNullOrEmpty(a.Sha256);
            return new AnnahmeErgebnis
            {
                Urteil = geprueft ? Urteil.Andere : Urteil.Unklar,
                Fassung = f,
                Text = geprueft
                    ? T.X(
                        "Das ist nicht die Datei, die auf der Seite steht. Vielleicht eine ältere Fassung oder etwas anderes.",
                        "This is not the file shown on the page. It may be an older version or something else."
                    )
                    : T.X(
                        "Ob diese Datei zum Link gehört, lässt sich nicht sicher sagen.",
                        "There is no sure way to tell whether this file belongs to the link."
                    ),
            };
        }
    }
}
