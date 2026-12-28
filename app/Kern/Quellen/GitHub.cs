using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class GitHubLink
    {
        public string Besitzer,
            Repo,
            Tag,
            Datei,
            Zweig,
            Pfad;
        public string Projekt => Besitzer + "/" + Repo;
        public string Web => "https://github.com/" + Projekt;
    }

    public sealed class GitHub : IQuelle
    {
        public string Id => "github";
        public int Reihenfolge => 50;

        public bool Erkennt(string eingabe) => Zerlegen(eingabe, out var h) != null || h != null;

        const string Roh = "https://raw.githubusercontent.com/",
            Netzseite = "https://github.com/";
        static readonly string[] Pakete = { ".zip", ".7z", ".rar" };
        static readonly HashSet<string> KeinBesitzer = new HashSet<string>(
            "about apps collections contact customer-stories enterprise events explore features issues login logout marketplace new notifications organizations orgs pricing pulls readme search security settings signup site sponsors stars team topics trending users".Split(
                ' '
            ),
            StringComparer.OrdinalIgnoreCase
        );
        static readonly Regex Nebensache = new Regex(
            @"(?i)(^|[-_. ])(src|sources?|debug|symbols?|pdb|sdk|mdk|linux|macos|osx|android|arm64|x64|win64|server|docs?)(?=[-_. ]|$)"
        );

        static readonly Regex Beispiel = new Regex(
            @"(?i)(^|/)(examples?|samples?|tests?|templates?|third_party|vendor|docs?)/|_selftest/|-test/"
        );

        public static GitHubLink Zerlegen(string eingabe, out string hinweis)
        {
            hinweis = null;
            var e = (eingabe ?? "").Trim();
            var git = Regex.Match(e, @"\A(?:ssh://)?git@github\.com[:/](.+)\z", RegexOptions.IgnoreCase);
            if (git.Success)
                e = Netzseite + git.Groups[1].Value;
            e = Regex.Replace(e, @"\Agit\+(?=https?:)", "", RegexOptions.IgnoreCase);
            if (Regex.IsMatch(e, @"\A(www\.)?(github\.com|raw\.githubusercontent\.com|codeload\.github\.com)/", RegexOptions.IgnoreCase))
                e = "https://" + e;
            if (!Uri.TryCreate(e, UriKind.Absolute, out var u) || u.Scheme != "https" && u.Scheme != "http" || !u.IsDefaultPort)
                return null;
            var h = u.Host.ToLowerInvariant();
            if (h.StartsWith("www."))
                h = h.Substring(4);
            if (h == "objects.githubusercontent.com" || h == "release-assets.githubusercontent.com")
            {
                hinweis = T.X(
                    "Dieser Link gilt nur ein paar Minuten. Nimm bitte die Adresse der Projektseite auf GitHub.",
                    "This link only works for a few minutes. Please use the address of the project page on GitHub."
                );
                return null;
            }
            if (h == "gist.github.com")
            {
                hinweis = T.X("Das ist ein einzelner Textschnipsel, kein Projekt.", "This is a single snippet, not a project.");
                return null;
            }
            if (h != "github.com" && h != "raw.githubusercontent.com" && h != "codeload.github.com" && h != "api.github.com")
                return null;
            var s = u.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString).ToList();
            if (h == "api.github.com")
            {
                if (s.Count > 0 && s[0] == "repos")
                    s.RemoveAt(0);
                else
                    return null;
            }
            if (s.Any(x => x == ".." || x == "." || x.IndexOfAny(new[] { '\\', '/', '\r', '\n' }) >= 0))
                return null;
            if (s.Count == 0)
            {
                hinweis = T.X(
                    "Das ist nur die Startseite von GitHub. Füge den Link zu einem Projekt ein.",
                    "This is only GitHub's start page. Paste the link to a project."
                );
                return null;
            }
            if (s.Count == 1)
            {
                hinweis = T.X(
                    "Das ist die Seite einer Person, kein Projekt. Öffne dort das Projekt und nimm dessen Link.",
                    "This is a person's page, not a project. Open the project there and use its link."
                );
                return null;
            }
            var l = new GitHubLink { Besitzer = s[0], Repo = Regex.Replace(s[1], @"\.git\z", "", RegexOptions.IgnoreCase) };
            if (
                KeinBesitzer.Contains(l.Besitzer)
                || !Regex.IsMatch(l.Besitzer, @"\A[A-Za-z0-9][A-Za-z0-9-]{0,38}\z")
                || !Regex.IsMatch(l.Repo, @"\A[A-Za-z0-9._-]{1,100}\z")
                || l.Repo.Trim('.') == ""
            )
            {
                hinweis = T.X("Dieser Link führt zu keinem Projekt auf GitHub.", "This link does not lead to a project on GitHub.");
                return null;
            }
            string Ab(int i) => i < s.Count ? string.Join("/", s.Skip(i)) : null;
            var art = s.Count > 2 ? s[2].ToLowerInvariant() : "";
            if (h == "raw.githubusercontent.com")
            {
                int z = 2;
                if (s.Count > 4 && s[2] == "refs" && s[3] == "heads")
                    z = 4;
                if (s.Count > z + 1)
                {
                    l.Zweig = s[z];
                    l.Pfad = Ab(z + 1);
                }
            }
            else if (art == "releases" && s.Count > 4 && s[3] == "tag")
                l.Tag = Ab(4);
            else if (art == "releases" && s.Count > 5 && s[3] == "download")
            {
                l.Tag = s[4];
                l.Datei = s[5];
            }
            else if (art == "releases" && s.Count > 5 && s[3] == "latest" && s[4] == "download")
                l.Datei = s[5];
            else if ((art == "tree" || art == "blob" || art == "raw") && s.Count > 3)
            {
                int z = 3;
                if (s.Count > 5 && s[3] == "refs" && s[4] == "heads")
                    z = 5;
                l.Zweig = s[z];
                l.Pfad = Ab(z + 1);
            }
            else if ((art == "archive" || art == "zip") && s.Count > 3)
            {
                var x = Ab(3);
                if (x.StartsWith("refs/tags/"))
                    l.Tag = Regex.Replace(x.Substring(10), @"\.(zip|tar\.gz)\z", "");
                else if (x.StartsWith("refs/heads/"))
                    l.Zweig = Regex.Replace(x.Substring(11), @"\.(zip|tar\.gz)\z", "");
            }
            if (l.Pfad != null)
            {
                var n = l.Pfad.Substring(l.Pfad.LastIndexOf('/') + 1);
                if (n.Equals("mod-index.json", StringComparison.OrdinalIgnoreCase) && l.Pfad == n)
                {
                    l.Pfad = null;
                    l.Zweig = null;
                }
                else if (
                    n.Contains(".")
                    && !Pakete.Any(p => n.EndsWith(p, StringComparison.OrdinalIgnoreCase))
                    && (h[0] == 'r' || art != "tree")
                )
                    l.Pfad = l.Pfad.Length == n.Length ? null : l.Pfad.Substring(0, l.Pfad.Length - n.Length - 1);
                if (l.Pfad == "")
                    l.Pfad = null;
            }
            return l;
        }

        static string Weg(string p) => string.Join("/", p.Split('/').Select(Uri.EscapeDataString));

        public async Task<Quellenstand> Lesen(string eingabe, string etag, IHoler holer, CancellationToken ct)
        {
            var l = Zerlegen(eingabe, out var hinweis)
                ?? throw new HinweisFehler(hinweis ?? T.X("Das ist kein Link zu GitHub.", "This is not a link to GitHub."));
            string Alt(string vor) => etag != null && etag.StartsWith(vor) ? etag.Substring(vor.Length) : null;
            if (l.Pfad != null && Pakete.Any(p => l.Pfad.EndsWith(p, StringComparison.OrdinalIgnoreCase)))
                return await RohDatei(l, Alt("datei:"), holer, ct).ConfigureAwait(false);
            if (l.Pfad != null || l.Zweig != null)
                return await Quelltext(l, Alt("quelltext:"), holer, ct).ConfigureAwait(false)
                    ?? throw new HinweisFehler(
                        T.X("In diesem Ordner liegt kein Gear-Mod (keine mod.lua).", "There is no Gear mod in this folder (no mod.lua).")
                    );

            Antwort feed = null;
            if (Alt("ausgaben:") != null)
            {
                feed = await Netz.Holen(holer, l.Web + "/releases.atom", Alt("ausgaben:"), 4 << 20, ct).ConfigureAwait(false);
                if (feed.Status == 304)
                    return new Quellenstand { Etag = etag, Unveraendert = true };
            }
            if (Alt("quelltext:") != null)
            {
                var q = await Quelltext(l, Alt("quelltext:"), holer, ct).ConfigureAwait(false);
                if (q != null && q.Unveraendert)
                    return q;
            }
            var liste = QuellenWahl.Nach("gear-liste");
            if (liste != null && l.Tag == null && l.Datei == null)
            {
                var url = Roh + l.Projekt + "/HEAD/mod-index.json";
                var a = await Netz.Holen(holer, url, Alt("liste:"), 16 << 20, ct).ConfigureAwait(false);
                if (a.Status == 304)
                    return new Quellenstand { Etag = etag, Unveraendert = true };
                if (a.Status == 200)
                    try
                    {
                        var s = await liste.Lesen(url, null, new Vorrat(url, a, holer), ct).ConfigureAwait(false);
                        if (s.Angebote.Count > 0)
                        {
                            s.Etag = "liste:" + (a.Etag ?? Netz.Kennung(Dateien.Sha(a.Daten)));
                            return s;
                        }
                    }
                    catch (HinweisFehler) { }
            }

            feed = feed ?? await Netz.Holen(holer, l.Web + "/releases.atom", null, 4 << 20, ct).ConfigureAwait(false);
            if (feed.Status == 404)
                throw new HinweisFehler(
                    T.X(
                        "Dieses Projekt gibt es auf GitHub nicht (mehr), oder es ist nicht öffentlich.",
                        "This project does not exist on GitHub (any more), or it is not public."
                    )
                );
            Pruefen(feed);
            var ausgaben = Feed(Netz.Text(feed));
            Quellenstand nurSeite = null;
            if (ausgaben.Count > 0)
            {
                var s = await Ausgaben(l, ausgaben, holer, ct).ConfigureAwait(false);
                if (s.Angebote.Any(a => !a.NurBrowser))
                {
                    s.Etag = feed.Etag == null ? null : "ausgaben:" + feed.Etag;
                    return s;
                }
                if (s.Angebote.Count > 0)
                {
                    s.Etag = feed.Etag == null ? null : "ausgaben:" + feed.Etag;
                    nurSeite = s;
                }
            }

            if (nurSeite != null && nurSeite.Titel == null)
            {
                nurSeite.Titel = l.Repo;
                return nurSeite;
            }
            Quellenstand quell = null;
            try
            {
                quell = await Quelltext(l, null, holer, ct).ConfigureAwait(false);
            }
            catch (HinweisFehler) when (nurSeite != null) { }
            return quell
                ?? nurSeite
                ?? new Quellenstand
                {
                    Titel = l.Repo,
                    Hinweis = T.X(
                        "In diesem Projekt gibt es weder ein Paket noch einen Gear-Mod.",
                        "This project has neither a package nor a Gear mod."
                    ),
                };
        }

        static void Pruefen(Antwort a)
        {
            if (a.Status == 200)
                return;
            if (a.Status == 403 || a.Status == 429)
                throw new HinweisFehler(
                    T.X(
                        "GitHub lässt gerade keine weiteren Abfragen zu. In einer Stunde klappt es wieder.",
                        "GitHub does not allow more requests right now. Try again in an hour."
                    )
                );
            throw new HinweisFehler(
                T.X("GitHub antwortet gerade nicht richtig (Nummer ", "GitHub is not answering properly right now (number ")
                    + a.Status
                    + ")."
            );
        }

        sealed class Vorrat : IHoler
        {
            readonly string url;
            readonly Antwort a;
            readonly IHoler h;

            public Vorrat(string u, Antwort x, IHoler y)
            {
                url = u;
                a = x;
                h = y;
            }

            public Task<Antwort> Holen(string u, string e, long m, CancellationToken ct) =>
                u == url ? Task.FromResult(a) : h.Holen(u, e, m, ct);
        }

        sealed class Ausgabe
        {
            public string Tag,
                Titel,
                Text,
                Marke;
            public DateTime? Zeit;
        }

        static List<Ausgabe> Feed(string xml)
        {
            try
            {
                using (
                    var r = XmlReader.Create(
                        new StringReader(xml),
                        new XmlReaderSettings
                        {
                            DtdProcessing = DtdProcessing.Prohibit,
                            XmlResolver = null,
                            MaxCharactersInDocument = 8 << 20,
                        }
                    )
                )
                {
                    XNamespace n = "http://www.w3.org/2005/Atom";
                    return XDocument
                        .Load(r)
                        .Root.Elements(n + "entry")
                        .Select(e =>
                        {
                            var link = (string)e.Elements(n + "link").Select(x => x.Attribute("href")).FirstOrDefault() ?? "";
                            int i = link.IndexOf("/releases/tag/", StringComparison.Ordinal);
                            return new Ausgabe
                            {
                                Tag = i < 0 ? null : Uri.UnescapeDataString(link.Substring(i + 14)),
                                Marke = ((string)e.Element(n + "id") ?? "").Split('/').Last(),
                                Titel = Netz.Zeile((string)e.Element(n + "title"), 120),
                                Text = Netz.Klar((string)e.Element(n + "content")),
                                Zeit = Netz.Zeit((string)e.Element(n + "updated")),
                            };
                        })
                        .ToList();
                }
            }
            catch (XmlException e)
            {
                throw new HinweisFehler(
                    T.X(
                        "GitHub hat etwas Unerwartetes geschickt. Versuch es später noch einmal.",
                        "GitHub sent something unexpected. Try again later."
                    ),
                    e
                );
            }
        }

        sealed class Anhang
        {
            public string Name,
                Url,
                Sha;
            public DateTime? Zeit;
            public long Groesse;
        }

        async Task<Quellenstand> Ausgaben(GitHubLink l, List<Ausgabe> alle, IHoler holer, CancellationToken ct)
        {
            var letzte = await Netz.Holen(holer, l.Web + "/releases/latest", null, 4 << 20, ct).ConfigureAwait(false);
            var m = Regex.Match(letzte.EndUrl ?? "", @"/releases/tag/([^?#]+)\z");
            var fertig = m.Success ? Uri.UnescapeDataString(m.Groups[1].Value) : null;
            var reihe = alle.Where(a => a.Tag != null).ToList();
            var vorn = reihe.FirstOrDefault(a => a.Tag == fertig) ?? (fertig == null ? null : new Ausgabe { Tag = fertig, Titel = fertig });
            if (vorn != null)
            {
                reihe.Remove(vorn);
                reihe.Insert(0, vorn);
            }
            var s = new Quellenstand { Titel = l.Repo };
            var muster = l.Datei == null ? null : Versionen.Muster(l.Datei);
            Ausgabe erste = null;
            List<Anhang> ersteDateien = null,
                gut = null;
            Ausgabe quelle = null;
            foreach (var a in reihe.Take(5))
            {
                var d = await Anhaenge(l, a.Tag, holer, ct).ConfigureAwait(false);
                if (erste == null)
                {
                    erste = a;
                    ersteDateien = d;
                }
                var p = d.Where(x => Pakete.Any(e => x.Name.EndsWith(e, StringComparison.OrdinalIgnoreCase))).ToList();
                if (muster != null && p.Any(x => Versionen.Muster(x.Name) == muster))
                    p = p.Where(x => Versionen.Muster(x.Name) == muster).ToList();
                else if (p.Any(x => !Nebensache.IsMatch(x.Name)))
                    p = p.Where(x => !Nebensache.IsMatch(x.Name)).ToList();
                if (p.Count > 0)
                {
                    quelle = a;
                    gut = p;
                    break;
                }
            }
            if (gut == null)
            {
                if (erste == null || ersteDateien.Count == 0)
                    return s;
                var exe = ersteDateien.Where(x => Regex.IsMatch(x.Name, @"(?i)\.(exe|msi)\z")).Select(x => x.Name).ToList();
                s.Angebote.Add(
                    new Angebot
                    {
                        Id = QuellenWahl.Id("github:" + l.Projekt.ToLowerInvariant()),
                        Name = l.Repo,
                        Version = Fassung(erste.Tag, null),
                        Autor = l.Besitzer,
                        Datum = erste.Zeit,
                        Aenderungen = erste.Text,
                        Seite = l.Web + "/releases/tag/" + Weg(erste.Tag),
                        NurBrowser = true,
                    }
                );
                if (exe.Count > 0)
                    s.Titel = null;
                s.Hinweis =
                    exe.Count > 0
                        ? T.X(
                            "Hier gibt es nur ein Programm zum Selbststarten ("
                                + string.Join(", ", exe.Take(3))
                                + "). Die Zentrale startet es nicht, sagt dir aber, wenn es eine neue Fassung gibt.",
                            "There is only a program to run yourself ("
                                + string.Join(", ", exe.Take(3))
                                + "). This program does not run it but tells you when there is a new version."
                        )
                        : T.X(
                            "In den Ausgaben liegt kein Paket, das die Zentrale einbauen kann. Sie sagt dir aber, wenn es eine neue gibt.",
                            "The releases hold no package this program can install. It will tell you when there is a new one."
                        );
                return s;
            }
            foreach (var x in gut)
                s.Angebote.Add(Aus(l, quelle, x, gut.Count));
            if (l.Tag != null && l.Tag != quelle.Tag)
            {
                var alt = alle.FirstOrDefault(a => a.Tag == l.Tag) ?? new Ausgabe { Tag = l.Tag, Titel = l.Tag };
                try
                {
                    foreach (
                        var x in (await Anhaenge(l, l.Tag, holer, ct).ConfigureAwait(false)).Where(x =>
                            Pakete.Any(e => x.Name.EndsWith(e, StringComparison.OrdinalIgnoreCase))
                        )
                    )
                    {
                        var a = Aus(l, alt, x, gut.Count);
                        s.Angebote.FirstOrDefault(y => y.Id == a.Id)?.Aeltere.Add(a);
                    }
                }
                catch (HinweisFehler) { }
                s.Hinweis = T.X(
                    "Dein Link zeigt auf " + l.Tag + ". Neuer ist " + quelle.Tag + ".",
                    "Your link points to " + l.Tag + ". " + quelle.Tag + " is newer."
                );
            }
            else if (gut.Count > 1)
                s.Hinweis = T.X(
                    "Hier gibt es mehrere Dateien. Such dir aus, welche du willst.",
                    "There are several files. Pick the one you want."
                );
            return s;
        }

        static string Fassung(string tag, string datei) =>
            (datei == null ? null : Versionen.AusText(datei)) ?? Regex.Replace(tag, @"\A[vV](?=\d)", "");

        static Angebot Aus(GitHubLink l, Ausgabe a, Anhang x, int zahl) =>
            new Angebot
            {
                Id = QuellenWahl.Id("github:" + l.Projekt.ToLowerInvariant() + "#" + Versionen.Muster(x.Name)),
                Name =
                    zahl == 1
                        ? l.Repo
                        : Regex.Replace(Regex.Replace(x.Name, @"(?i)\.(zip|7z|rar)\z", ""), @"[-_ ]?[vV]?\d+(\.\d+)+.*\z", ""),
                Version = Fassung(a.Tag, x.Name),
                Autor = l.Besitzer,
                Datum = x.Zeit ?? a.Zeit,
                Aenderungen = a.Text,
                Seite = l.Web + "/releases/tag/" + Weg(a.Tag),
                PaketUrl = x.Url,
                Sha256 = x.Sha,
                DateiName = x.Name,
                DateiGroesse = x.Groesse,
            };

        static async Task<List<Anhang>> Anhaenge(GitHubLink l, string tag, IHoler holer, CancellationToken ct)
        {
            var a = await Netz.Holen(holer, l.Web + "/releases/expanded_assets/" + Weg(tag), null, 4 << 20, ct).ConfigureAwait(false);
            var r = new List<Anhang>();
            if (a.Status == 404)
                return r;
            Pruefen(a);
            var html = Netz.Text(a);
            foreach (var t in Regex.Split(html, @"<li\b"))
            {
                var h = Regex.Match(t, "href=\"(/[^\"/]+/[^\"/]+/releases/download/[^\"/]+/([^\"/?#]+))\"");
                if (!h.Success)
                    continue;
                var sha = Regex.Match(t, @"sha256:([0-9a-fA-F]{64})");
                var z = Regex.Match(t, "datetime=\"([^\"]+)\"");
                r.Add(
                    new Anhang
                    {
                        Name = Uri.UnescapeDataString(WebUtility.HtmlDecode(h.Groups[2].Value)),
                        Url = Netzseite.TrimEnd('/') + WebUtility.HtmlDecode(h.Groups[1].Value),
                        Sha = sha.Success ? sha.Groups[1].Value.ToLowerInvariant() : null,
                        Zeit = z.Success ? Netz.Zeit(z.Groups[1].Value) : null,
                    }
                );
            }
            if (r.Count > 0 || html.Contains("/archive/refs/tags/"))
                return r;
            var j = await Netz.Holen(holer, "https://api.github.com/repos/" + l.Projekt + "/releases/tags/" + Weg(tag), null, 4 << 20, ct)
                .ConfigureAwait(false);
            if (j.Status == 404)
                return r;
            Pruefen(j);
            foreach (var x in Json(j).Liste("assets").OfType<Dictionary<string, object>>())
            {
                string W(string n) => x.TryGetValue(n, out var v) ? v as string : null;
                if (W("name") == null || W("browser_download_url")?.StartsWith(Netzseite, StringComparison.OrdinalIgnoreCase) != true)
                    continue;
                var d = Regex.Match(W("digest") ?? "", @"\Asha256:([0-9a-fA-F]{64})\z");
                r.Add(
                    new Anhang
                    {
                        Name = W("name"),
                        Url = W("browser_download_url"),
                        Sha = d.Success ? d.Groups[1].Value.ToLowerInvariant() : null,
                        Zeit = Netz.Zeit(W("updated_at")),
                        Groesse = x.TryGetValue("size", out var g) ? Convert.ToInt64(g) : 0,
                    }
                );
            }
            return r;
        }

        static Dictionary<string, object> Json(Antwort a)
        {
            try
            {
                return Js.Lesen(Netz.Text(a));
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
            {
                throw new HinweisFehler(
                    T.X(
                        "GitHub hat etwas Unerwartetes geschickt. Versuch es später noch einmal.",
                        "GitHub sent something unexpected. Try again later."
                    ),
                    e
                );
            }
        }

        static async Task<ModInfo> Mod(GitHubLink l, string marke, string ordner, IHoler holer, CancellationToken ct)
        {
            var a = await Netz.Holen(
                    holer,
                    Roh + l.Projekt + "/" + marke + "/" + (ordner == "" ? "" : Weg(ordner) + "/") + "mod.lua",
                    null,
                    512 * 1024,
                    ct
                )
                .ConfigureAwait(false);
            return a.Status == 200 ? PaketPruefung.Lesen(Netz.Text(a), ordner) : null;
        }

        static async Task<Quellenstand> Quelltext(GitHubLink l, string etag, IHoler holer, CancellationToken ct)
        {
            var c = await Netz.Holen(
                    holer,
                    l.Web + "/commits/" + Weg(l.Zweig ?? "HEAD") + (l.Pfad == null ? "" : "/" + Weg(l.Pfad)) + ".atom",
                    etag,
                    4 << 20,
                    ct
                )
                .ConfigureAwait(false);
            if (c.Status == 304)
                return new Quellenstand { Etag = "quelltext:" + etag, Unveraendert = true };
            if (c.Status == 404)
            {
                if (l.Pfad == null && l.Zweig == null)
                    return null;
                throw new HinweisFehler(
                    T.X(
                        "Diesen Ordner oder Zweig gibt es in dem Projekt nicht (mehr).",
                        "This folder or branch does not exist in the project (any more)."
                    )
                );
            }
            Pruefen(c);
            var stand = Feed(Netz.Text(c)).FirstOrDefault();
            if (stand == null || !Regex.IsMatch(stand.Marke, @"\A[0-9a-f]{40}\z"))
                return null;

            var wurzel = l.Pfad == null ? "" : l.Pfad.TrimEnd('/');
            var aussen = new List<string>();
            var direkt = await Mod(l, stand.Marke, wurzel, holer, ct).ConfigureAwait(false);
            if (direkt != null)
                aussen.Add(wurzel);
            else
            {
                var baum = await Netz.Holen(
                        holer,
                        "https://api.github.com/repos/" + l.Projekt + "/git/trees/" + stand.Marke + "?recursive=1",
                        null,
                        16 << 20,
                        ct
                    )
                    .ConfigureAwait(false);
                if (baum.Status == 404 || baum.Status == 409)
                    return null;
                Pruefen(baum);
                var vor = wurzel == "" ? "" : wurzel + "/";
                var orte = Json(baum)
                    .Liste("tree")
                    .OfType<Dictionary<string, object>>()
                    .Select(x => x.TryGetValue("path", out var p) ? p as string : null)
                    .Where(p =>
                        p != null
                        && (p == "mod.lua" || p.EndsWith("/mod.lua"))
                        && p.StartsWith(vor, StringComparison.Ordinal)
                        && !(l.Pfad == null && Beispiel.IsMatch(p))
                    )
                    .OrderBy(p => p.Count(z => z == '/'))
                    .ThenBy(p => p, StringComparer.Ordinal)
                    .ToList();
                foreach (var p in orte)
                {
                    var o = p == "mod.lua" ? "" : p.Substring(0, p.Length - 8);
                    if (!aussen.Any(w => w == "" || o.StartsWith(w + "/", StringComparison.Ordinal)))
                        aussen.Add(o);
                }
            }
            if (aussen.Count == 0)
                return null;
            var s = new Quellenstand
            {
                Titel = l.Repo,
                Etag = c.Etag == null ? null : "quelltext:" + c.Etag,
                Hinweis = T.X(
                    "Kommt direkt aus der Werkstatt des Autors und kann unfertig sein.",
                    "This comes straight from the author's workshop and may be unfinished."
                ),
            };
            using (var tor = new SemaphoreSlim(6))
            {
                var fertig = await Task.WhenAll(
                        aussen
                            .Take(60)
                            .Select(async o =>
                            {
                                await tor.WaitAsync(ct).ConfigureAwait(false);
                                try
                                {
                                    return Tuple.Create(
                                        o,
                                        o == wurzel && direkt != null
                                            ? direkt
                                            : await Mod(l, stand.Marke, o, holer, ct).ConfigureAwait(false)
                                    );
                                }
                                finally
                                {
                                    tor.Release();
                                }
                            })
                    )
                    .ConfigureAwait(false);
                foreach (var x in fertig)
                    if (x.Item2 != null && !PaketPruefung.IstTest(x.Item2.Id) && s.Angebote.All(a => a.Id != x.Item2.Id))
                        s.Angebote.Add(
                            new Angebot
                            {
                                Id = x.Item2.Id,
                                Name = x.Item2.Anzeigename,
                                Version = x.Item2.Version,
                                Autor = x.Item2.Autor == "" ? l.Besitzer : x.Item2.Autor,
                                Beschreibung = x.Item2.Kurz,
                                Art = PaketArt.GearMod,
                                Datum = stand.Zeit,
                                Seite = l.Web + (x.Item1 == "" ? "" : "/tree/" + stand.Marke + "/" + Weg(x.Item1)),
                                PaketUrl = l.Web + "/archive/" + stand.Marke + ".zip",
                                PfadImPaket = l.Repo + "-" + stand.Marke + (x.Item1 == "" ? "" : "/" + x.Item1),
                                Braucht = x.Item2.Braucht,
                                Unvertraeglich = x.Item2.VertraegtNicht,
                                AusQuelltext = true,
                            }
                        );
            }
            return s.Angebote.Count == 0 ? null : s;
        }

        static async Task<Quellenstand> RohDatei(GitHubLink l, string etag, IHoler holer, CancellationToken ct)
        {
            var c = await Netz.Holen(holer, l.Web + "/commits/" + Weg(l.Zweig) + "/" + Weg(l.Pfad) + ".atom", etag, 4 << 20, ct)
                .ConfigureAwait(false);
            if (c.Status == 304)
                return new Quellenstand { Etag = "datei:" + etag, Unveraendert = true };
            if (c.Status == 404)
                throw new HinweisFehler(
                    T.X("Diese Datei gibt es in dem Projekt nicht (mehr).", "This file does not exist in the project (any more).")
                );
            Pruefen(c);
            var a = Feed(Netz.Text(c)).FirstOrDefault();
            if (a == null || !Regex.IsMatch(a.Marke, @"\A[0-9a-f]{40}\z"))
                throw new HinweisFehler(
                    T.X("Diese Datei gibt es in dem Projekt nicht (mehr).", "This file does not exist in the project (any more).")
                );
            var name = l.Pfad.Substring(l.Pfad.LastIndexOf('/') + 1);
            return new Quellenstand
            {
                Titel = l.Repo,
                Etag = c.Etag == null ? null : "datei:" + c.Etag,
                Angebote =
                {
                    new Angebot
                    {
                        Id = QuellenWahl.Id("github:" + l.Projekt.ToLowerInvariant() + "/" + l.Pfad.ToLowerInvariant()),
                        Name = Path.GetFileNameWithoutExtension(name),
                        Version = Versionen.AusText(name) ?? a.Zeit?.ToString("yyyy-MM-dd") ?? "",
                        Autor = l.Besitzer,
                        Datum = a.Zeit,
                        Seite = l.Web + "/blob/" + Weg(l.Zweig) + "/" + Weg(l.Pfad),
                        DateiName = name,
                        PaketUrl = Roh + l.Projekt + "/" + a.Marke + "/" + Weg(l.Pfad),
                    },
                },
            };
        }
    }
}
