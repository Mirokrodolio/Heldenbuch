using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Grafikwahl
{
    public sealed class Netzweg : IHoler
    {
        public static string Testserver
        {
            get => test;
            set
            {
                if (value != null && !(Uri.TryCreate(value, UriKind.Absolute, out var u) && u.Scheme == "http" && u.Host == "127.0.0.1"))
                    throw new ArgumentException("Testserver: http://127.0.0.1:PORT");
                test = value?.TrimEnd('/');
            }
        }
        static string test;
        static readonly string[] Hosts =
        {
            "github.com",
            "raw.githubusercontent.com",
            "objects.githubusercontent.com",
            "release-assets.githubusercontent.com",
        };

        static bool Gut(Uri u) =>
            u.Scheme == "https" && u.UserInfo.Length == 0 && u.IsDefaultPort && Hosts.Contains(u.Host.ToLowerInvariant());

        public Task<Antwort> Holen(string url, string etag, long maxBytes, CancellationToken ct) =>
            Task.Run(() => Los(url, etag, maxBytes, ct), ct);

        static Antwort Los(string url, string etag, long max, CancellationToken ct)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var ende = DateTime.UtcNow.AddSeconds(90);
            var u = new Uri(url);
            for (int i = 0; i < 6; i++)
            {
                ct.ThrowIfCancellationRequested();
                if (!Gut(u))
                    throw new HinweisFehler(
                        T.X(
                            "Diese Adresse gehört nicht zur offiziellen Seite. Ich habe abgebrochen: ",
                            "This address does not belong to the official site. I stopped: "
                        ) + u.Host
                    );
                var r = (HttpWebRequest)WebRequest.Create(test == null ? u : new Uri(test + "/" + u.Host + u.PathAndQuery));
                r.AllowAutoRedirect = false;
                r.UserAgent = "Mozilla/5.0";
                r.Timeout = 15000;
                r.ReadWriteTimeout = 20000;
                if (test != null)
                    r.Proxy = null;
                if (!string.IsNullOrEmpty(etag))
                    r.Headers["If-None-Match"] = etag;
                using (ct.Register(r.Abort))
                    try
                    {
                        HttpWebResponse w;
                        try
                        {
                            w = (HttpWebResponse)r.GetResponse();
                        }
                        catch (WebException e) when (e.Response is HttpWebResponse x)
                        {
                            w = x;
                        }
                        using (w)
                        {
                            int s = (int)w.StatusCode;
                            if (s == 304)
                                return new Antwort
                                {
                                    Status = 304,
                                    Etag = etag,
                                    EndUrl = u.AbsoluteUri,
                                };
                            if (s >= 300 && s < 400)
                            {
                                if (!Uri.TryCreate(u, w.Headers["Location"] ?? "", out var n))
                                    throw new HinweisFehler(
                                        T.X("Die Seite antwortet mit einer kaputten Umleitung.", "The site answers with a broken redirect.")
                                    );
                                u = n;
                                continue;
                            }
                            if (s != 200)
                                throw new HinweisFehler(
                                    s == 404
                                        ? T.X("Das gibt es auf der offiziellen Seite nicht: ", "The official site does not have this: ")
                                            + Path.GetFileName(u.AbsolutePath)
                                        : T.X("GitHub meldet Fehler ", "GitHub reports error ")
                                            + s
                                            + T.X(". Versuch es später noch einmal.", ". Try again later.")
                                );
                            if (w.ContentLength > max)
                                throw Gross();
                            using (var m = new MemoryStream())
                            using (var q = w.GetResponseStream())
                            {
                                var p = new byte[65536];
                                int k;
                                while ((k = q.Read(p, 0, p.Length)) > 0)
                                {
                                    m.Write(p, 0, k);
                                    if (m.Length > max)
                                        throw Gross();
                                    if (DateTime.UtcNow > ende)
                                        throw new HinweisFehler(
                                            T.X(
                                                "GitHub antwortet zu langsam. Versuch es später noch einmal.",
                                                "GitHub answers too slowly. Try again later."
                                            )
                                        );
                                }
                                if (w.ContentLength >= 0 && m.Length != w.ContentLength)
                                    throw new HinweisFehler(
                                        T.X(
                                            "Der Download ist mittendrin abgebrochen. Versuch es noch einmal.",
                                            "The download stopped in the middle. Please try again."
                                        )
                                    );
                                return new Antwort
                                {
                                    Status = 200,
                                    Etag = w.Headers["ETag"],
                                    EndUrl = u.AbsoluteUri,
                                    Daten = m.ToArray(),
                                };
                            }
                        }
                    }
                    catch (Exception e) when (e is WebException || e is IOException)
                    {
                        ct.ThrowIfCancellationRequested();
                        throw new HinweisFehler(
                            T.X(
                                "Keine Verbindung zu GitHub. Bist du mit dem Internet verbunden?",
                                "No connection to GitHub. Are you connected to the internet?"
                            ),
                            e
                        );
                    }
            }
            throw new HinweisFehler(
                T.X("Die Seite leitet immer weiter um. Ich habe abgebrochen.", "The site keeps redirecting. I stopped.")
            );
        }

        static HinweisFehler Gross() =>
            new HinweisFehler(
                T.X("Die Datei ist größer als erwartet. Ich habe abgebrochen.", "The file is larger than expected. I stopped.")
            );
    }
}
