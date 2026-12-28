using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Karte
{
    public sealed class KartenServer : IDisposable
    {
        public const int Wunschport = 8477;
        const int HoechstensLive = 8,
            HoechstensVerbindungen = 48,
            HoechstensJeGeraet = 12;
        readonly string spielordner;
        readonly IPAddress ip;
        readonly int wunsch;
        readonly CancellationTokenSource ende = new CancellationTokenSource();
        readonly Dictionary<TcpClient, IPAddress> offen = new Dictionary<TcpClient, IPAddress>();
        readonly Dictionary<string, int> live = new Dictionary<string, int>();
        TcpListener ohr;
        Weltkarte karte;
        KartenDaten daten;
        Spielverbindung spiel;

        readonly object schloss = new object();
        readonly Dictionary<string, object> stand = new Dictionary<string, object> { ["spiel"] = false, ["held"] = null };
        string standText = "{}",
            platzText;
        int standNr,
            platzNr;
        TaskCompletionSource<bool> glocke = NeueGlocke();
        string modell = "";
        List<int> laufende = new List<int>(),
            alle = new List<int>();

        public string Schluessel { get; private set; }
        public int Port { get; private set; }
        public string Adresse => "http://" + ip + ":" + Port + "/" + Schluessel + "/";
        public bool SpielVerbunden => spiel != null && spiel.Verbunden;
        public string Held
        {
            get
            {
                lock (schloss)
                    return stand["held"] as string;
            }
        }
        public int Handys
        {
            get
            {
                lock (live)
                    return live.Count;
            }
        }

        public event Action Gewechselt;

        public KartenServer(string spielordner, IPAddress ip, int port = Wunschport)
        {
            this.spielordner = spielordner;
            this.ip = ip;
            wunsch = port;
        }

        public void Starte()
        {
            if (!File.Exists(Path.Combine(spielordner ?? "", "PAK", "texture.pak")))
                throw new FileNotFoundException(
                    T.X(
                        "Im gewählten Ordner fehlt PAK\\texture.pak. Ist das wirklich dein Spielordner?",
                        "PAK\\texture.pak is missing in the chosen folder. Is this really your game folder?"
                    )
                );
            Schluessel = NeuerSchluessel();
            try
            {
                karte = new Weltkarte(spielordner);
                daten = new KartenDaten(spielordner);
                spiel = new Spielverbindung();
                spiel.Nachricht += AusDemSpiel;
                spiel.Gewechselt += () =>
                {
                    lock (schloss)
                    {
                        stand["spiel"] = spiel.Verbunden;
                        if (!spiel.Verbunden)
                            OhneHeld();
                        Laeute(true);
                    }
                    Gewechselt?.Invoke();
                };
                spiel.Starte();
                for (int i = 0; ; i++)
                {
                    try
                    {
                        ohr = new TcpListener(ip, wunsch == 0 ? 0 : wunsch + i) { ExclusiveAddressUse = true };
                        ohr.Start(32);
                        break;
                    }
                    catch (SocketException) when (i < 9 && wunsch != 0) { }
                }
                Port = ((IPEndPoint)ohr.LocalEndpoint).Port;
                lock (schloss)
                    Laeute(true);
            }
            catch
            {
                Dispose();
                throw;
            }
            Task.Run(Annehmen);
            Task.Run(() =>
            {
                try
                {
                    karte.Vorbereiten();
                }
                catch (Exception e) when (e is IOException || e is ObjectDisposedException || e is AggregateException) { }
            });
        }

        static string NeuerSchluessel()
        {
            const string zeichen = "abcdefghjkmnpqrstuvwxyz23456789";
            var b = new byte[64];
            var s = new StringBuilder();
            using (var z = RandomNumberGenerator.Create())
                while (s.Length < 12)
                {
                    z.GetBytes(b);
                    foreach (byte w in b)
                        if (w < 248 && s.Length < 12)
                            s.Append(zeichen[w % 31]);
                }
            return s.ToString();
        }

        void AusDemSpiel(Dictionary<string, object> m)
        {
            string S(string k) => m.TryGetValue(k, out var v) ? v as string : null;
            double Z(string k) =>
                m.TryGetValue(k, out var v) && v != null && !(v is string) ? Convert.ToDouble(v, CultureInfo.InvariantCulture) : 0;
            List<int> L(string k) =>
                m.TryGetValue(k, out var v) && v is System.Collections.IEnumerable e && !(v is string)
                    ? e.Cast<object>().Take(4000).Select(o => Convert.ToInt32(o, CultureInfo.InvariantCulture)).ToList()
                    : new List<int>();
            bool neu = false;
            lock (schloss)
            {
                switch (S("art"))
                {
                    case "platz":
                        platzText = Json(
                            new Dictionary<string, object>
                            {
                                ["x"] = Math.Round(Z("x"), 1),
                                ["y"] = Math.Round(Z("y"), 1),
                                ["e"] = (int)Z("ebene"),
                                ["l"] = (long)Z("leben"),
                                ["m"] = (long)Z("max"),
                            }
                        );
                        Laeute(false);
                        break;
                    case "stand":
                        neu = stand["held"] == null;
                        string vorher = modell;
                        modell = S("klasse") ?? "";
                        stand["held"] = S("held") ?? "?";
                        stand["stufe"] = (int)Z("stufe");
                        stand["region"] = S("region");
                        stand["zeit"] = S("zeit");
                        if (vorher != modell)
                            Auftragsliste();
                        Laeute(true);
                        break;
                    case "portale":
                        stand["portale"] = (long)Z("maske");
                        Laeute(true);
                        break;
                    case "auftraege":
                        laufende = L("laeuft");
                        alle = L("alle");
                        stand["fertig"] = (int)Z("fertig");
                        stand["aus"] = m.TryGetValue("aus", out var aus) && aus is bool ja && ja;
                        Auftragsliste();
                        Laeute(true);
                        break;
                    case "weg":
                        neu = stand["held"] != null;
                        OhneHeld();
                        Laeute(true);
                        break;
                }
            }
            if (neu)
                Gewechselt?.Invoke();
        }

        void OhneHeld()
        {
            stand["held"] = null;
            platzText = null;
            foreach (var k in new[] { "auftraege", "portale", "fertig", "aus", "region", "zeit" })
                stand.Remove(k);
            laufende = new List<int>();
            alle = new List<int>();
        }

        void Auftragsliste() =>
            stand["auftraege"] = daten
                .Auftraege(modell, laufende, alle)
                .Select(a => new Dictionary<string, object>
                {
                    ["id"] = a.Id,
                    ["t"] = a.Titel,
                    ["p"] = a.Stellen.Select(p => new[] { p.X, p.Y }).ToArray(),
                })
                .ToArray();

        static TaskCompletionSource<bool> NeueGlocke() =>
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        void Laeute(bool ganz)
        {
            if (ganz)
            {
                standText = Json(stand);
                standNr++;
            }
            else
                platzNr++;
            var g = glocke;
            glocke = NeueGlocke();
            g.TrySetResult(true);
        }

        static string Json(object o) => new JavaScriptSerializer { MaxJsonLength = 1 << 22 }.Serialize(o);

        string Festes()
        {
            object B(Kartenblatt b) =>
                new
                {
                    id = b.Id,
                    w = b.Breite,
                    h = b.Hoehe,
                    n = b.Stufen,
                    kx = b.Kx,
                    ky = b.Ky,
                    ox = b.Ox,
                    oy = b.Oy,
                };
            object P(Kartenpunkt p) =>
                new
                {
                    n = p.Name,
                    x = p.X,
                    y = p.Y,
                    b = p.Bit,
                    a = p.Art,
                };
            return Json(
                new
                {
                    stueck = Weltkarte.Stueck,
                    karten = new[] { B(Weltkarte.Spiel), B(Weltkarte.Papier) },
                    orte = daten.Orte.Select(P),
                    portale = daten.Portale.Select(P),
                    haendler = daten.Haendler.Select(P),
                    eingaenge = daten.Eingaenge.Select(p => new[] { p.X, p.Y }),
                }
            );
        }

        async Task Annehmen()
        {
            while (!ende.IsCancellationRequested)
            {
                TcpClient c;
                try
                {
                    c = await ohr.AcceptTcpClientAsync().ConfigureAwait(false);
                }
                catch (Exception e) when (e is ObjectDisposedException || e is InvalidOperationException)
                {
                    return;
                }
                catch (SocketException)
                {
                    if (ende.IsCancellationRequested)
                        return;
                    await Task.Delay(50).ConfigureAwait(false);
                    continue;
                }
                IPAddress wer;
                try
                {
                    wer = ((IPEndPoint)c.Client.RemoteEndPoint).Address;
                }
                catch (Exception e) when (e is SocketException || e is ObjectDisposedException || e is NullReferenceException)
                {
                    c.Close();
                    continue;
                }
                bool zuviel;
                lock (offen)
                {
                    zuviel = offen.Count >= HoechstensVerbindungen || offen.Values.Count(x => x.Equals(wer)) >= HoechstensJeGeraet;
                    if (!zuviel)
                        offen.Add(c, wer);
                }
                if (zuviel)
                {
                    c.Close();
                    continue;
                }
                _ = Task.Run(() => Bediene(c, wer));
            }
        }

        async Task Bediene(TcpClient c, IPAddress wer)
        {
            try
            {
                if (!Heimnetz.IstPrivat(wer))
                    return;
                c.NoDelay = true;
                c.SendTimeout = 10000;
                var s = c.GetStream();
                s.WriteTimeout = 10000;
                var puffer = new Puffer();
                while (!ende.IsCancellationRequested)
                {
                    string kopf = await puffer.Kopf(s, c, ende.Token).ConfigureAwait(false);
                    if (kopf == null || !await Antworte(s, kopf, wer).ConfigureAwait(false))
                        return;
                }
            }
            catch (Exception e)
                when (e is IOException
                    || e is SocketException
                    || e is ObjectDisposedException
                    || e is InvalidOperationException
                    || e is OperationCanceledException
                ) { }
            finally
            {
                lock (offen)
                    offen.Remove(c);
                c.Close();
            }
        }

        sealed class Puffer
        {
            readonly byte[] b = new byte[8192];
            int da,
                frist0 = 4000;

            public async Task<string> Kopf(NetworkStream s, TcpClient c, CancellationToken ende)
            {
                using (var frist = CancellationTokenSource.CreateLinkedTokenSource(ende))
                using (frist.Token.Register(() => c.Close()))
                {
                    frist.CancelAfter(frist0);
                    frist0 = 15000;
                    while (true)
                    {
                        for (int i = 3; i < da; i++)
                            if (b[i] == 10 && b[i - 1] == 13 && b[i - 2] == 10 && b[i - 3] == 13)
                            {
                                string k = Encoding.ASCII.GetString(b, 0, i - 3);
                                da -= i + 1;
                                Buffer.BlockCopy(b, i + 1, b, 0, da);
                                return k;
                            }
                        if (da == b.Length)
                            return null;
                        int n = await s.ReadAsync(b, da, b.Length - da).ConfigureAwait(false);
                        if (n <= 0)
                            return null;
                        da += n;
                    }
                }
            }
        }

        async Task<bool> Antworte(NetworkStream s, string kopf, IPAddress wer)
        {
            var zeilen = kopf.Split(new[] { "\r\n" }, StringSplitOptions.None);
            var erste = zeilen[0].Split(' ');
            if (erste.Length != 3 || !erste[2].StartsWith("HTTP/1."))
            {
                await Sende(s, 400, "text/plain", null, false, false);
                return false;
            }
            bool nurKopf = erste[0] == "HEAD",
                bleibt = erste[2] == "HTTP/1.1";
            string wirt = "";
            for (int i = 1; i < zeilen.Length; i++)
            {
                int p = zeilen[i].IndexOf(':');
                if (p <= 0)
                    continue;
                string n = zeilen[i].Substring(0, p).Trim().ToLowerInvariant(),
                    w = zeilen[i].Substring(p + 1).Trim();
                if (n == "connection" && w.IndexOf("close", StringComparison.OrdinalIgnoreCase) >= 0)
                    bleibt = false;
                if (n == "host")
                    wirt = w;
                if (n == "content-length" && w != "0" || n == "transfer-encoding")
                {
                    await Sende(s, 400, "text/plain", null, false, false);
                    return false;
                }
            }
            if (erste[0] != "GET" && !nurKopf)
            {
                await Sende(s, 405, "text/plain", null, false, false);
                return false;
            }

            if (wirt != ip + ":" + Port)
            {
                await Sende(s, 404, "text/plain", null, nurKopf, false);
                return false;
            }
            string pfad = erste[1];
            int frage = pfad.IndexOf('?');
            if (frage >= 0)
                pfad = pfad.Substring(0, frage);
            var teile = pfad.Split('/');
            if (teile.Length < 2 || !Gleich(teile[1], Schluessel))
            {
                await Task.Delay(300, ende.Token).ConfigureAwait(false);
                await Sende(s, 404, "text/plain", null, nurKopf, false);
                return false;
            }
            string was = string.Join("/", teile.Skip(2));
            if (teile.Length == 2)
            {
                await Schreibe(
                    s,
                    "HTTP/1.1 302 Found\r\nLocation: /"
                        + Schluessel
                        + "/\r\nContent-Length: 0\r\n"
                        + Schutz
                        + (bleibt ? "\r\n" : "Connection: close\r\n\r\n"),
                    null
                );
                return bleibt;
            }
            if (was == "")
            {
                await Sende(s, 200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(HandySeite.Html), nurKopf, bleibt);
                return bleibt;
            }
            if (was == "daten.json")
            {
                await Sende(s, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(Festes()), nurKopf, bleibt);
                return bleibt;
            }
            if (was == "live" && !nurKopf)
            {
                await Live(s, wer.ToString()).ConfigureAwait(false);
                return false;
            }
            if (
                teile.Length == 7
                && teile[2] == "karte"
                && teile[6].EndsWith(".jpg")
                && int.TryParse(teile[4], out int st)
                && int.TryParse(teile[5], out int x)
                && int.TryParse(teile[6].Substring(0, teile[6].Length - 4), out int y)
            )
            {
                var bild = karte.Hole(teile[3], st, x, y);
                await Sende(
                    s,
                    bild == null ? 404 : 200,
                    bild == null ? "text/plain" : "image/jpeg",
                    bild,
                    nurKopf,
                    bleibt,
                    "private, max-age=86400"
                );
                return bleibt;
            }
            await Sende(s, 404, "text/plain", null, nurKopf, bleibt);
            return bleibt;
        }

        const string Schutz =
            "X-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nX-Frame-Options: DENY\r\nCross-Origin-Resource-Policy: same-origin\r\n"
            + "Content-Security-Policy: default-src 'none'; img-src 'self' data:; connect-src 'self'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; base-uri 'none'; form-action 'none'\r\n";

        static Task Sende(NetworkStream s, int code, string art, byte[] inhalt, bool nurKopf, bool bleibt, string merken = "no-store")
        {
            string wort =
                code == 200 ? "OK"
                : code == 404 ? "Not Found"
                : code == 405 ? "Method Not Allowed"
                : "Bad Request";
            inhalt = inhalt ?? Encoding.ASCII.GetBytes(wort);
            return Schreibe(
                s,
                "HTTP/1.1 "
                    + code
                    + " "
                    + wort
                    + "\r\nContent-Type: "
                    + art
                    + "\r\nContent-Length: "
                    + inhalt.Length
                    + "\r\nCache-Control: "
                    + merken
                    + "\r\n"
                    + Schutz
                    + "Connection: "
                    + (bleibt ? "keep-alive" : "close")
                    + "\r\n\r\n",
                nurKopf ? null : inhalt
            );
        }

        static async Task Schreibe(NetworkStream s, string kopf, byte[] inhalt)
        {
            var k = Encoding.ASCII.GetBytes(kopf);
            var b = new byte[k.Length + (inhalt?.Length ?? 0)];
            Buffer.BlockCopy(k, 0, b, 0, k.Length);
            if (inhalt != null)
                Buffer.BlockCopy(inhalt, 0, b, k.Length, inhalt.Length);
            await s.WriteAsync(b, 0, b.Length).ConfigureAwait(false);
        }

        async Task Live(NetworkStream s, string wer)
        {
            lock (live)
            {
                if (live.Values.Sum() >= HoechstensLive)
                    return;
                live.TryGetValue(wer, out int n);
                live[wer] = n + 1;
            }
            Gewechselt?.Invoke();
            try
            {
                await Schreibe(
                    s,
                    "HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\nCache-Control: no-store\r\n"
                        + Schutz
                        + "Connection: close\r\n\r\nretry: 2000\n\n",
                    null
                );
                int a = -1,
                    b = -1;
                while (!ende.IsCancellationRequested)
                {
                    string text = "";
                    Task warte;
                    lock (schloss)
                    {
                        warte = glocke.Task;
                        if (a != standNr)
                        {
                            text += "event: stand\ndata: " + standText + "\n\n";
                            a = standNr;
                        }
                        if (b != platzNr)
                        {
                            if (platzText != null)
                                text += "event: platz\ndata: " + platzText + "\n\n";
                            b = platzNr;
                        }
                    }
                    if (text != "")
                    {
                        await Schreibe(s, "", Encoding.UTF8.GetBytes(text)).ConfigureAwait(false);
                        await Task.Delay(120, ende.Token).ConfigureAwait(false);
                        continue;
                    }
                    if (await Task.WhenAny(warte, Task.Delay(10000, ende.Token)).ConfigureAwait(false) != warte)
                        await Schreibe(s, "event: da\ndata: 1\n\n", null).ConfigureAwait(false);
                }
            }
            finally
            {
                lock (live)
                {
                    if (--live[wer] <= 0)
                        live.Remove(wer);
                }
                if (!ende.IsCancellationRequested)
                    Gewechselt?.Invoke();
            }
        }

        static bool Gleich(string a, string b)
        {
            int d = a.Length ^ b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
                d |= a[i] ^ b[i];
            return d == 0;
        }

        public void Dispose()
        {
            if (ende.IsCancellationRequested)
                return;
            ende.Cancel();
            try
            {
                ohr?.Stop();
            }
            catch (SocketException) { }
            TcpClient[] alle;
            lock (offen)
                alle = offen.Keys.ToArray();
            foreach (var c in alle)
                c.Close();
            spiel?.Dispose();
            karte?.Dispose();
        }
    }
}
