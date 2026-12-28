using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Ancaria.Kern.Netz
{
    internal sealed class Stun
    {
        sealed class Server
        {
            internal string Name;
            internal int Port;
            internal volatile object Ip;
            internal byte[] Id;
            internal int Versuche;
            internal long Um;
            internal Adr Gesehen;
        }

        readonly List<Server> alle = new List<Server>();
        readonly UdpTor tor;
        readonly Action<string> log;
        readonly long start;
        long erste,
            wieder;
        Server haupt;
        internal Adr Aussen;
        internal bool Streng,
            Fertig,
            Eilig;
        static readonly byte[] magie = { 0x21, 0x12, 0xA4, 0x42 };

        internal Stun(NetzUmgebung u, UdpTor tor, Action<string> log, long jetzt)
        {
            this.tor = tor;
            this.log = log;
            start = jetzt;
            foreach (var s in u.Stun)
            {
                var t = s.Split(':');
                var e = new Server { Name = t[0], Port = int.Parse(t[1]) };
                alle.Add(e);
                if (IPAddress.TryParse(e.Name, out var ip))
                    e.Ip = Adr.Zahl(ip);
                else
                    new Thread(() =>
                    {
                        try
                        {
                            var a = Dns.GetHostAddresses(e.Name).FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork);
                            if (a != null)
                                e.Ip = Adr.Zahl(a);
                        }
                        catch (SocketException) { }
                    })
                    {
                        IsBackground = true,
                        Name = "Namen",
                    }.Start();
            }
        }

        void Fragen(Server s, long jetzt)
        {
            if (s.Versuche == 0)
                s.Id = Krypto.Zufall(12);
            var b = new byte[20];
            b[1] = 1;
            magie.CopyTo(b, 4);
            s.Id.CopyTo(b, 8);
            s.Versuche++;
            s.Um = jetzt;
            tor.Senden(b, 20, new Adr((uint)s.Ip, s.Port));
        }

        internal static bool Lesen(byte[] p, int n, byte[] id, out Adr a)
        {
            a = default(Adr);
            if (n < 20 || p[0] != 1 || p[1] != 1 || !Krypto.Gleich(p, 4, magie, 0, 4) || !Krypto.Gleich(p, 8, id, 0, 12))
                return false;
            int l = p[2] << 8 | p[3];
            if ((l & 3) != 0 || 20 + l > n)
                return false;
            bool da = false;
            for (int i = 20; i + 4 <= 20 + l; )
            {
                int art = p[i] << 8 | p[i + 1],
                    k = p[i + 2] << 8 | p[i + 3],
                    v = i + 4;
                if (v + k > 20 + l)
                    return false;
                if (k >= 8 && p[v + 1] == 1 && (art == 0x20 || art == 0x8020 || art == 1 && !da))
                {
                    bool x = art != 1;
                    var w = new byte[6];
                    for (int j = 0; j < 6; j++)
                        w[j] = (byte)(p[v + 2 + j] ^ (x ? magie[j < 2 ? j : j - 2] : 0));
                    a = new Adr((uint)(w[2] << 24 | w[3] << 16 | w[4] << 8 | w[5]), w[0] << 8 | w[1]);
                    da = true;
                    if (x)
                        break;
                }
                i = v + (k + 3 & ~3);
            }
            return da && a.Port != 0 && a.Ip >> 24 != 0 && a.Ip >> 24 < 224;
        }

        internal void Antwort(byte[] p, int n, Adr von, long jetzt)
        {
            foreach (var s in alle)
            {
                if (s.Versuche == 0 || !(s.Ip is uint ip) || ip != von.Ip || !Lesen(p, n, s.Id, out var a))
                    continue;
                if (erste == 0)
                    erste = jetzt;
                s.Gesehen = a;
                if (!Aussen.Da)
                {
                    Aussen = a;
                    haupt = s;
                }
                else if (Fertig && s == haupt)
                {
                    if (!Aussen.Equals(a))
                        log(T.X("Die Internetadresse hat sich geändert.", "The internet address has changed."));
                    Aussen = a;
                    Eilig = false;
                }
                if (!Fertig && alle.Any(x => x.Gesehen.Da && (x.Gesehen.Port != Aussen.Port || x.Gesehen.Ip != Aussen.Ip)))
                    Streng = true;
                return;
            }
        }

        internal void Takt(long jetzt, bool wach)
        {
            if (!Fertig)
            {
                bool offen = false;
                int gesehen = alle.Count(s => s.Gesehen.Da);
                foreach (var s in alle.Where(s => !s.Gesehen.Da && s.Versuche < 4))
                {
                    offen = true;
                    if (s.Ip != null && (s.Versuche == 0 || jetzt - s.Um >= 250000L << s.Versuche))
                        Fragen(s, jetzt);
                }
                if (!offen || gesehen >= 3 || erste != 0 && jetzt - erste > 700000 || jetzt - start > 3000000)
                {
                    Fertig = true;
                    wieder = jetzt;
                    if (alle.Count > 0)
                        log(
                            gesehen
                                + T.X(" von ", " of ")
                                + alle.Count
                                + T.X(" Auskunftsservern haben geantwortet", " address servers have answered")
                                + (Streng ? T.X(", strenger Router.", ", strict router.") : ".")
                        );
                }
            }
            else if (wach && jetzt - wieder > (Eilig ? 2000000 : 15000000))
            {
                wieder = jetzt;
                foreach (var s in alle.Where(s => s.Ip != null && (!Aussen.Da || s == haupt)))
                {
                    s.Versuche = 0;
                    Fragen(s, jetzt);
                }
            }
        }
    }

    internal sealed class Upnp
    {
        const int Miete = 3600;
        readonly NetzUmgebung u;
        readonly List<NetzUmgebung.Karte> karten;
        readonly int port;
        readonly Action<string> log;
        readonly Thread faden;
        readonly ManualResetEvent ende = new ManualResetEvent(false);
        volatile bool fertig,
            offen;
        volatile object aussen;
        internal bool Fertig => fertig;
        internal bool Offen => offen;
        internal Adr Aussen => aussen is Adr a ? a : default(Adr);

        sealed class Dienst
        {
            internal string Art,
                Pfad;
        }

        internal Upnp(NetzUmgebung u, List<NetzUmgebung.Karte> karten, int port, Action<string> log)
        {
            this.u = u;
            this.karten = karten;
            this.port = port;
            this.log = log;
            if (!u.Upnp)
            {
                fertig = true;
                return;
            }
            faden = new Thread(Lauf) { IsBackground = true, Name = "UPnP" };
            faden.Start();
        }

        internal void Schliessen(int ms)
        {
            ende.Set();
            faden?.Join(ms);
        }

        void Lauf()
        {
            try
            {
                if (!Suchen(out var router, out var ich, out var dienste))
                {
                    log(T.X("Kein Router mit UPnP gefunden.", "No router with UPnP found."));
                    return;
                }
                foreach (var d in dienste)
                {
                    var a = Fragen(router, d, "GetExternalIPAddress", "");
                    var ip = a.Item1 == 200 ? Regex.Match(a.Item2, "NewExternalIPAddress[^>]*>\\s*([0-9.]+)\\s*<") : Match.Empty;
                    if (!ip.Success || !IPAddress.TryParse(ip.Groups[1].Value, out var aus))
                        continue;
                    int p = port;
                    for (int versuch = 0; versuch < 3 && !ende.WaitOne(0); versuch++)
                    {
                        a = Oeffnen(router, d, ich, p);
                        if (a.Item1 == 0)
                            Zumachen(router, d, p);
                        if (a.Item1 == 200)
                        {
                            aussen = new Adr(Adr.Zahl(aus), p);
                            offen = true;
                            fertig = true;
                            log(
                                T.X(
                                    "Der Router hat den Port geöffnet (für eine Stunde, wird verlängert).",
                                    "The router has opened the port (for one hour, will be extended)."
                                )
                            );
                            for (int pause = u.UpnpErneuern; !ende.WaitOne(pause); )
                                pause = Oeffnen(router, d, ich, p).Item1 == 200 ? u.UpnpErneuern : Math.Min(u.UpnpErneuern, 60000);
                            bool zu = Zumachen(router, d, p);
                            offen = false;
                            log(
                                zu
                                    ? T.X("Port im Router wieder geschlossen.", "Port in the router closed again.")
                                    : T.X(
                                        "Der Router schließt den Port nicht, er läuft in höchstens einer Stunde ab.",
                                        "The router does not close the port, it expires within one hour."
                                    )
                            );
                            return;
                        }
                        if (!Regex.IsMatch(a.Item2, "errorCode[^>]*>\\s*718\\s*<"))
                            break;
                        p = u.Port + 100 + (versuch * 977 + Environment.TickCount & 0x7FFFFFFF) % 1000;
                    }
                }
                log(T.X("Der Router öffnet keinen Port (UPnP nicht erlaubt).", "The router opens no port (UPnP not allowed)."));
            }
            catch (Exception e)
            {
                log("UPnP: " + e.GetType().Name);
            }
            finally
            {
                fertig = true;
            }
        }

        bool Suchen(out IPEndPoint router, out uint ich, out List<Dienst> dienste)
        {
            router = null;
            ich = 0;
            dienste = null;
            var s = new List<KeyValuePair<Socket, uint>>();
            try
            {
                foreach (var k in karten.Where(k => k.Maske != 0xFFFFFFFF && Adr.IstZuhause(k.Ip)))
                    try
                    {
                        var x = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                        x.Bind(new IPEndPoint(u.Testkarte != null ? IPAddress.Loopback : Adr.Adresse(k.Ip), 0));
                        s.Add(new KeyValuePair<Socket, uint>(x, k.Ip));
                    }
                    catch (SocketException) { }
                if (s.Count == 0)
                    return false;
                for (int runde = 0; runde < 4 && !ende.WaitOne(0); runde++)
                {
                    if (runde < 3)
                        foreach (var x in s)
                        foreach (
                            var ziel in new[]
                            {
                                "urn:schemas-upnp-org:device:InternetGatewayDevice:1",
                                "urn:schemas-upnp-org:device:InternetGatewayDevice:2",
                                "urn:schemas-upnp-org:service:WANIPConnection:1",
                            }
                        )
                            try
                            {
                                x.Key.SendTo(
                                    Encoding.ASCII.GetBytes(
                                        "M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 1\r\nST: "
                                            + ziel
                                            + "\r\n\r\n"
                                    ),
                                    u.SsdpZiel
                                );
                            }
                            catch (SocketException) { }
                    var lese = s.Select(x => x.Key).ToList();
                    Socket.Select(lese, null, null, 700000);
                    foreach (var x in lese)
                    {
                        var b = new byte[2048];
                        EndPoint von = new IPEndPoint(IPAddress.Any, 0);
                        int n;
                        try
                        {
                            n = x.ReceiveFrom(b, ref von);
                        }
                        catch (SocketException)
                        {
                            continue;
                        }
                        var t = Encoding.ASCII.GetString(b, 0, n);
                        var m = Regex.Match(
                            t,
                            "^LOCATION:\\s*http://([0-9.]+)(?::([0-9]{1,5}))?(/\\S*)?\\s*$",
                            RegexOptions.IgnoreCase | RegexOptions.Multiline
                        );
                        var wer = ((IPEndPoint)von).Address;
                        if (!t.StartsWith("HTTP/1.") || !m.Success || m.Groups[1].Value != wer.ToString() || !Adr.IstZuhause(Adr.Zahl(wer)))
                            continue;
                        int tuer = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 80;
                        if (tuer < 1 || tuer > 65535)
                            continue;
                        var r = new IPEndPoint(wer, tuer);
                        var a = Http(r, "GET", m.Groups[3].Success ? m.Groups[3].Value : "/", null, null);
                        if (a.Item1 != 200)
                            continue;
                        var d = Dienste(a.Item2, r);
                        if (d.Count == 0)
                            continue;
                        router = r;
                        ich = s.First(y => y.Key == x).Value;
                        dienste = d;
                        return true;
                    }
                }
                return false;
            }
            finally
            {
                foreach (var x in s)
                    x.Key.Dispose();
            }
        }

        static List<Dienst> Dienste(string xml, IPEndPoint r)
        {
            var l = new List<Dienst>();
            foreach (Match m in Regex.Matches(xml, "<service>(.*?)</service>", RegexOptions.Singleline))
            {
                var art = Regex.Match(m.Groups[1].Value, "<serviceType>\\s*([A-Za-z0-9:._-]+)\\s*<").Groups[1].Value;
                var pfad = Regex.Match(m.Groups[1].Value, "<controlURL>\\s*([^\\s<]+)\\s*<").Groups[1].Value;
                if (!art.Contains(":WANIPConnection:") && !art.Contains(":WANPPPConnection:") || pfad == "")
                    continue;
                var v = Regex.Match(pfad, "^http://([0-9.]+)(?::([0-9]{1,5}))?(/.*)?$", RegexOptions.IgnoreCase);
                if (v.Success)
                {
                    if (v.Groups[1].Value != r.Address.ToString() || (v.Groups[2].Success ? int.Parse(v.Groups[2].Value) : 80) != r.Port)
                        continue;
                    pfad = v.Groups[3].Success ? v.Groups[3].Value : "/";
                }
                else if (pfad[0] != '/')
                    pfad = "/" + pfad;
                l.Add(new Dienst { Art = art, Pfad = pfad });
                if (l.Count == 2)
                    break;
            }
            return l;
        }

        Tuple<int, string> Oeffnen(IPEndPoint r, Dienst d, uint ich, int aussenPort) =>
            Fragen(
                r,
                d,
                "AddPortMapping",
                "<NewRemoteHost></NewRemoteHost><NewExternalPort>"
                    + aussenPort
                    + "</NewExternalPort><NewProtocol>UDP</NewProtocol><NewInternalPort>"
                    + port
                    + "</NewInternalPort><NewInternalClient>"
                    + Adr.Adresse(ich)
                    + "</NewInternalClient><NewEnabled>1</NewEnabled><NewPortMappingDescription>Ancaria-Einladung</NewPortMappingDescription><NewLeaseDuration>"
                    + Miete
                    + "</NewLeaseDuration>"
            );

        static bool Zumachen(IPEndPoint r, Dienst d, int aussenPort)
        {
            for (int i = 0; i < 2; i++)
            {
                var z = Fragen(
                    r,
                    d,
                    "DeletePortMapping",
                    "<NewRemoteHost></NewRemoteHost><NewExternalPort>" + aussenPort + "</NewExternalPort><NewProtocol>UDP</NewProtocol>"
                );
                if (z.Item1 == 200 || Regex.IsMatch(z.Item2, "errorCode[^>]*>\\s*714\\s*<"))
                    return true;
                if (z.Item1 != 0)
                    return false;
            }
            return false;
        }

        static Tuple<int, string> Fragen(IPEndPoint r, Dienst d, string was, string werte) =>
            Http(
                r,
                "POST",
                d.Pfad,
                "\"" + d.Art + "#" + was + "\"",
                "<?xml version=\"1.0\"?>\r\n<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\"><s:Body><u:"
                    + was
                    + " xmlns:u=\""
                    + d.Art
                    + "\">"
                    + werte
                    + "</u:"
                    + was
                    + "></s:Body></s:Envelope>\r\n"
            );

        static Tuple<int, string> Http(IPEndPoint r, string wie, string pfad, string aktion, string inhalt)
        {
            try
            {
                return HttpEinmal(r, wie, pfad, aktion, inhalt);
            }
            catch (Exception e) when (e is SocketException || e is IOException || e is InvalidOperationException)
            {
                return Tuple.Create(0, "");
            }
        }

        static Tuple<int, string> HttpEinmal(IPEndPoint r, string wie, string pfad, string aktion, string inhalt)
        {
            using (var c = new TcpClient(AddressFamily.InterNetwork))
            {
                var w = c.BeginConnect(r.Address, r.Port, null, null);
                if (!w.AsyncWaitHandle.WaitOne(2000))
                    return Tuple.Create(0, "");
                try
                {
                    c.EndConnect(w);
                }
                catch (SocketException)
                {
                    return Tuple.Create(0, "");
                }
                c.ReceiveTimeout = c.SendTimeout = 2500;
                var s = c.GetStream();
                var k = Encoding.UTF8.GetBytes(inhalt ?? "");
                var h = Encoding.ASCII.GetBytes(
                    wie
                        + " "
                        + pfad
                        + " HTTP/1.1\r\nHost: "
                        + r
                        + "\r\nConnection: close\r\n"
                        + (
                            inhalt == null
                                ? ""
                                : "Content-Type: text/xml; charset=\"utf-8\"\r\nSOAPAction: "
                                    + aktion
                                    + "\r\nContent-Length: "
                                    + k.Length
                                    + "\r\n"
                        )
                        + "\r\n"
                );
                s.Write(h, 0, h.Length);
                if (k.Length > 0)
                    s.Write(k, 0, k.Length);
                var m = new MemoryStream();
                var b = new byte[4096];
                int n,
                    laenge = -1,
                    kopf = -1;
                var bis = Environment.TickCount + 4000;
                try
                {
                    while (m.Length < 0x20000 && Environment.TickCount - bis < 0 && (n = s.Read(b, 0, b.Length)) > 0)
                    {
                        m.Write(b, 0, n);
                        var t = Encoding.ASCII.GetString(m.GetBuffer(), 0, (int)m.Length);
                        if (kopf < 0 && (kopf = t.IndexOf("\r\n\r\n", StringComparison.Ordinal)) >= 0)
                        {
                            var l = Regex.Match(
                                t.Substring(0, kopf),
                                "^Content-Length:\\s*([0-9]{1,7})",
                                RegexOptions.IgnoreCase | RegexOptions.Multiline
                            );
                            if (l.Success)
                                laenge = int.Parse(l.Groups[1].Value);
                        }
                        if (kopf >= 0 && laenge >= 0 && m.Length >= kopf + 4 + laenge)
                            break;
                    }
                }
                catch (IOException) { }
                var a = Encoding.UTF8.GetString(m.GetBuffer(), 0, (int)m.Length);
                var z = Regex.Match(a, "^HTTP/1\\.[01] ([0-9]{3})");
                if (!z.Success || kopf < 0)
                    return Tuple.Create(0, "");
                var rumpf = a.Substring(kopf + 4);
                if (Regex.IsMatch(a.Substring(0, kopf), "^Transfer-Encoding:\\s*chunked", RegexOptions.IgnoreCase | RegexOptions.Multiline))
                    rumpf = Regex.Replace(rumpf, "(^|\r\n)[0-9A-Fa-f]{1,6}[^\r\n]*\r\n", "");
                return Tuple.Create(int.Parse(z.Groups[1].Value), rumpf);
            }
        }
    }
}
