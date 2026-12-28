using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class Nexus : IQuelle
    {
        public string Id => "nexus";
        public int Reihenfolge => 60;

        public bool Erkennt(string eingabe) => Zerlegen(eingabe, out var h) != null || h != null;

        const string Spiel = "sacred";
        const int SpielNr = 460;
        const string Echt = "https://api.nexusmods.com/v2/graphql";

        public static Uri Testserver;

        public static int? Zerlegen(string eingabe, out string hinweis)
        {
            hinweis = null;
            var e = (eingabe ?? "").Trim();
            if (Regex.IsMatch(e, @"\A([a-z]+\.)?nexusmods\.com/", RegexOptions.IgnoreCase))
                e = "https://" + e;
            if (!Uri.TryCreate(e, UriKind.Absolute, out var u))
                return null;
            List<string> s;
            if (u.Scheme == "nxm")
                s = new[] { u.Host }.Concat(u.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries)).ToList();
            else
            {
                var h = u.Host.ToLowerInvariant();
                if (u.Scheme != "https" && u.Scheme != "http" || h != "nexusmods.com" && !h.EndsWith(".nexusmods.com"))
                    return null;
                s = u.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                if (s.Count > 0 && s[0].Equals("games", StringComparison.OrdinalIgnoreCase))
                    s.RemoveAt(0);
            }
            if (
                s.Count < 3
                || !s[1].Equals("mods", StringComparison.OrdinalIgnoreCase)
                || !int.TryParse(s[2], NumberStyles.None, CultureInfo.InvariantCulture, out var nr)
                || nr <= 0
            )
            {
                hinweis = T.X(
                    "Das ist keine Mod-Seite. Öffne den Mod auf Nexus Mods und nimm die Adresse, die mit /mods/ und einer Nummer endet.",
                    "This is not a mod page. Open the mod on Nexus Mods and use the address that ends in /mods/ and a number."
                );
                return null;
            }
            if (!s[0].Equals(Spiel, StringComparison.OrdinalIgnoreCase))
            {
                hinweis = T.X(
                    "Dieser Mod gehört zu einem anderen Spiel (" + s[0] + "), nicht zu Sacred Gold.",
                    "This mod is for another game (" + s[0] + "), not for Sacred Gold."
                );
                return null;
            }
            return nr;
        }

        public async Task<Quellenstand> Lesen(string eingabe, string etag, IHoler holer, CancellationToken ct)
        {
            var nr = Zerlegen(eingabe, out var hinweis)
                ?? throw new HinweisFehler(hinweis ?? T.X("Das ist kein Link zu Nexus Mods.", "This is not a link to Nexus Mods."));
            var seite = "https://www.nexusmods.com/sacred/mods/" + nr;
            Dictionary<string, object> d;
            try
            {
                d = await Task.Run(() => Fragen(nr, ct), ct).ConfigureAwait(false);
            }
            catch (Exception e)
                when (e is WebException
                    || e is IOException
                    || e is FormatException
                    || e is ArgumentException
                    || e is InvalidOperationException
                )
            {
                return NurLink(nr, seite);
            }
            var m = d.Tafel("m").Liste("nodes").OfType<Dictionary<string, object>>().FirstOrDefault();
            if (m == null)
                throw new HinweisFehler(
                    T.X("Diesen Mod gibt es auf Nexus Mods nicht (mehr).", "This mod does not exist on Nexus Mods (any more).")
                );
            string W(Dictionary<string, object> t, string n) =>
                t.TryGetValue(n, out var v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : null;
            var s = new Quellenstand { Titel = Netz.Zeile(W(m, "name"), 120) };
            if (W(m, "status") != "published")
            {
                s.Hinweis = T.X("Der Autor hat diesen Mod gerade versteckt oder entfernt.", "The author has hidden or removed this mod.");
                s.Angebote = NurLink(nr, seite).Angebote;
                return s;
            }
            Angebot Aus(string name, string version, DateTime? zeit) =>
                new Angebot
                {
                    Id = QuellenWahl.Id("nexus:" + nr + "#" + Versionen.Muster(name)),
                    Name = name,
                    Version = version ?? "",
                    Autor = Netz.Zeile(W(m, "author"), 80),
                    Beschreibung = Netz.Zeile(W(m, "summary")),
                    BildUrl = (W(m, "pictureUrl") ?? "").StartsWith("https://") ? W(m, "pictureUrl") : null,
                    Seite = seite + "?tab=files",
                    NurBrowser = true,
                    Datum = zeit,
                };
            var alte = new List<Angebot>();
            foreach (
                var f in d.Liste("f").OfType<Dictionary<string, object>>().OrderByDescending(f => W(f, "date"), StringComparer.Ordinal)
            )
            {
                var art = W(f, "category");
                var a = Aus(
                    Netz.Zeile(W(f, "name"), 120),
                    W(f, "version"),
                    long.TryParse(W(f, "date"), out var sek)
                        ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(sek)
                        : (DateTime?)null
                );
                a.DateiName = W(f, "uri");
                a.DateiGroesse = long.TryParse(W(f, "sizeInBytes"), out var g) ? g : 0;
                if (art == "MAIN" || art == "UPDATE" || art == "OPTIONAL" || art == "MISCELLANEOUS")
                {
                    var vorher = s.Angebote.FirstOrDefault(x => x.Id == a.Id);
                    if (vorher == null)
                        s.Angebote.Add(a);
                    else
                        vorher.Aeltere.Add(a);
                }
                else
                    alte.Add(a);
            }
            if (s.Angebote.Count == 0)
                s.Angebote.Add(Aus(s.Titel, W(m, "version"), Netz.Zeit(W(m, "updatedAt"))));
            foreach (var a in alte)
                (s.Angebote.FirstOrDefault(x => x.Id == a.Id) ?? s.Angebote[0]).Aeltere.Add(a);
            s.Etag = "nexus:" + Netz.Kennung(s.Angebote.SelectMany(a => new object[] { a.Id, a.Version, a.Datum, a.DateiName }).ToArray());
            if (etag == s.Etag)
                return new Quellenstand
                {
                    Titel = s.Titel,
                    Etag = etag,
                    Unveraendert = true,
                };
            s.Hinweis = T.X(
                "Nexus Mods erlaubt das Herunterladen nur im Browser. Öffne die Seite, lade die Datei und zieh sie hier ins Fenster.",
                "Nexus Mods only allows downloads in the browser. Open the page, download the file and drop it here."
            );
            return s;
        }

        static Quellenstand NurLink(int nr, string seite) =>
            new Quellenstand
            {
                Titel = "Nexus Mods " + nr,
                Hinweis = T.X(
                    "Nexus Mods antwortet gerade nicht. Der Link ist gemerkt, die Zentrale versucht es später wieder.",
                    "Nexus Mods is not answering right now. The link is kept, this program will try again later."
                ),
                Angebote =
                {
                    new Angebot
                    {
                        Id = "nexus-" + nr,
                        Name = "Nexus Mods " + nr,
                        Version = "",
                        Seite = seite + "?tab=files",
                        NurBrowser = true,
                    },
                },
            };

        static Dictionary<string, object> Fragen(int nr, CancellationToken ct)
        {
            var ziel = Testserver ?? new Uri(Echt);
            if (ziel.AbsoluteUri != Echt && !(ziel.Host == "127.0.0.1" && ziel.Scheme == "http"))
                throw new InvalidOperationException();
            ct.ThrowIfCancellationRequested();
            var frage =
                "{m:legacyModsByDomain(ids:[{gameDomain:\""
                + Spiel
                + "\",modId:"
                + nr
                + "}]){nodes{name version updatedAt author summary status pictureUrl}} f:modFiles(modId:"
                + nr
                + ",gameId:"
                + SpielNr
                + "){name version date sizeInBytes uri category}}";
            var koerper = Encoding.UTF8.GetBytes(Js.Schreiben(new Dictionary<string, object> { { "query", frage } }));
            var r = WebRequest.CreateHttp(ziel);
            r.Method = "POST";
            r.ContentType = "application/json";
            r.Accept = "application/json";
            r.UserAgent = "Ancaria-Zentrale/0.1";
            r.Headers["Application-Name"] = "Ancaria-Zentrale";
            r.Headers["Application-Version"] = "0.1.0";
            r.AllowAutoRedirect = false;
            r.Timeout = r.ReadWriteTimeout = 20000;
            r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (ct.Register(r.Abort))
            {
                try
                {
                    using (var s = r.GetRequestStream())
                        s.Write(koerper, 0, koerper.Length);
                    using (var a = (HttpWebResponse)r.GetResponse())
                    using (var s = a.GetResponseStream())
                    using (var m = new MemoryStream())
                    {
                        if (a.StatusCode != HttpStatusCode.OK)
                            throw new FormatException();
                        var b = new byte[16384];
                        int n;
                        while ((n = s.Read(b, 0, b.Length)) > 0)
                        {
                            if (m.Length + n > 1 << 20)
                                throw new FormatException();
                            m.Write(b, 0, n);
                        }
                        return Js.Lesen(Encoding.UTF8.GetString(m.ToArray())).Tafel("data") ?? throw new FormatException();
                    }
                }
                catch (WebException) when (ct.IsCancellationRequested)
                {
                    throw new OperationCanceledException(ct);
                }
            }
        }
    }
}
