using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Ancaria.Kern.Netz
{
    public enum Lage
    {
        Vorbereiten,
        CodeBereit,
        Suche,
        AntwortZeigen,
        Verbunden,
        Unterbrochen,
        Fehler,
    }

    public enum Grund
    {
        Keiner,
        StrengerRouter,
        NurHeimnetz,
        CodeNeu,
        FreundWeg,
        FreundBeendet,
        KeinWeg,
        KeinInternet,
        CodeVergeben,
        AndereFassung,
        Beendet,
        KeinPort,
    }

    public sealed class PlatzBild
    {
        public int Nr { get; internal set; }
        public Lage Lage { get; internal set; }
        public Grund Grund { get; internal set; }
        public string Code { get; internal set; } = "";
        public string Antwort { get; internal set; } = "";
        public int Ping { get; internal set; } = -1;

        public Steckbrief Anderer { get; internal set; }
        public int Spielverbindungen { get; internal set; }
        public long KbRaus { get; internal set; }
        public long KbRein { get; internal set; }
    }

    public sealed class SitzungsBild
    {
        public bool Gast { get; internal set; }
        public IReadOnlyList<PlatzBild> Plaetze { get; internal set; } = new PlatzBild[0];

        public Ansage Spiel { get; internal set; }

        public bool ServerOhneMeldung { get; internal set; }

        public bool InDerListe { get; internal set; }
        public string Tuer { get; internal set; } = "";
        public bool Kaputt { get; internal set; }
    }

    public sealed class Sitzung : IDisposable
    {
        public const int MaxFreunde = 3;
        const byte Fassung = 1,
            PKlopf = 0xE0,
            PHallo = 0xE1,
            PWillkommen = 0xE2,
            WVergeben = 1,
            WFassung = 2,
            NSteckbrief = 1,
            NSpiel = 2,
            NKeinSpiel = 3;
        const int KopfErst = 1 + 16 + 16 + Tausch.Laenge + 6,
            KopfDaten = 11,
            LHallo = 1 + 16 + Tausch.Laenge,
            LWillkommen = 2 + 16 + 16 + Tausch.Laenge,
            LKlopf = 2;

        sealed class Platz
        {
            internal int Nr;
            internal Code Code;
            internal bool CodeOk,
                NurHeim,
                War,
                Geaendert,
                Weg;
            internal byte[] KHand,
                KPsk;
            internal ulong Kennung;
            internal byte[] Keks = Krypto.Zufall(32),
                Np = Krypto.Zufall(16),
                Nh;
            internal Tausch T = new Tausch();
            internal long HalloUm,
                WahlUm,
                SeitVersuch,
                KlopfUm,
                KlopfSeit;
            internal int Hallos,
                Rang;
            internal Adr Wahl,
                Klopf,
                Zuletzt;
            internal byte[] WahlPub;
            internal Grund Abgelehnt;
            internal Leitung L;
            internal Steckbrief Anderer;
            internal bool Verbunden;
            internal byte[] SpielRaus;
            internal long RausSumme,
                ReinSumme;

            internal Platz(ulong geheimnis)
            {
                Code.Geheimnis = geheimnis;
                var k = Krypto.Strecken(geheimnis);
                KHand = Krypto.Teil(k, "Hand");
                KPsk = Krypto.Teil(k, "Verbindung");
                var t = Krypto.Teil(k, "Antwort");
                Kennung = (ulong)(t[0] | t[1] << 8);
            }
        }

        readonly NetzUmgebung u;
        readonly bool gast;
        volatile Steckbrief ich;
        readonly Thread faden;
        readonly ConcurrentQueue<Action> auftraege = new ConcurrentQueue<Action>();
        readonly List<Platz> plaetze = new List<Platz>();
        readonly object schloss = new object();
        readonly List<KeyValuePair<int, Platz>> bekannt = new List<KeyValuePair<int, Platz>>();
        volatile bool ende;
        volatile SitzungsBild stand = new SitzungsBild();
        string merkmal = "";
        long jetzt,
            start,
            gezeigt;
        int raten = 1000,
            naechsteNr;
        long ratenUm;
        UdpTor tor;
        Stun stun;
        Upnp upnp;
        List<NetzUmgebung.Karte> karten;
        SpielSuche suche;
        Tuer tuer;
        long tuerWieder;
        Ansage fern;
        volatile bool frei;
        readonly byte[] puffer = new byte[2100];

        public event Action Geaendert;

        public event Action<string> Protokoll;
        public SitzungsBild Stand => stand;
        public bool Gast => gast;
        public Steckbrief Eigener => ich;

        Sitzung(NetzUmgebung u, bool gast, Steckbrief ich)
        {
            this.u = u.Kopie();
            this.gast = gast;
            this.ich = ich ?? new Steckbrief();
            stand = new SitzungsBild { Gast = gast };
            this.u.ListenPort = u.Testrouter == null && !IPAddress.IsLoopback(u.Binden) ? this.ich.Liste : u.ListenPort;
            this.u.MeldePort = u.Testrouter == null && !IPAddress.IsLoopback(u.Binden) ? this.ich.Meldeport : u.MeldePort;
            faden = new Thread(Lauf)
            {
                IsBackground = true,
                Name = gast ? "Einladung (Freund)" : "Einladung (Gastgeber)",
                Priority = ThreadPriority.AboveNormal,
            };
        }

        public static Sitzung AlsGastgeber(NetzUmgebung u, Steckbrief ich)
        {
            var s = new Sitzung(u, false, ich);
            return s;
        }

        public void Starten()
        {
            if (!faden.IsAlive)
                faden.Start();
        }

        public enum CodeUrteil
        {
            Einladung,
            Antwort,
            Leer,
            Unvollstaendig,
            Falsch,
            AndereFassung,
            PaketCode,
        }

        public static CodeUrteil Pruefen(string text)
        {
            if ((text ?? "").IndexOf("ANC1-", StringComparison.OrdinalIgnoreCase) >= 0)
                return CodeUrteil.PaketCode;
            switch (Code.Finden(text, out var c))
            {
                case Code.Ergebnis.Gut:
                    return c.Antwort ? CodeUrteil.Antwort : CodeUrteil.Einladung;
                case Code.Ergebnis.Leer:
                    return CodeUrteil.Leer;
                case Code.Ergebnis.Unvollstaendig:
                    return CodeUrteil.Unvollstaendig;
                case Code.Ergebnis.AndereFassung:
                    return CodeUrteil.AndereFassung;
                default:
                    return CodeUrteil.Falsch;
            }
        }

        public static Sitzung AlsGast(NetzUmgebung u, string code, Steckbrief ich)
        {
            if (Code.Finden(code, out var c) != Code.Ergebnis.Gut || c.Antwort)
                return null;
            var s = new Sitzung(u, true, ich);
            s.naechsteNr = 1;
            s.auftraege.Enqueue(() =>
            {
                s.plaetze.Add(
                    new Platz(c.Geheimnis)
                    {
                        Nr = 1,
                        Code = c,
                        CodeOk = true,
                        SeitVersuch = s.jetzt,
                    }
                );
                s.jetzt = Uhr();
                s.plaetze[0].SeitVersuch = s.jetzt;
            });
            return s;
        }

        public int Einladen()
        {
            int nr;
            lock (schloss)
            {
                if (gast || belegt >= MaxFreunde)
                    return 0;
                belegt++;
                nr = ++naechsteNr;
            }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                ulong g = 0;
                foreach (var b in Krypto.Zufall(7))
                    g = g << 8 | b;
                var p = new Platz(g) { Nr = nr };
                lock (schloss)
                    bekannt.Add(new KeyValuePair<int, Platz>(nr, p));
                auftraege.Enqueue(() => plaetze.Add(p));
            });
            return nr;
        }

        int belegt;

        public void Entfernen(int nr) =>
            auftraege.Enqueue(() =>
            {
                var p = plaetze.FirstOrDefault(x => x.Nr == nr);
                if (p == null)
                    return;
                if (p.L != null && p.L.Sicher)
                    for (int i = 0; i < 3; i++)
                        p.L.Verabschieden(jetzt);
                Trennen(p, T.X("Einladung zurückgenommen", "invitation taken back"));
                p.T.Dispose();
                plaetze.Remove(p);
                lock (schloss)
                {
                    bekannt.RemoveAll(x => x.Key == nr);
                    belegt--;
                }
            });

        public bool AntwortEingeben(string text)
        {
            if (Code.Finden(text, out var c) != Code.Ergebnis.Gut || !c.Antwort)
                return false;
            Platz p;
            lock (schloss)
                p = bekannt.Select(x => x.Value).FirstOrDefault(x => x.Kennung == c.Geheimnis);
            if (p == null)
                return false;
            auftraege.Enqueue(() =>
            {
                if (p.Verbunden)
                    return;
                p.Klopf = c.Wo;
                p.KlopfSeit = jetzt;
                p.KlopfUm = 0;
                p.Abgelehnt = Grund.Keiner;
                Log(T.X("Antwort eingegeben, ich klopfe bei dem Freund an.", "Answer entered, I am knocking at the friend."));
            });
            return true;
        }

        public void Freigeben()
        {
            frei = true;
        }

        public void Aktualisieren(Steckbrief neu)
        {
            ich = neu;
            auftraege.Enqueue(() =>
            {
                foreach (var p in plaetze)
                    if (p.Verbunden)
                        p.L.Schicken(NSteckbrief, neu.Packen());
                merkmal = "";
            });
        }

        public bool Freigegeben => frei;

        public void Beenden(int ms)
        {
            ende = true;
            if (faden.IsAlive && Thread.CurrentThread != faden)
                faden.Join(ms);
        }

        public void Dispose() => Beenden(4000);

        static readonly double jeTick = 1e6 / Stopwatch.Frequency;

        static long Uhr() => (long)(Stopwatch.GetTimestamp() * jeTick) + 1;

        void Log(string t)
        {
            try
            {
                Protokoll?.Invoke(DateTime.Now.ToString("HH:mm:ss ") + t);
            }
            catch (Exception) { }
        }

        void Lauf()
        {
            try
            {
                jetzt = start = ratenUm = Uhr();
                tor = new UdpTor(u);
                karten = u.Karten();
                stun = new Stun(u, tor, Log, jetzt);
                if (!gast)
                {
                    upnp = new Upnp(u, karten, tor.EigenerPort, Log);
                    suche = new SpielSuche(u.MeldePort);
                }
                while (!ende)
                {
                    while (auftraege.TryDequeue(out var a))
                        a();
                    Runde();
                    if (jetzt - gezeigt >= 100000)
                    {
                        gezeigt = jetzt;
                        Zeigen();
                    }
                }
                Abschied();
            }
            catch (Exception e) when (!(e is ThreadAbortException))
            {
                Log(T.X("Fehler: ", "Error: ") + e.GetType().Name + (e is SocketException s ? " " + s.SocketErrorCode : ""));
                stand = new SitzungsBild { Gast = gast, Kaputt = true };
                try
                {
                    Geaendert?.Invoke();
                }
                catch (Exception) { }
            }
            finally
            {
                foreach (var p in plaetze)
                {
                    p.L?.Ende();
                    p.T.Dispose();
                }
                tuer?.Dispose();
                suche?.Dispose();
                tor?.Dispose();
                upnp?.Schliessen(2500);
            }
        }

        void Abschied()
        {
            long bis = Uhr() + 700000;
            foreach (var p in plaetze.Where(p => p.L != null && p.L.Sicher))
            {
                while (!p.L.AllesRaus && Uhr() < bis && Uhr() - p.L.Gehoert < Leitung.Stille)
                    Runde();
                for (int i = 0; i < 3; i++)
                {
                    p.L.Verabschieden(Uhr());
                    Thread.Sleep(10);
                }
            }
            if (upnp != null)
                upnp.Schliessen(2500);
            Log(T.X("Beendet.", "Ended."));
        }

        void Runde()
        {
            var r = new ArrayList { tor.S };
            var w = new ArrayList();
            var x = new ArrayList();
            long warten = 20000;
            bool alleSicher = plaetze.Count > 0;
            if (suche != null)
                r.Add(suche.S);
            if (tuer != null)
            {
                r.Add(tuer.Lauscher);
                r.Add(tuer.Melder);
            }
            foreach (var p in plaetze)
            {
                if (p.L == null || !p.L.Sicher)
                {
                    alleSicher = false;
                    continue;
                }
                foreach (var t in p.L.S)
                {
                    if (!t.Benutzt || t.S == null)
                        continue;
                    if (t.Waehlt)
                    {
                        w.Add(t.S);
                        x.Add(t.S);
                    }
                    else
                    {
                        if (t.KannLesen)
                            r.Add(t.S);
                        if (t.Voll)
                            w.Add(t.S);
                    }
                }
            }
            if (alleSicher)
                warten = plaetze.Min(p => p.L.Warten(jetzt));
            else
                foreach (var p in plaetze)
                    if (p.L != null)
                        warten = Math.Min(warten, p.L.Warten(jetzt));
            try
            {
                Socket.Select(r, w.Count > 0 ? w : null, x.Count > 0 ? x : null, (int)Math.Max(warten, 1000));
            }
            catch (SocketException)
            {
                Thread.Sleep(5);
                r.Clear();
                w.Clear();
                x.Clear();
            }
            jetzt = Uhr();
            foreach (var p in plaetze)
                if (p.L != null)
                    foreach (var t in p.L.S)
                    {
                        if (!t.Benutzt || t.S == null)
                            continue;
                        if (t.Waehlt)
                        {
                            if (x.Contains(t.S))
                            {
                                Log(T.X("Das Spiel nimmt gerade keine Verbindung an.", "The game does not accept connections right now."));
                                t.Abbrechen();
                            }
                            else if (w.Contains(t.S))
                            {
                                t.Waehlt = false;
                                Log(T.X("Verbindung zum Spiel steht.", "Connected to the game."));
                                p.L.Schreiben(t, jetzt);
                            }
                        }
                        else
                        {
                            if (w.Contains(t.S))
                                p.L.Schreiben(t, jetzt);
                            if (t.S != null && r.Contains(t.S))
                                p.L.Lesen(t);
                        }
                    }
            if (tuer != null)
            {
                if (r.Contains(tuer.Lauscher))
                    Annehmen();
                if (r.Contains(tuer.Melder))
                    tuer.Nachfragen(Zeigbar ? fern : null);
            }
            if (suche != null)
            {
                if (r.Contains(suche.S))
                    suche.Lesen(jetzt);
                suche.Takt(jetzt);
            }
            if (r.Contains(tor.S))
                Empfangen();
            Takt();
            foreach (var p in plaetze)
                if (p.L != null && p.L.Sicher)
                    p.L.Spuelen(jetzt);
        }

        bool Zeigbar =>
            frei
            && fern != null
            && plaetze.Count > 0
            && plaetze[0].L != null
            && plaetze[0].L.Sicher
            && jetzt - plaetze[0].L.Gehoert < Leitung.Stille;

        void Annehmen()
        {
            Socket s;
            try
            {
                s = tuer.Lauscher.Accept();
            }
            catch (SocketException)
            {
                return;
            }
            if (!Zeigbar || !plaetze[0].L.Annehmen(s))
            {
                s.Dispose();
                return;
            }
            Log(T.X("Das Spiel verbindet sich mit dem Gastgeber.", "The game connects to the host."));
        }

        void Empfangen()
        {
            for (int i = 0; i < 400; i++)
            {
                int n = tor.Lesen(puffer, out var von);
                if (n == 0)
                    return;
                if (n < 20)
                    continue;
                switch (puffer[0])
                {
                    case 1:
                        stun.Antwort(puffer, n, von, jetzt);
                        break;
                    case PKlopf:
                        if (gast)
                            Klopfen(n, von);
                        break;
                    case PHallo:
                        if (!gast)
                            Hallo(n, von);
                        break;
                    case PWillkommen:
                        if (gast)
                            Willkommen(n, von);
                        break;
                    case Leitung.PErst:
                        if (!gast)
                            Erstes(n, von);
                        break;
                    case Leitung.PDaten:
                    {
                        uint nr = ChaPoly.L32(puffer, 1);
                        foreach (var p in plaetze)
                            if (p.L != null && p.L.Nummer == nr)
                            {
                                Rein(p, n, KopfDaten, von);
                                break;
                            }
                        break;
                    }
                }
            }
        }

        void Rein(Platz p, int n, int kopf, Adr von)
        {
            bool vorher = p.L.Sicher && p.Verbunden;
            if (p.L.Paket(puffer, n, kopf, von, jetzt) && !vorher)
                Steht(p);
        }

        void HandSenden(Platz p, byte art, byte[] inhalt, Adr an)
        {
            var b = new byte[17 + inhalt.Length + 16];
            b[0] = art;
            Krypto.Zufall(16).CopyTo(b, 1);
            inhalt.CopyTo(b, 17);
            ChaPoly.Versiegeln(ChaPoly.HCha(p.KHand, b, 1), new byte[12], b, 0, 17, inhalt.Length);
            tor.Senden(b, b.Length, an);
        }

        Platz HandOeffnen(int n, int inhalt, out byte[] b)
        {
            b = null;
            if (n != 17 + inhalt + 16)
                return null;
            foreach (var p in plaetze)
            {
                if (raten <= 0)
                    return null;
                raten--;
                var k = new byte[n];
                Array.Copy(puffer, k, n);
                if (ChaPoly.Oeffnen(ChaPoly.HCha(p.KHand, k, 1), new byte[12], k, 0, 17, inhalt))
                {
                    raten++;
                    b = new byte[inhalt];
                    Array.Copy(k, 17, b, 0, inhalt);
                    return p;
                }
            }
            return null;
        }

        void HalloAn(Platz p, Adr an)
        {
            var b = new byte[LHallo];
            b[0] = Fassung;
            p.Np.CopyTo(b, 1);
            p.T.Oeffentlich.CopyTo(b, 17);
            HandSenden(p, PHallo, b, an);
        }

        void KlopfAn(Platz p, Adr an) => HandSenden(p, PKlopf, new byte[] { Fassung, 0 }, an);

        static byte[] Nh(Platz p, byte[] b, int np, int pub)
        {
            var a = new byte[16];
            Array.Copy(b, np, a, 0, 16);
            var q = new byte[Tausch.Laenge];
            Array.Copy(b, pub, q, 0, q.Length);
            return Krypto.Hmac(p.Keks, a, q).Take(16).ToArray();
        }

        bool Vergeben(Platz p, byte[] b, int np) =>
            p.L != null && p.L.Sicher && jetzt - p.L.Gehoert < Leitung.Stille && !Krypto.Gleich(b, np, p.Np, 0, 8);

        void Hallo(int n, Adr von)
        {
            var p = HandOeffnen(n, LHallo, out var b);
            if (p == null)
                return;
            var w = new byte[LWillkommen];
            w[0] = Fassung;
            w[1] =
                b[0] != Fassung ? WFassung
                : Vergeben(p, b, 1) ? WVergeben
                : (byte)0;
            Array.Copy(b, 1, w, 2, 16);
            Nh(p, b, 1, 17).CopyTo(w, 18);
            p.T.Oeffentlich.CopyTo(w, 34);
            HandSenden(p, PWillkommen, w, von);
        }

        void Willkommen(int n, Adr von)
        {
            var p = HandOeffnen(n, LWillkommen, out var b);
            if (p == null || p.L != null || !Krypto.Gleich(b, 2, p.Np, 0, 16))
                return;
            p.Abgelehnt =
                b[0] != Fassung || (b[1] & WFassung) != 0 ? Grund.AndereFassung
                : (b[1] & WVergeben) != 0 ? Grund.CodeVergeben
                : Grund.Keiner;
            if (p.Abgelehnt != Grund.Keiner)
                return;
            int rang =
                von.DieserPc ? 0
                : von.Zuhause ? 1
                : 2;
            if (p.WahlUm != 0 && rang >= p.Rang)
                return;
            p.Wahl = von;
            p.Rang = rang;
            p.WahlUm =
                jetzt
                + (
                    rang == 0 ? 0
                    : rang == 1 ? 60000
                    : 300000
                );
            p.Nh = b.Skip(18).Take(16).ToArray();
            p.WahlPub = b.Skip(34).Take(Tausch.Laenge).ToArray();
        }

        void Klopfen(int n, Adr von)
        {
            var p = HandOeffnen(n, LKlopf, out _);
            if (p == null)
                return;
            p.Klopf = von;
            if (p.L == null && p.WahlUm == 0 && jetzt - p.KlopfUm >= 100000)
            {
                p.KlopfUm = jetzt;
                HalloAn(p, von);
            }
        }

        byte[][] Schluessel(Platz p, byte[] geheim, byte[] np, byte[] nh, byte[] pubGast, byte[] pubWirt)
        {
            var k = Krypto.Hmac(p.KPsk, geheim, np, nh, pubGast, pubWirt);
            return new[] { Krypto.Teil(k, "hin"), Krypto.Teil(k, "her"), Krypto.Teil(k, "Nummer") };
        }

        void Erstes(int n, Adr von)
        {
            if (n < KopfErst + 16)
                return;
            foreach (var p in plaetze)
            {
                if (p.L != null && Krypto.Gleich(puffer, 1, p.Np, 0, 16) && p.Nh != null && Krypto.Gleich(puffer, 17, p.Nh, 0, 16))
                {
                    Rein(p, n, KopfErst, von);
                    return;
                }
                if (!Krypto.Gleich(Nh(p, puffer, 1, 33), 0, puffer, 17, 16))
                    continue;
                if (raten <= 0)
                    return;
                raten--;
                var np = puffer.Skip(1).Take(16).ToArray();
                var nh = puffer.Skip(17).Take(16).ToArray();
                var pub = puffer.Skip(33).Take(Tausch.Laenge).ToArray();
                var geheim = p.T.Gemeinsam(pub, 0);
                if (geheim == null)
                    return;
                var k = Schluessel(p, geheim, np, nh, pub, p.T.Oeffentlich);
                var l = NeueLeitung(p, false, k, null, von);
                if (!l.Paket(puffer, n, KopfErst, von, jetzt))
                {
                    l.Ende();
                    return;
                }
                raten++;
                if (Vergeben(p, np, 0))
                {
                    l.Ende();
                    return;
                }
                if (p.L != null)
                    Trennen(p, T.X("der Freund meldet sich neu", "the friend connects again"));
                p.L = l;
                p.Np = np;
                p.Nh = nh;
                p.Keks = Krypto.Zufall(32);
                p.T.Dispose();
                p.T = new Tausch();
                Steht(p);
                return;
            }
        }

        Leitung NeueLeitung(Platz p, bool alsGast, byte[][] k, byte[] erst, Adr gegen)
        {
            var l = new Leitung(
                alsGast,
                alsGast ? k[0] : k[1],
                alsGast ? k[1] : k[0],
                ChaPoly.L32(k[2], 0),
                erst,
                gegen,
                jetzt,
                tor.Senden
            );
            l.Waehlen = () =>
            {
                var s = suche?.Jetzt;
                if (s == null)
                    return null;
                Log(T.X("Ein Freund tritt der Partie bei.", "A friend joins the game."));
                var c = SpielSuche.Verbinden(s.Port, u.Spielserver);
                if (c == null)
                    Log(
                        T.X(
                            "Unter dem gemeldeten Port lauscht kein Sacred-Spielserver. Ich leite nichts weiter.",
                            "No Sacred game server listens on the announced port. I forward nothing."
                        )
                    );
                return c;
            };
            l.Nachricht = (art, b) => Nachricht(p, art, b);
            return l;
        }

        void Steht(Platz p)
        {
            Log(
                (
                    p.L.Gegen.DieserPc ? T.X("Verbunden auf diesem PC", "Connected on this PC")
                    : p.L.Gegen.Zuhause ? T.X("Verbunden im Heimnetz", "Connected in the home network")
                    : T.X("Verbunden über das Internet", "Connected over the internet")
                ) + (p.War ? T.X(", wieder da.", ", back again.") : ".")
            );
            p.Verbunden = true;
            p.War = true;
            p.Weg = false;
            p.Abgelehnt = Grund.Keiner;
            p.SpielRaus = null;
            p.Zuletzt = p.L.Gegen;
            p.L.Schicken(NSteckbrief, ich.Packen());
        }

        void Trennen(Platz p, string warum)
        {
            if (p.L == null)
                return;
            if (p.Verbunden)
                Log(
                    T.X("Getrennt: ", "Disconnected: ")
                        + warum
                        + " ("
                        + (int)(p.L.Raus / 1024)
                        + T.X(" KB raus, ", " KB out, ")
                        + (int)(p.L.Rein / 1024)
                        + T.X(" KB rein, ", " KB in, ")
                        + p.L.NRaus
                        + T.X(" Pakete, ", " packets, ")
                        + p.L.NVerloren
                        + T.X(" wiederholt, ", " repeated, ")
                        + p.L.Rtt / 1000
                        + " ms)."
                );
            p.RausSumme += (long)p.L.Raus;
            p.ReinSumme += (long)p.L.Rein;
            p.Zuletzt = p.L.Gegen;
            p.L.Ende();
            p.L = null;
            p.Verbunden = false;
            stun.Eilig = true;
            if (gast)
            {
                Krypto.Zufall(8).CopyTo(p.Np, 8);
                p.T.Dispose();
                p.T = new Tausch();
                p.WahlUm = p.HalloUm = 0;
                p.Hallos = 0;
                p.SeitVersuch = jetzt;
                fern = null;
            }
        }

        void Nachricht(Platz p, byte art, byte[] b)
        {
            if (art == NSteckbrief)
            {
                var s = Steckbrief.Auspacken(b);
                if (s != null)
                    p.Anderer = s;
            }
            else if (gast && art == NSpiel && b.Length == Ansage.Laenge)
            {
                var a = new Ansage(b, 0);
                if (a.Port != 0)
                {
                    if (fern == null)
                        Log(T.X("Der Gastgeber hat eine Partie offen.", "The host has a game open."));
                    fern = a;
                }
            }
            else if (gast && art == NKeinSpiel)
            {
                if (fern != null)
                    Log(T.X("Der Gastgeber hat keine Partie mehr offen.", "The host no longer has a game open."));
                fern = null;
            }
        }

        void Ueberall(Platz p, bool zuhause, Action<Adr> f)
        {
            if (gast)
                f(p.Code.Wo);
            if (p.Klopf.Da)
                f(p.Klopf);
            if (p.War && p.Zuletzt.Da && !(gast && p.Zuletzt.Equals(p.Code.Wo)) && !p.Zuletzt.Equals(p.Klopf))
                f(p.Zuletzt);
            if (!gast || !zuhause || !u.Heimnetz)
                return;
            foreach (
                var ip in new[] { 0x7F000001u }.Concat(karten.Where(k => k.Maske != 0 && k.Maske != 0xFFFFFFFF).Select(k => k.Rundruf))
            )
                for (int i = 0; i < u.Ports; i++)
                    f(new Adr(ip, u.Port + i));
        }

        void CodesErneuern()
        {
            if (!stun.Fertig || !upnp.Fertig && jetzt - start < 3000000)
                return;
            var a = stun.Aussen;
            bool heim = false;
            if (upnp.Offen && (!a.Da || a.Ip == upnp.Aussen.Ip) && !upnp.Aussen.Zuhause)
                a = upnp.Aussen;
            if (!a.Da)
            {
                a = new Adr(karten.Count > 0 ? karten[0].Ip : 0x7F000001, tor.EigenerPort);
                heim = true;
            }
            foreach (var p in plaetze)
            {
                if (p.CodeOk && (p.Code.Wo.Equals(a) || p.L != null || heim && !p.NurHeim))
                    continue;
                if (p.CodeOk)
                {
                    p.Geaendert = true;
                    p.KlopfSeit = 0;
                }
                p.Code.Wo = a;
                p.NurHeim = heim;
                p.CodeOk = true;
            }
        }

        void Takt()
        {
            if (jetzt - ratenUm >= 10000)
            {
                raten = (int)Math.Min(raten + (jetzt - ratenUm) / 1000, 1000);
                ratenUm = jetzt;
            }
            stun.Takt(jetzt, plaetze.Any(p => p.L == null));
            if (!gast)
                CodesErneuern();
            foreach (var p in plaetze)
            {
                if (p.L == null)
                {
                    SuchTakt(p);
                    continue;
                }
                long still = jetzt - p.L.Gehoert;
                if (p.L.Tschuess)
                {
                    Trennen(p, T.X("drüben beendet", "ended on the other side"));
                    if (gast)
                        p.Abgelehnt = Grund.Beendet;
                    else
                        p.Weg = true;
                    continue;
                }
                if (still > (p.L.Sicher ? u.Lebensdauer * 1000L : 3000000))
                {
                    Trennen(p, T.X("zu lange nichts gehört", "heard nothing for too long"));
                    continue;
                }
                if (!p.L.Sicher)
                {
                    if (jetzt - p.L.SuchtUm >= 150000)
                    {
                        p.L.SuchtUm = jetzt;
                        p.L.Anklopfen(p.L.Gegen, jetzt);
                    }
                    continue;
                }
                if (still > Leitung.Stille && jetzt - p.L.SuchtUm >= 300000)
                {
                    p.L.SuchtUm = jetzt;
                    p.L.Anklopfen(p.L.Gegen, jetzt);
                    Ueberall(p, true, a =>
                    {
                        if (!a.Equals(p.L.Gegen))
                            p.L.Anklopfen(a, jetzt);
                    });
                }
                p.L.Takt(jetzt);
                if (!gast)
                {
                    var s = suche.Jetzt;
                    var b = s == null ? new byte[0] : s.Roh;
                    if (p.SpielRaus == null || !p.SpielRaus.SequenceEqual(b))
                    {
                        p.SpielRaus = b;
                        p.L.Schicken(s == null ? NKeinSpiel : NSpiel, b);
                    }
                }
            }
            if (gast && frei && tuer == null && fern != null && jetzt >= tuerWieder)
                try
                {
                    tuer = new Tuer(u);
                }
                catch (SocketException e)
                {
                    tuerWieder = jetzt + 5000000;
                    Log(T.X("Keine eigene Adresse frei: ", "No own address free: ") + e.SocketErrorCode);
                }
            if (tuer != null && Zeigbar)
                tuer.Melden(fern, jetzt);
        }

        void SuchTakt(Platz p)
        {
            if (!gast)
            {
                if (p.Klopf.Da && jetzt - p.KlopfUm >= (jetzt - p.KlopfSeit < 15000000 ? 200000 : 1000000))
                {
                    p.KlopfUm = jetzt;
                    KlopfAn(p, p.Klopf);
                }
                return;
            }
            if (p.WahlUm != 0 && jetzt >= p.WahlUm)
            {
                var geheim = p.T.Gemeinsam(p.WahlPub, 0);
                p.WahlUm = 0;
                if (geheim == null)
                    return;
                var erst = new byte[KopfErst - 6];
                erst[0] = Leitung.PErst;
                p.Np.CopyTo(erst, 1);
                p.Nh.CopyTo(erst, 17);
                p.T.Oeffentlich.CopyTo(erst, 33);
                p.L = NeueLeitung(p, true, Schluessel(p, geheim, p.Np, p.Nh, p.T.Oeffentlich, p.WahlPub), erst, p.Wahl);
                return;
            }
            if (
                p.Abgelehnt == Grund.Beendet
                || p.WahlUm != 0
                || jetzt - p.HalloUm
                    < (
                        p.Hallos < 15 ? 200000
                        : p.Hallos < 30 ? 500000
                        : 1000000
                    )
            )
                return;
            p.HalloUm = jetzt;
            Ueberall(p, p.Hallos < 15 || p.Hallos % 3 == 0, a => HalloAn(p, a));
            p.Hallos++;
        }

        void Zeigen()
        {
            var l = new List<PlatzBild>();
            foreach (var p in plaetze)
            {
                var b = new PlatzBild
                {
                    Nr = p.Nr,
                    Anderer = p.Anderer,
                    KbRaus = (p.RausSumme + (long)(p.L?.Raus ?? 0)) / 1024,
                    KbRein = (p.ReinSumme + (long)(p.L?.Rein ?? 0)) / 1024,
                };
                if (!gast && p.CodeOk)
                    b.Code = p.Code.Text();
                if (p.L != null && p.L.Sicher)
                {
                    b.Lage = jetzt - p.L.Gehoert > Leitung.Stille ? Lage.Unterbrochen : Lage.Verbunden;
                    b.Ping = p.L.Rtt == 0 ? -1 : (int)((p.L.Rtt + 500) / 1000);
                    b.Spielverbindungen = p.L.S.Skip(1).Count(t => t.Benutzt && !t.Abbruch);
                }
                else if (!gast)
                {
                    b.Lage = p.CodeOk ? Lage.CodeBereit : Lage.Vorbereiten;
                    b.Grund =
                        p.Weg ? Grund.FreundBeendet
                        : p.War ? Grund.FreundWeg
                        : p.Geaendert ? Grund.CodeNeu
                        : p.NurHeim ? Grund.NurHeimnetz
                        : stun.Streng && !upnp.Offen ? Grund.StrengerRouter
                        : Grund.Keiner;
                    if (p.KlopfSeit != 0 && !p.War)
                    {
                        if (jetzt - p.KlopfSeit < 15000000)
                        {
                            b.Lage = Lage.Suche;
                            b.Grund = Grund.Keiner;
                        }
                        else
                        {
                            b.Lage = Lage.Fehler;
                            b.Grund = Grund.KeinWeg;
                        }
                    }
                }
                else
                {
                    b.Lage = Lage.Suche;
                    if (p.Abgelehnt != Grund.Keiner && !(p.Abgelehnt == Grund.CodeVergeben && jetzt - p.SeitVersuch < 7000000))
                    {
                        b.Lage = Lage.Fehler;
                        b.Grund = p.Abgelehnt;
                    }
                    else if (jetzt - p.SeitVersuch > u.AntwortNach * 1000L && stun.Fertig)
                    {
                        if (!stun.Aussen.Da)
                        {
                            b.Lage = Lage.Fehler;
                            b.Grund = p.War ? Grund.FreundWeg : Grund.KeinInternet;
                        }
                        else
                        {
                            b.Lage = Lage.AntwortZeigen;
                            b.Grund = stun.Streng ? Grund.StrengerRouter : Grund.Keiner;
                            b.Antwort = new Code
                            {
                                Antwort = true,
                                Wo = stun.Aussen,
                                Geheimnis = p.Kennung,
                            }.Text();
                        }
                    }
                }
                l.Add(b);
            }
            var s = new SitzungsBild
            {
                Gast = gast,
                Plaetze = l,
                Spiel = gast ? fern : suche.Jetzt,
                ServerOhneMeldung = !gast && suche.ServerOhneMeldung,
                InDerListe = tuer != null && Zeigbar,
                Tuer = tuer == null ? "" : tuer.Adresse + ":" + tuer.Port,
            };
            var m = new StringBuilder();
            m.Append(s.Spiel == null ? "-" : Convert.ToBase64String(s.Spiel.Roh))
                .Append(s.ServerOhneMeldung)
                .Append(s.InDerListe)
                .Append(s.Tuer);
            foreach (var b in l)
                m.Append('|')
                    .Append(b.Nr)
                    .Append(b.Lage)
                    .Append(b.Grund)
                    .Append(b.Code)
                    .Append(b.Antwort)
                    .Append(b.Ping / 5)
                    .Append(b.Spielverbindungen)
                    .Append(b.KbRaus / 16)
                    .Append(b.KbRein / 16)
                    .Append(b.Anderer == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(b.Anderer));
            stand = s;
            var neu = m.ToString();
            if (neu == merkmal)
                return;
            merkmal = neu;
            try
            {
                Geaendert?.Invoke();
            }
            catch (Exception e)
            {
                Log("Anzeige: " + e.GetType().Name);
            }
        }
    }
}
