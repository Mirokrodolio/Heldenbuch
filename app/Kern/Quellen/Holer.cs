using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class NetzFehler : HinweisFehler
    {
        public readonly int Status;

        public NetzFehler(string text, int status = 0, Exception grund = null)
            : base(text, grund)
        {
            Status = status;
        }
    }

    public sealed class Holer : IHoler
    {
        const int Umleitungen = 6,
            Verbinden = 15000,
            Stille = 30000;
        const string Kennung = "Ancaria-Zentrale";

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

        static Holer()
        {
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
            }
            catch (NotSupportedException)
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            }
            if (ServicePointManager.DefaultConnectionLimit < 6)
                ServicePointManager.DefaultConnectionLimit = 6;
        }

        public static bool Gut(string url) =>
            url != null
            && url.Length <= 2000
            && Uri.TryCreate(url, UriKind.Absolute, out var u)
            && u.Scheme == "https"
            && u.UserInfo.Length == 0
            && u.HostNameType == UriHostNameType.Dns
            && Regex.IsMatch(
                u.Host.TrimEnd('.'),
                @"\.(?!(?:local|localhost|internal|lan|home|box|arpa)\z)[^.]+\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
            );

        public bool Offline;

        void Netz(string url)
        {
            if (Offline)
                throw new NetzFehler(
                    T.X(
                        "Dafür müsste ich etwas herunterladen, aber du hast --offline angegeben: ",
                        "I would have to download something for this, but you chose --offline: "
                    ) + Kurz(url)
                );
        }

        public Task<Antwort> Holen(string url, string etag, long maxBytes, CancellationToken ct) =>
            Task.Run(
                () =>
                {
                    Netz(url);
                    using (var m = new MemoryStream())
                    {
                        var a = Los(url, etag, maxBytes, m, null, 90000, ct);
                        if (a.Status != 304)
                            a.Daten = m.ToArray();
                        return a;
                    }
                },
                ct
            );

        public string Laden(string url, string ziel, long maxBytes, Action<long, long> fortschritt, CancellationToken ct)
        {
            Netz(url);
            Directory.CreateDirectory(Path.GetDirectoryName(ziel));
            bool gut = false;
            try
            {
                using (var sha = SHA256.Create())
                {
                    Dateien.Schritt?.Invoke("laden");
                    using (var f = new FileStream(ziel, FileMode.Create, FileAccess.Write, FileShare.None))
                    using (var c = new CryptoStream(f, sha, CryptoStreamMode.Write))
                    {
                        Los(url, null, maxBytes, c, fortschritt, 0, ct);
                        c.FlushFinalBlock();
                        f.Flush(true);
                    }
                    gut = true;
                    return string.Concat(sha.Hash.Select(b => b.ToString("x2")));
                }
            }
            finally
            {
                if (!gut)
                    try
                    {
                        File.Delete(ziel);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
        }

        public void Weiterladen(string url, string ziel, long groesse, string sha, Action<long> fortschritt, CancellationToken ct)
        {
            Netz(url);
            Directory.CreateDirectory(Path.GetDirectoryName(ziel));
            var teil = ziel + ".teil";
            using (var f = new FileStream(teil, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, 1 << 16))
            {
                if (f.Length > groesse)
                    f.SetLength(0);
                bool kam = false;
                for (int leer = 0; f.Length < groesse; )
                {
                    long ab = f.Length;
                    f.Position = ab;
                    Dateien.Schritt?.Invoke("laden");
                    try
                    {
                        Los(url, null, groesse - ab, f, (n, soll) => fortschritt?.Invoke(f.Position), 0, ct, ab, groesse);
                    }
                    catch (NetzFehler e) when (e.Status == 0 && !ct.IsCancellationRequested)
                    {
                        f.Flush();
                        kam |= f.Length > ab;
                        leer = f.Length > ab ? 0 : leer + 1;
                        if (leer > (kam ? Geduld : 1))
                            throw;
                        fortschritt?.Invoke(-1);
                        if (ct.WaitHandle.WaitOne(Pause * (leer + 1)))
                            throw new OperationCanceledException(ct);
                    }
                    f.Flush();
                }
                f.Position = 0;
                string ist;
                using (var s = new SHA256Cng())
                    ist = string.Concat(s.ComputeHash(f).Select(b => b.ToString("x2")));
                ct.ThrowIfCancellationRequested();
                if (ist != sha)
                {
                    f.SetLength(0);
                    throw new NetzFehler(
                        T.X("Die Datei ist beschädigt angekommen. Versuch es noch einmal: ", "The file arrived damaged. Please try again: ")
                            + Path.GetFileName(ziel)
                    );
                }
            }
            Dateien.Einsetzen(teil, ziel);
        }

        public static int Geduld = 4,
            Pause = 1500;

        static Antwort Los(
            string url,
            string etag,
            long max,
            Stream ziel,
            Action<long, long> fortschritt,
            int gesamt,
            CancellationToken ct,
            long ab = 0,
            long ganz = -1
        )
        {
            var ende = gesamt > 0 ? DateTime.UtcNow.AddMilliseconds(gesamt) : DateTime.MaxValue;
            var jetzt = url;
            for (int i = 0; i <= Umleitungen; i++)
            {
                ct.ThrowIfCancellationRequested();
                if (!Gut(jetzt))
                    throw new NetzFehler(
                        i == 0
                            ? T.X(
                                "Diese Adresse nehme ich nicht. Erlaubt sind nur Internetadressen mit https: ",
                                "I do not accept this address. Only internet addresses with https are allowed: "
                            ) + Kurz(jetzt)
                            : T.X(
                                "Die Seite leitet auf eine unsichere Adresse um. Ich habe abgebrochen.",
                                "The site redirects to an insecure address. I stopped."
                            )
                    );
                var u = new Uri(jetzt);
                var r = (HttpWebRequest)WebRequest.Create(test == null ? u : new Uri(test + "/" + u.Host + u.PathAndQuery));
                r.Method = "GET";
                r.AllowAutoRedirect = false;
                r.UserAgent = Kennung;
                r.Accept = "*/*";
                r.Timeout = Verbinden;
                r.ReadWriteTimeout = Stille;
                r.KeepAlive = true;
                r.UseDefaultCredentials = false;
                r.CookieContainer = null;
                if (test != null)
                    r.Proxy = null;
                if (Marke(etag))
                    r.Headers["If-None-Match"] = etag;
                if (ab > 0)
                    r.AddRange(ab);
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
                                    EndUrl = jetzt,
                                };
                            if (s >= 300 && s < 400)
                            {
                                var l = w.Headers["Location"];
                                if (string.IsNullOrEmpty(l) || !Uri.TryCreate(u, l, out var neu))
                                    throw new NetzFehler(
                                        T.X(
                                            "Die Seite antwortet mit einer kaputten Umleitung.",
                                            "The site answers with a broken redirect."
                                        ),
                                        s
                                    );
                                jetzt = neu.AbsoluteUri;
                                continue;
                            }

                            if (s == 206 && ab > 0)
                            {
                                if (
                                    w.ContentLength != ganz - ab
                                    || w.Headers["Content-Range"]
                                        ?.Trim()
                                        .StartsWith("bytes " + ab + "-", StringComparison.OrdinalIgnoreCase) != true
                                )
                                    throw Anders(jetzt);
                                s = 200;
                            }
                            else if (s == 200 && ganz >= 0)
                            {
                                if (w.ContentLength >= 0 && w.ContentLength != ganz)
                                    throw Anders(jetzt);
                                if (ab > 0)
                                {
                                    ziel.SetLength(0);
                                    ab = 0;
                                    max = ganz;
                                }
                            }
                            else if (s == 416 && ab > 0)
                                throw Anders(jetzt);
                            if (s != 200)
                                throw new NetzFehler(
                                    s == 404 || s == 410 ? T.X("Das gibt es dort nicht mehr: ", "This is no longer there: ") + Kurz(jetzt)
                                        : s == 403 || s == 429
                                            ? T.X(
                                                "Der Server lässt gerade nicht noch eine Anfrage zu. Versuch es später noch einmal: ",
                                                "The server does not allow another request right now. Try again later: "
                                            ) + u.Host
                                        : T.X("Der Server meldet Fehler ", "The server reports error ") + s + ": " + u.Host,
                                    s
                                );
                            long soll = w.ContentLength;
                            if (soll > max)
                                throw ZuGross(max);
                            long n = 0;
                            var p = new byte[81920];
                            using (var q = w.GetResponseStream())
                            {
                                int k;
                                while ((k = q.Read(p, 0, p.Length)) > 0)
                                {
                                    ct.ThrowIfCancellationRequested();
                                    n += k;
                                    if (n > max)
                                        throw ZuGross(max);
                                    if (DateTime.UtcNow > ende)
                                        throw new NetzFehler(T.X("Der Server ist zu langsam: ", "The server is too slow: ") + u.Host);
                                    ziel.Write(p, 0, k);
                                    fortschritt?.Invoke(n, soll);
                                }
                            }
                            if (soll >= 0 && n != soll)
                                throw Abgebrochen(null);
                            return new Antwort
                            {
                                Status = 200,
                                Etag = Marke(w.Headers["ETag"]) ? w.Headers["ETag"] : null,
                                EndUrl = jetzt,
                            };
                        }
                    }
                    catch (WebException e)
                    {
                        ct.ThrowIfCancellationRequested();
                        if (
                            e.Status == WebExceptionStatus.ConnectionClosed
                            || e.Status == WebExceptionStatus.ReceiveFailure
                            || e.Status == WebExceptionStatus.KeepAliveFailure
                        )
                            throw Abgebrochen(e);
                        throw e.Status == WebExceptionStatus.TrustFailure || e.Status == WebExceptionStatus.SecureChannelFailure
                            ? new NetzFehler(
                                T.X("Die sichere Verbindung klappt nicht: ", "The secure connection does not work: ") + u.Host,
                                0,
                                e
                            )
                        : e.Status == WebExceptionStatus.Timeout
                            ? new NetzFehler(T.X("Der Server antwortet nicht: ", "The server does not answer: ") + u.Host, 0, e)
                        : new NetzFehler(
                            T.X("Keine Verbindung zu ", "No connection to ")
                                + u.Host
                                + T.X(". Bist du mit dem Internet verbunden?", ". Are you connected to the internet?"),
                            0,
                            e
                        );
                    }
                    catch (IOException e)
                        when (!(e is FileNotFoundException) && e.InnerException is System.Net.Sockets.SocketException
                            || e is IOException && e.InnerException is WebException
                        )
                    {
                        ct.ThrowIfCancellationRequested();
                        throw Abgebrochen(e);
                    }
            }
            throw new NetzFehler(T.X("Die Seite leitet immer weiter um. Ich habe abgebrochen.", "The site keeps redirecting. I stopped."));
        }

        static NetzFehler Anders(string url) =>
            new NetzFehler(
                T.X(
                    "Auf der Seite liegt inzwischen eine andere Datei, die kenne ich nicht: ",
                    "The site now has a different file that I do not know: "
                ) + Path.GetFileName(new Uri(url).AbsolutePath),
                409
            );

        static bool Marke(string e) => !string.IsNullOrEmpty(e) && e.Length <= 300 && e.All(c => c >= ' ' && c < 127);

        static NetzFehler Abgebrochen(Exception e) =>
            new NetzFehler(
                T.X(
                    "Der Download ist mittendrin abgebrochen. Versuch es noch einmal.",
                    "The download stopped in the middle. Please try again."
                ),
                0,
                e
            );

        static NetzFehler ZuGross(long max) =>
            new NetzFehler(
                T.X("Die Datei ist größer als erlaubt (höchstens ", "The file is larger than allowed (at most ")
                    + Dateien.Groesse(max)
                    + ")."
            );

        static string Kurz(string s) =>
            s == null ? ""
            : s.Length <= 120 ? s
            : s.Substring(0, 120) + "…";
    }
}
