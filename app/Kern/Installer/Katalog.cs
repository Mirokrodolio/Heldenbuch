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
    public enum Regel
    {
        Melden,
        Automatisch,
        Behalten,
    }

    public sealed class Einstellung
    {
        public bool BeimStart { get; set; } = true;

        public bool GleichAn { get; set; } = true;

        public Dictionary<string, string> Regeln { get; set; } = new Dictionary<string, string>();

        public List<string> Quellen { get; set; } = new List<string>();
        static string Pfad => Path.Combine(Ablage.Einstellungen, "installer.json");
        static readonly object Riegel = new object();

        public static Einstellung Lesen()
        {
            try
            {
                if (File.Exists(Pfad))
                {
                    var e = Js.Als<Einstellung>(Dateien.TextLesen(Pfad));
                    if (e != null)
                    {
                        e.Regeln = e.Regeln ?? new Dictionary<string, string>();
                        e.Quellen = (e.Quellen ?? new List<string>()).Where(q => !string.IsNullOrWhiteSpace(q)).ToList();
                        return e;
                    }
                }
            }
            catch (Exception e)
                when (e is IOException
                    || e is ArgumentException
                    || e is InvalidOperationException
                    || e is FormatException
                    || e is UnauthorizedAccessException
                ) { }
            return new Einstellung();
        }

        public static Einstellung Aendern(Action<Einstellung> tu)
        {
            lock (Riegel)
            {
                if (File.Exists(Pfad))
                {
                    var t = Dateien.TextLesen(Pfad);
                    try
                    {
                        if (Js.Als<Einstellung>(t) == null)
                            throw new FormatException();
                    }
                    catch (Exception x) when (x is ArgumentException || x is InvalidOperationException || x is FormatException)
                    {
                        File.Copy(Pfad, Pfad + ".kaputt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true);
                    }
                }
                var e = Lesen();
                tu(e);
                Dateien.Schreiben(Pfad, Js.Schreiben(e));
                return e;
            }
        }

        static string Mod(string spiel, string id) => "mod|" + Ablage.Kennung(spiel) + "|" + id;

        static Regel? Von(string s) =>
            s == "automatisch" ? Regel.Automatisch
            : s == "behalten" ? Regel.Behalten
            : s == "melden" ? Regel.Melden
            : (Regel?)null;

        public Regel? ModRegel(string spiel, string id) => Regeln.TryGetValue(Mod(spiel, id), out var r) ? Von(r) : null;

        public Regel QuellenRegel(string quelle) =>
            quelle != null && Regeln.TryGetValue("quelle|" + quelle, out var r) ? Von(r) ?? Regel.Melden : Regel.Melden;

        public Regel Fuer(string spiel, string id, string quelle) => ModRegel(spiel, id) ?? QuellenRegel(quelle);

        public void Setzen(string spiel, string id, Regel? r)
        {
            if (r == null)
                Regeln.Remove(Mod(spiel, id));
            else
                Regeln[Mod(spiel, id)] = r.ToString().ToLowerInvariant();
        }

        public void QuelleSetzen(string quelle, Regel r)
        {
            if (r == Regel.Melden)
                Regeln.Remove("quelle|" + quelle);
            else
                Regeln["quelle|" + quelle] = r.ToString().ToLowerInvariant();
        }
    }

    public sealed class Eintrag
    {
        public Angebot Angebot;
        public Quelle Quelle;
        public string Id => Angebot.Id;

        public string Ordner;
        public string Rufname;
        public string Name =>
            Rufname
            ?? ModTexte.Name(Id)
            ?? (
                Id == Bestand.Bild ? "SacredBild"
                : Id == Bestand.Gear ? "Sacred Gear"
                : Halb(Angebot.Name ?? Id)
            );
        public string Kurz =>
            ModTexte.Kurz(Id)
            ?? (
                Id == Bestand.Bild
                    ? T.X(
                        "Hohe Auflösung und ein ruhiger Lauf. Grundlage für fast alles andere.",
                        "High resolution and a smooth game. The base for almost everything else."
                    )
                : Id == Bestand.Gear
                    ? T.X("Lädt die Mods. Im Spiel öffnet F11 das Mod-Fenster.", "Loads the mods. In the game F11 opens the mod window.")
                : Halb(Angebot.Beschreibung ?? "")
            );
        public string Gruppe => Id == Bestand.Bild || Id == Bestand.Gear ? "basis" : ModTexte.Gruppe(Id);

        string Halb(string s)
        {
            int i = Id.StartsWith("ancaria-") ? s.IndexOf(" / ", StringComparison.Ordinal) : -1;
            return i < 0 ? s : T.X(s.Substring(0, i), s.Substring(i + 3)).Trim();
        }
    }

    public sealed class Quelle
    {
        public string Eingabe,
            Titel,
            Hinweis,
            Fehler;
        public bool Fest,
            Neben;
        public DateTime? Gelesen;
        public const string Beilage = "beilage";
        internal Quellenstand Stand;
    }

    public sealed class Katalog
    {
        public static Func<IEnumerable<KeyValuePair<Quelle, List<Angebot>>>> Weitere;
        public readonly List<Quelle> Quellen = new List<Quelle>();
        List<Eintrag> alle;
        static string Ort => Path.Combine(Ablage.Einstellungen, "Katalog");

        sealed class Ablagestand
        {
            public string Eingabe { get; set; }
            public string Etag { get; set; }
            public string Zeit { get; set; }
            public string Titel { get; set; }
            public string Hinweis { get; set; }
            public bool Englisch { get; set; }
            public List<Angebot> Angebote { get; set; }
        }

        static string Datei(string eingabe, string endung = ".json") =>
            Path.Combine(Ort, Dateien.Sha(System.Text.Encoding.UTF8.GetBytes(eingabe)).Substring(0, 20) + endung);

        public static Katalog Laden()
        {
            var k = new Katalog();
            k.Quellen.Add(
                new Quelle
                {
                    Eingabe = GearListe.Bild,
                    Titel = T.X("SacredBild und Sacred Gear", "SacredBild and Sacred Gear"),
                    Fest = true,
                }
            );
            k.Quellen.Add(
                new Quelle
                {
                    Eingabe = GearListe.Mods,
                    Titel = T.X("Gear-Mods von kirides", "Gear mods by kirides"),
                    Fest = true,
                }
            );
            k.Quellen.Add(
                new Quelle
                {
                    Eingabe = GearListe.Reborn,
                    Titel = "Sacred ReBorn HD",
                    Fest = true,
                    Neben = true,
                }
            );
            foreach (var q in Einstellung.Lesen().Quellen)
                if (k.Quellen.All(x => !x.Eingabe.Equals(q, StringComparison.OrdinalIgnoreCase)))
                    k.Quellen.Add(new Quelle { Eingabe = q, Titel = q });
            foreach (var q in k.Quellen)
                k.AusSpeicher(q);
            k.Quellen.Add(
                new Quelle
                {
                    Eingabe = Quelle.Beilage,
                    Titel = T.X("Ancaria-Werkstatt (liegt bei)", "Ancaria-Werkstatt (included)"),
                    Fest = true,
                    Gelesen = DateTime.Now,
                }
            );
            return k;
        }

        void AusSpeicher(Quelle q)
        {
            try
            {
                var p = Datei(q.Eingabe);
                if (!File.Exists(p))
                    return;
                var a = Js.Als<Ablagestand>(Dateien.TextLesen(p));
                if (a?.Angebote == null)
                    return;
                q.Stand = new Quellenstand
                {
                    Etag = a.Etag,
                    Titel = a.Titel,
                    Hinweis = a.Hinweis,
                    Angebote = a.Angebote.Where(x => x?.Id != null).ToList(),
                };
                foreach (var x in q.Stand.Angebote)
                {
                    x.Braucht = x.Braucht ?? new List<string>();
                    x.Empfohlen = x.Empfohlen ?? new List<string>();
                    x.Unvertraeglich = x.Unvertraeglich ?? new List<string>();
                    x.Aeltere = x.Aeltere ?? new List<Angebot>();
                }
                q.Hinweis = a.Englisch == !T.Deutsch ? a.Hinweis : null;
                if (!q.Fest && !string.IsNullOrEmpty(a.Titel))
                    q.Titel = a.Titel;
                if (
                    DateTime.TryParse(
                        a.Zeit,
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.RoundtripKind,
                        out var z
                    )
                )
                    q.Gelesen = z.ToLocalTime();
            }
            catch (Exception e)
                when (e is IOException
                    || e is ArgumentException
                    || e is InvalidOperationException
                    || e is FormatException
                    || e is UnauthorizedAccessException
                ) { }
        }

        public async Task<bool> Aktualisieren(IHoler holer, CancellationToken ct, string nur = null)
        {
            bool eine = false;
            await Task.WhenAll(
                    Quellen
                        .Where(q => q.Eingabe != Quelle.Beilage && (nur == null || q.Eingabe == nur))
                        .Select(async q =>
                        {
                            try
                            {
                                var s = await new GearListe().Lesen(q.Eingabe, q.Stand?.Etag, holer, ct).ConfigureAwait(false);
                                q.Fehler = null;
                                q.Gelesen = DateTime.Now;
                                if (s.Unveraendert && q.Stand != null)
                                {
                                    eine = true;
                                    Merken(q);
                                    return;
                                }
                                if (s.Unveraendert)
                                    throw new HinweisFehler(T.X("Die Quelle hat nichts geliefert.", "The source delivered nothing."));
                                q.Stand = s;
                                q.Hinweis = s.Hinweis;
                                if (!q.Fest && !string.IsNullOrEmpty(s.Titel))
                                    q.Titel = s.Titel;
                                eine = true;
                                Merken(q);
                            }
                            catch (HinweisFehler e)
                            {
                                q.Fehler = e.Message;
                            }
                            catch (Exception e)
                                when (e is IOException
                                    || e is UnauthorizedAccessException
                                    || e is ArgumentException
                                    || e is FormatException
                                    || e is InvalidOperationException
                                )
                            {
                                q.Fehler = e.Message;
                            }
                        })
                )
                .ConfigureAwait(false);
            alle = null;
            return eine;
        }

        static void Merken(Quelle q)
        {
            try
            {
                Dateien.Schreiben(
                    Datei(q.Eingabe),
                    Js.Schreiben(
                        new Ablagestand
                        {
                            Eingabe = q.Eingabe,
                            Etag = q.Stand.Etag,
                            Zeit = DateTime.UtcNow.ToString("o"),
                            Titel = q.Stand.Titel,
                            Hinweis = q.Hinweis,
                            Englisch = !T.Deutsch,
                            Angebote = q.Stand.Angebote,
                        }
                    )
                );
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        static bool Grundlage(string id) =>
            id.Equals(Bestand.Bild, StringComparison.OrdinalIgnoreCase) || id.Equals(Bestand.Gear, StringComparison.OrdinalIgnoreCase);

        public List<Eintrag> Alle
        {
            get
            {
                var fertig = alle;
                if (fertig != null)
                    return fertig;
                var l = new List<Eintrag>();
                foreach (var q in Quellen.OrderBy(q => q.Fest ? 0 : 1))
                    if (q.Eingabe == Quelle.Beilage)
                        l.AddRange(Beilagen(q));
                    else if (q.Stand != null)
                        l.AddRange(
                            q.Stand.Angebote.Where(a => q.Fest || !Grundlage(a.Id)).Select(a => new Eintrag { Angebot = a, Quelle = q })
                        );
                if (Weitere != null)
                    foreach (var x in Weitere())
                        if (x.Value != null)
                            l.AddRange(
                                x.Value.Where(a => a?.Id != null && !Grundlage(a.Id))
                                    .Select(a => new Eintrag { Angebot = a, Quelle = x.Key })
                            );
                return alle = l;
            }
        }
        public IEnumerable<Eintrag> Beste => Alle.GroupBy(e => e.Id).Select(g => g.First());

        static IEnumerable<Eintrag> Beilagen(Quelle q)
        {
            var o = ModEinbau.Quelle();
            return o == null
                ? Enumerable.Empty<Eintrag>()
                : ModListe
                    .Lesen(o)
                    .Where(m => !m.Test && !m.Kaputt)
                    .Select(m => new Eintrag
                    {
                        Quelle = q,
                        Ordner = m.Pfad,
                        Angebot = new Angebot
                        {
                            Id = m.Id,
                            Name = m.Name,
                            Version = m.Version,
                            Autor = m.Autor,
                            Beschreibung = m.Text,
                            Art = PaketArt.GearMod,
                            Braucht = m.Braucht.Concat(new[] { Bestand.Gear }).ToList(),
                            Unvertraeglich = m.VertraegtNicht,
                            PfadImPaket = m.Ordner,
                        },
                    });
        }

        public Eintrag Suche(string id, string quelle = null) =>
            Alle.FirstOrDefault(e => e.Id == id && (quelle == null || e.Quelle.Eingabe == quelle));

        public Eintrag Update(Stueck s)
        {
            var q = s.Vermerk?.Quelle;
            if (q != null)
                return Suche(s.Id, q);
            return Alle.FirstOrDefault(e => e.Id == s.Id && e.Quelle.Fest);
        }

        const long BildMax = 6 << 20;

        static bool Zuviel(byte[] d, bool png)
        {
            int B(int i) => d[i] << 8 | d[i + 1];
            long w = 0,
                h = 0;
            if (png)
            {
                w = (long)B(16) << 16 | (uint)B(18);
                h = (long)B(20) << 16 | (uint)B(22);
            }
            else
                for (int i = 2; i + 9 < d.Length && d[i] == 0xFF; i += 2 + B(i + 2))
                {
                    int m = d[i + 1];
                    if (m >= 0xC0 && m <= 0xCF && m != 0xC4 && m != 0xC8 && m != 0xCC)
                    {
                        h = B(i + 5);
                        w = B(i + 7);
                        break;
                    }
                    if (B(i + 2) < 2)
                        break;
                }
            return w <= 0 || h <= 0 || w > 20000 || h > 20000 || w * h > 40000000;
        }

        public static string Bild(string url)
        {
            if (url == null)
                return null;
            var p = Datei(url, ".bild");
            return File.Exists(p) ? p : null;
        }

        public static async Task<string> BildHolen(string url, IHoler holer, CancellationToken ct)
        {
            var da = Bild(url);
            if (da != null || !Holer.Gut(url))
                return da;
            try
            {
                var a = await holer.Holen(url, null, BildMax, ct).ConfigureAwait(false);
                var d = a.Daten;
                bool png = d != null && d.Length > 100 && d[0] == 0x89 && d[1] == 0x50,
                    jpg = d != null && d.Length > 100 && d[0] == 0xFF && d[1] == 0xD8;
                if (!png && !jpg || Zuviel(d, png))
                    return null;
                Dateien.Schreiben(Datei(url, ".bild"), d);
                return Bild(url);
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public sealed class Neuerung
        {
            public string Version,
                Datum;
            public List<string> Punkte = new List<string>();
        }

        public static async Task<List<Neuerung>> Neues(Eintrag e, string von, string bis, IHoler holer, CancellationToken ct)
        {
            var t = e?.Angebot.Aenderungen;
            if (string.IsNullOrWhiteSpace(t))
                return new List<Neuerung>();
            if (Holer.Gut(t.Trim()))
            {
                var p = Datei(t.Trim(), ".md");
                if (File.Exists(p))
                    t = Dateien.TextLesen(p);
                else
                {
                    if (holer == null)
                        return new List<Neuerung>();
                    try
                    {
                        var a = await holer.Holen(t.Trim(), null, 1 << 20, ct).ConfigureAwait(false);
                        if (a.Daten == null)
                            return new List<Neuerung>();
                        Dateien.Schreiben(p, a.Daten);
                        t = Dateien.Klartext(a.Daten);
                    }
                    catch (Exception x) when (x is HinweisFehler || x is IOException || x is UnauthorizedAccessException)
                    {
                        return new List<Neuerung>();
                    }
                }
            }
            return Zerlegen(t, von, bis);
        }

        public static List<Neuerung> Zerlegen(string t, string von, string bis)
        {
            var l = new List<Neuerung>();
            Neuerung n = null;
            bool ohne = !Regex.IsMatch(t, @"(?m)^#{1,4}\s*\[?v?\d+(\.\d+)+");
            if (ohne)
                l.Add(n = new Neuerung { Version = bis });
            foreach (var roh in t.Replace("\r", "").Split('\n').Take(5000))
            {
                var z = (roh.Length > 2000 ? roh.Substring(0, 2000) : roh).TrimEnd();
                var k = Regex.Match(z, @"^#{1,4}\s*\[?v?(\d+(?:\.\d+)+[\w.-]*)\]?\s*(?:[-(]\s*([\d.\-/]+)\)?)?");
                if (k.Success && !ohne)
                {
                    n = new Neuerung { Version = k.Groups[1].Value, Datum = k.Groups[2].Value };
                    l.Add(n);
                    continue;
                }
                if (n == null || z.Trim().Length == 0 || z.StartsWith("#") || Regex.IsMatch(z, @"^\s*(---|\*\*\*|```|<|!\[)"))
                    continue;
                var p = Regex.Match(z, @"^\s*(?:[-*+]|\d+\.)\s+(.*)$");
                if (p.Success || n.Punkte.Count == 0 || !char.IsWhiteSpace(z[0]))
                    n.Punkte.Add(Schlicht(p.Success ? p.Groups[1].Value : z));
                else if (n.Punkte[n.Punkte.Count - 1].Length < 2000)
                    n.Punkte[n.Punkte.Count - 1] += " " + Schlicht(z);
            }
            return l.Where(x =>
                    x.Punkte.Count > 0
                    && (
                        ohne
                        || (string.IsNullOrEmpty(von) || ModListe.Vergleiche(x.Version, von) > 0)
                            && (string.IsNullOrEmpty(bis) || ModListe.Vergleiche(x.Version, bis) <= 0)
                    )
                )
                .Take(40)
                .ToList();
        }

        static string Schlicht(string s)
        {
            s = Regex.Replace(s, @"!\[[^\]]*\]\([^)]*\)", "");
            s = Regex.Replace(s, @"\[([^\]]+)\]\([^)]*\)", "$1");
            s = Regex.Replace(s, @"<[^>]{1,200}>", "");
            s = Regex.Replace(s, @"(\*\*|__|`)", "");
            s = Regex.Replace(s, @"(?<!\w)[*_](\S(?:[^*_]*\S)?)[*_](?!\w)", "$1");
            s = Regex.Replace(s, @"\p{C}+", " ").Trim();
            return s.Length > 600 ? s.Substring(0, 600) + "…" : s;
        }
    }

    public static class Paketlager
    {
        public const long Hoechstens = 300L << 20;
        const long Platz = 400L << 20;
        static string Ort => Path.Combine(Ablage.Einstellungen, "Pakete");

        public static bool Da(Angebot a) => a.Sha256 != null && File.Exists(Path.Combine(Ort, a.Sha256 + ".zip"));

        public static string Holen(Angebot a, Holer holer, Action<long, long> fortschritt, CancellationToken ct, out string sha)
        {
            Directory.CreateDirectory(Ort);
            if (a.Sha256 != null)
            {
                var da = Path.Combine(Ort, a.Sha256 + ".zip");
                if (File.Exists(da))
                {
                    if (Bestand.Sha(da) == a.Sha256)
                    {
                        sha = a.Sha256;
                        try
                        {
                            File.SetLastWriteTimeUtc(da, DateTime.UtcNow);
                        }
                        catch (IOException) { }
                        return da;
                    }
                    File.Delete(da);
                }
            }
            if (a.PaketUrl == null)
                throw new HinweisFehler(
                    T.X("Das gibt es nur auf der Webseite zum Herunterladen: ", "This can only be downloaded from the website: ")
                        + (a.Seite ?? a.Name)
                );
            var teil = Path.Combine(Ort, Guid.NewGuid().ToString("N") + ".teil");
            try
            {
                sha = holer.Laden(a.PaketUrl, teil, Hoechstens, fortschritt, ct);
                if (a.Sha256 != null && sha != a.Sha256)
                    throw new PaketFehler(
                        T.X(
                            "Das heruntergeladene Paket stimmt nicht mit seiner Prüfsumme überein. Ich habe es weggeworfen und nichts eingebaut. Versuch es später noch einmal.",
                            "The downloaded package does not match its checksum. I threw it away and installed nothing. Try again later."
                        )
                    );
                var ziel = Path.Combine(Ort, sha + ".zip");
                if (File.Exists(ziel))
                    File.Delete(ziel);
                File.Move(teil, ziel);
                Aufraeumen(ziel);
                return ziel;
            }
            finally
            {
                try
                {
                    File.Delete(teil);
                }
                catch (IOException) { }
            }
        }

        static void Aufraeumen(string neu)
        {
            long n = 0;
            foreach (var f in new DirectoryInfo(Ort).GetFiles().OrderByDescending(f => f.LastWriteTimeUtc))
            {
                n += f.Length;
                if (n > Platz && f.FullName != neu || f.Extension == ".teil" && f.LastWriteTimeUtc < DateTime.UtcNow.AddHours(-6))
                    try
                    {
                        f.Delete();
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
        }
    }
}
