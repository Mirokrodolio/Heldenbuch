using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class ModDb : IQuelle
    {
        public string Id => "moddb";
        public int Reihenfolge => 70;

        public bool Erkennt(string eingabe) => Zerlegen(eingabe, out var h) != null || h != null;

        const string Web = "https://www.moddb.com/";

        public sealed class Link
        {
            public string Pfad,
                Bereich,
                Art;
            public bool Datei;
            public string Seite => Web + Pfad;
            public string Feed => "https://rss.moddb.com/" + (Bereich == "" ? "games/sacred" : Bereich) + "/" + Art + "/feed/rss.xml";
        }

        public static Link Zerlegen(string eingabe, out string hinweis)
        {
            hinweis = null;
            var e = (eingabe ?? "").Trim();
            if (Regex.IsMatch(e, @"\A([a-z]+\.)?moddb\.com/", RegexOptions.IgnoreCase))
                e = "https://" + e;
            if (!Uri.TryCreate(e, UriKind.Absolute, out var u) || u.Scheme != "https" && u.Scheme != "http")
                return null;
            var h = u.Host.ToLowerInvariant();
            if (h != "moddb.com" && !h.EndsWith(".moddb.com"))
                return null;
            var s = u.AbsolutePath.ToLowerInvariant().Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            var i = s.IndexOf("feed");
            if (i >= 0)
                s = s.Take(i).ToList();
            var falsch = T.X(
                "Nimm auf ModDB bitte die Adresse des Mods oder der Datei, nicht die des Download-Knopfs.",
                "On ModDB please use the address of the mod or the file, not the one of the download button."
            );
            if (s.Any(x => !Regex.IsMatch(x, @"\A[a-z0-9][a-z0-9._-]*\z")) || s.Count < 2)
            {
                hinweis = falsch;
                return null;
            }
            if ((s[0] == "downloads" || s[0] == "addons") && s[1] != "start" && s[1] != "mirror")
                return new Link
                {
                    Pfad = s[0] + "/" + s[1],
                    Datei = true,
                    Art = s[0],
                    Bereich = "",
                };
            if (s[0] != "mods" && s[0] != "games")
            {
                hinweis = falsch;
                return null;
            }
            if (s[0] == "games" && s[1] != "sacred" && s[1] != "sacred-underworld")
            {
                hinweis = T.X(
                    "Diese Seite gehört zu einem anderen Spiel, nicht zu Sacred Gold.",
                    "This page belongs to another game, not to Sacred Gold."
                );
                return null;
            }
            var art = s.Count > 2 && s[2] == "addons" ? "addons" : "downloads";
            var l = new Link { Bereich = s[0] + "/" + s[1], Art = art };
            l.Datei = s.Count > 3 && (s[2] == "downloads" || s[2] == "addons") && s[3] != "page";
            l.Pfad =
                l.Bereich
                + (
                    l.Datei ? "/" + s[2] + "/" + s[3]
                    : s[0] == "games" ? "/" + art
                    : ""
                );
            return l;
        }

        public async Task<Quellenstand> Lesen(string eingabe, string etag, IHoler holer, CancellationToken ct)
        {
            var l = Zerlegen(eingabe, out var hinweis)
                ?? throw new HinweisFehler(hinweis ?? T.X("Das ist kein Link zu ModDB.", "This is not a link to ModDB."));
            Antwort a;
            Quellenstand s = null;
            try
            {
                a = await Netz.Holen(holer, l.Feed, null, 4 << 20, ct).ConfigureAwait(false);
                if (a.Status == 200)
                    s = Feed(l, Netz.Text(a));
                if (l.Datei)
                {
                    var eine = s?.Angebote.FirstOrDefault(x => x.Id == QuellenWahl.Id("moddb:" + Kurz(l.Pfad)));
                    if (eine != null)
                        s = new Quellenstand { Titel = eine.Name, Angebote = { eine } };
                    else
                    {
                        a = await Netz.Holen(holer, l.Seite, null, 4 << 20, ct).ConfigureAwait(false);
                        s = a.Status == 200 ? Seite(l, Netz.Text(a)) : null;
                    }
                }
            }
            catch (HinweisFehler)
            {
                return NurLink(l);
            }
            if (a.Status == 404 || a.Status == 410)
                throw new HinweisFehler(
                    T.X("Diese Seite gibt es auf ModDB nicht (mehr).", "This page does not exist on ModDB (any more).")
                );
            if (s == null)
                return NurLink(l);
            s.Etag =
                "moddb:"
                + Netz.Kennung(
                    s.Angebote.SelectMany(x => new object[] { x.Id, x.Name, x.Datum, x.Md5, x.DateiName, x.DateiGroesse }).ToArray()
                );
            if (s.Etag == etag)
                return new Quellenstand
                {
                    Titel = s.Titel,
                    Etag = etag,
                    Unveraendert = true,
                };
            var weg = T.X(
                "ModDB erlaubt das Herunterladen nur im Browser. Öffne die Seite, lade die Datei und zieh sie hier ins Fenster.",
                "ModDB only allows downloads in the browser. Open the page, download the file and drop it here."
            );
            s.Hinweis =
                s.Angebote.Count == 0 ? T.X("Auf dieser Seite gibt es keine Dateien.", "There are no files on this page.")
                : s.Angebote.Count > 1
                    ? T.X(
                        "Hier gibt es mehrere Dateien. Such dir aus, welche du willst. ",
                        "There are several files. Pick the one you want. "
                    ) + weg
                : weg;
            return s;
        }

        static Quellenstand NurLink(Link l)
        {
            var n = l.Pfad.Split('/').Last(x => x != "downloads" && x != "addons").Replace('-', ' ');
            return new Quellenstand
            {
                Titel = "ModDB: " + n,
                Hinweis = T.X(
                    "ModDB lässt sich gerade nicht lesen. Der Link ist gemerkt, die Zentrale versucht es später wieder.",
                    "ModDB cannot be read right now. The link is kept, this program will try again later."
                ),
                Angebote =
                {
                    new Angebot
                    {
                        Id = QuellenWahl.Id("moddb:" + Kurz(l.Pfad)),
                        Name = n,
                        Version = "",
                        Seite = l.Seite,
                        NurBrowser = true,
                    },
                },
            };
        }

        static string Kurz(string pfad) => pfad.Split('/').Last();

        static Quellenstand Seite(Link l, string html)
        {
            string Feld(string n)
            {
                var m = Regex.Match(
                    html,
                    @"<h5>\s*" + n + @"\s*</h5>\s*<span[^>]*>(.*?)</span>",
                    RegexOptions.Singleline | RegexOptions.IgnoreCase
                );
                return m.Success ? m.Groups[1].Value : null;
            }
            string Meta(string n)
            {
                var m = Regex.Match(html, "<meta property=\"" + n + "\" content=\"([^\"]*)\"");
                return m.Success ? Netz.Zeile(m.Groups[1].Value, 300) : null;
            }
            var datei = Netz.Zeile(Feld("Filename"));
            if (datei == "")
                return null;
            var zeit = Regex.Match(Feld("Updated") ?? Feld("Added") ?? "", "datetime=\"([^\"]+)\"");
            var md5 = Regex.Match(Feld("MD5 Hash") ?? "", @"\b[0-9a-fA-F]{32}\b");
            var gr = Regex.Match(Feld("Size") ?? "", @"\(([\d,.]+) bytes\)");
            var titel = Regex.Replace(Meta("og:title") ?? datei, @"\s+(file|addon)(\s+-\s.*)?\z", "");
            var bild = Meta("og:image");
            return new Quellenstand
            {
                Titel = titel,
                Angebote =
                {
                    new Angebot
                    {
                        Id = QuellenWahl.Id("moddb:" + Kurz(l.Pfad)),
                        Name = titel,
                        Version = Versionen.AusText(titel) ?? Versionen.AusText(datei) ?? "",
                        Autor = Netz.Zeile(Feld("Uploader") ?? Feld("Author"), 80),
                        Beschreibung = Meta("og:description"),
                        BildUrl = bild != null && bild.StartsWith("https://") ? bild : null,
                        Seite = l.Seite,
                        NurBrowser = true,
                        Datum = zeit.Success ? Netz.Zeit(zeit.Groups[1].Value) : null,
                        DateiName = datei,
                        Md5 = md5.Success ? md5.Value.ToLowerInvariant() : null,
                        DateiGroesse = gr.Success && long.TryParse(Regex.Replace(gr.Groups[1].Value, @"\D", ""), out var g) ? g : 0,
                    },
                },
            };
        }

        static Quellenstand Feed(Link l, string xml)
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
                    XNamespace media = "http://search.yahoo.com/mrss/";
                    var k = XDocument.Load(r).Root?.Element("channel");
                    if (k == null)
                        return null;
                    var s = new Quellenstand
                    {
                        Titel = Regex.Replace(
                            Netz.Zeile((string)k.Element("title"), 160),
                            @"\A(Files|Addons) RSS feed\s*-\s*|\s*-\s*ModDB\z",
                            ""
                        ),
                    };
                    foreach (var i in k.Elements("item").Take(40))
                    {
                        var link = ((string)i.Element("link") ?? "").Trim();
                        if (!link.StartsWith(Web, StringComparison.OrdinalIgnoreCase))
                            continue;
                        var n = Netz.Zeile((string)i.Element("title"), 160);
                        var b = (string)i.Element(media + "content")?.Attribute("url");
                        s.Angebote.Add(
                            new Angebot
                            {
                                Id = QuellenWahl.Id("moddb:" + Kurz(new Uri(link).AbsolutePath.TrimEnd('/'))),
                                Name = n,
                                Version = Versionen.AusText(n) ?? "",
                                Beschreibung = Netz.Zeile((string)i.Element("description")),
                                BildUrl = b != null && b.StartsWith("https://") ? b : null,
                                Seite = link,
                                NurBrowser = true,
                                Datum = Netz.Zeit((string)i.Element("pubDate")),
                            }
                        );
                    }
                    return s;
                }
            }
            catch (Exception e) when (e is XmlException || e is UriFormatException)
            {
                return null;
            }
        }
    }
}
