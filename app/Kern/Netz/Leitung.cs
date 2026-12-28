using System;
using System.Collections.Generic;
using System.Net.Sockets;

namespace Ancaria.Kern.Netz
{
    internal sealed class Strom
    {
        internal const int Aus = 0x80000,
            Ein = 0x40000,
            Segmente = 1024,
            Luecken = 64;

        internal enum Lage : byte
        {
            Frei,
            Unterwegs,
            Verloren,
            Da,
        }

        internal struct Segment
        {
            internal uint Nr,
                Ab;
            internal int Laenge;
            internal Lage Lage;
            internal byte Zeichen;
            internal long Pn;
        }

        internal struct Bereich
        {
            internal uint A,
                B;
        }

        internal bool Benutzt,
            Waehlt,
            Voll,
            AufFaellig,
            Eof,
            EndeGesendet,
            EndeDa,
            Zu,
            Abbruch;
        internal byte Gen;
        internal Socket S;
        internal byte[] AusB,
            EinB;
        internal Segment[] Seg;
        internal Bereich[] R;
        internal uint AusBasis,
            AusNaechst,
            AusEnde,
            AusMax,
            SegKopf,
            SegEnde,
            EinBasis,
            EinOben,
            EndeBei,
            Gesagt;
        internal int NVerloren,
            NR;
        internal long ZuUm;

        internal void Oeffnen(byte gen, Socket s)
        {
            Schliessen();
            if (AusB == null)
            {
                AusB = new byte[Aus];
                EinB = new byte[Ein];
                Seg = new Segment[Segmente];
                R = new Bereich[Luecken + 1];
            }
            Waehlt = Voll = AufFaellig = Eof = EndeGesendet = EndeDa = Zu = Abbruch = false;
            AusBasis = AusNaechst = AusEnde = SegKopf = SegEnde = EinBasis = EinOben = EndeBei = 0;
            NVerloren = NR = 0;
            ZuUm = 0;
            Gen = gen;
            Benutzt = true;
            S = s;
            AusMax = Gesagt = Ein;
            if (s != null)
            {
                s.NoDelay = true;
                s.Blocking = false;
            }
        }

        internal void Schliessen()
        {
            S?.Dispose();
            S = null;
            Benutzt = false;
        }

        internal static int Links(uint a, uint b) => (int)(a - b);

        internal int NeuesSegment(uint ab, int laenge, byte zeichen)
        {
            int i = (int)(SegEnde % Segmente);
            Seg[i] = new Segment
            {
                Nr = SegEnde++,
                Ab = ab,
                Laenge = laenge,
                Zeichen = zeichen,
                Lage = Lage.Verloren,
            };
            NVerloren++;
            return i;
        }

        internal void Abbrechen()
        {
            if (!Benutzt || Abbruch)
                return;
            if (S != null)
            {
                try
                {
                    S.LingerState = new LingerOption(true, 0);
                }
                catch (SocketException) { }
                S.Dispose();
                S = null;
            }
            Abbruch = true;
            SegKopf = SegEnde;
            NVerloren = 0;
            AusBasis = AusNaechst = AusEnde;
            NeuesSegment(AusEnde, 0, Leitung.ZAbbruch);
        }

        internal bool KannLesen => S != null && !Eof && !Abbruch && !Waehlt && AusEnde - AusBasis < Aus;
        internal bool Fertig => SegKopf == SegEnde && (Abbruch || Zu && EndeGesendet && AusBasis == AusEnde);

        internal void SegmentLage(uint nr, long pn, Lage l)
        {
            int i = (int)(nr % Segmente);
            if (Links(nr, SegKopf) < 0 || Links(nr, SegEnde) >= 0 || Seg[i].Lage == Lage.Da)
                return;
            if (l == Lage.Verloren && (Seg[i].Lage != Lage.Unterwegs || Seg[i].Pn != pn))
                return;
            if (Seg[i].Lage == Lage.Verloren)
                NVerloren--;
            if (l == Lage.Verloren)
                NVerloren++;
            Seg[i].Lage = l;
            while (SegKopf != SegEnde && Seg[SegKopf % Segmente].Lage == Lage.Da)
            {
                AusBasis = Seg[SegKopf % Segmente].Ab + (uint)Seg[SegKopf % Segmente].Laenge;
                SegKopf++;
            }
        }
    }

    internal sealed class Leitung
    {
        internal const int MaxPaket = 1200,
            MaxDaten = 1060,
            Stroeme = 8,
            Gemerkt = 4096,
            MaxWoerter = 8,
            MaxUnterwegs = 240,
            MinFenster = 8 * MaxPaket,
            MaxFenster = MaxUnterwegs * MaxPaket,
            Siegel = 16;
        internal const byte PErst = 0xE3,
            PDaten = 0xE4,
            FPing = 1,
            FBestaetigt = 2,
            FFenster = 3,
            FStrom = 4,
            FTschuess = 5,
            ZEnde = 4,
            ZAbbruch = 8;
        internal const int Stille = 4500000,
            Weiter = 2000000;

        struct Gesendet
        {
            internal long Pn,
                Um;
            internal uint Seg;
            internal int Groesse;
            internal bool Belegt,
                Daten;
            internal byte Platz,
                Gen;
        }

        internal readonly bool Gast;
        readonly byte[] sende,
            lese,
            erstKopf;
        internal readonly uint Nummer;
        internal Adr Gegen;
        readonly Action<byte[], int, Adr> raus;

        internal Func<Socket> Waehlen;
        internal Action<byte, byte[]> Nachricht;
        internal bool Sicher,
            Tschuess;
        internal long Gehoert,
            Gesagt,
            SuchtUm,
            Rtt;
        internal double Rein,
            Raus;
        internal long NRaus,
            NVerloren;
        internal readonly Strom[] S = new Strom[Stroeme];
        int reihe;
        long naechste = 1,
            oben,
            aelteste = 1,
            erholt,
            abw,
            ptoUm,
            bestaetigtUm,
            rackUm,
            tempoUm,
            juengstUm;
        readonly uint[] gesehen = new uint[Gemerkt / 32];
        readonly Gesendet[] g = new Gesendet[Gemerkt];
        int unterwegs,
            unterwegsN,
            fenster = 16 * MaxPaket,
            schwelle = MaxFenster,
            geduld,
            probe,
            juengst;
        double tempo = 12.0 * MaxPaket;
        bool bestaetigen,
            ping,
            alleFenster,
            blockiert;
        readonly Queue<byte[]> post = new Queue<byte[]>();
        int postAb;
        readonly byte[] nonce = new byte[12];
        readonly byte[] p = new byte[MaxPaket + 200];
        int pn,
            pKopf;
        long pNr;

        internal Leitung(
            bool gast,
            byte[] sende,
            byte[] lese,
            uint nummer,
            byte[] erstKopf,
            Adr gegen,
            long jetzt,
            Action<byte[], int, Adr> raus
        )
        {
            Gast = gast;
            this.sende = sende;
            this.lese = lese;
            Nummer = nummer;
            this.erstKopf = erstKopf;
            Gegen = gegen;
            this.raus = raus;
            Gehoert = Gesagt = tempoUm = juengstUm = jetzt;
            Sicher = !gast;
            for (int i = 0; i < Stroeme; i++)
                S[i] = new Strom();
            S[0].Oeffnen(1, null);
        }

        internal void Ende()
        {
            foreach (var s in S)
                s.Schliessen();
        }

        internal void Schicken(byte art, byte[] inhalt)
        {
            var b = new byte[4 + inhalt.Length];
            b[0] = (byte)inhalt.Length;
            b[1] = (byte)(inhalt.Length >> 8);
            b[2] = (byte)(inhalt.Length >> 16);
            b[3] = art;
            inhalt.CopyTo(b, 4);
            post.Enqueue(b);
        }

        internal bool AllesRaus
        {
            get
            {
                if (post.Count > 0)
                    return false;
                foreach (var t in S)
                    if (t.Benutzt && (t.SegKopf != t.SegEnde || t.AusNaechst != t.AusEnde))
                        return false;
                return true;
            }
        }

        void PostRein()
        {
            var t = S[0];
            while (post.Count > 0 && t.AusEnde - t.AusBasis < Strom.Aus)
            {
                var b = post.Peek();
                int k = Math.Min(b.Length - postAb, (int)(Strom.Aus - (t.AusEnde - t.AusBasis)));
                for (int i = 0; i < k; i++)
                    t.AusB[(t.AusEnde + i) % Strom.Aus] = b[postAb + i];
                t.AusEnde += (uint)k;
                postAb += k;
                if (postAb == b.Length)
                {
                    post.Dequeue();
                    postAb = 0;
                }
            }
        }

        void PostRaus()
        {
            var t = S[0];
            while (t.EinOben - t.EinBasis >= 4)
            {
                Func<int, byte> z = i => t.EinB[(t.EinBasis + i) % Strom.Ein];
                int n = z(0) | z(1) << 8 | z(2) << 16;
                if (n > Strom.Ein - 8)
                {
                    Tschuess = true;
                    return;
                }
                if (t.EinOben - t.EinBasis < 4 + n)
                    return;
                var b = new byte[n];
                for (int i = 0; i < n; i++)
                    b[i] = z(4 + i);
                byte art = z(3);
                t.EinBasis += (uint)(4 + n);
                if (t.EinBasis + Strom.Ein - t.Gesagt >= Strom.Ein / 4)
                    bestaetigen = true;
                Nachricht?.Invoke(art, b);
            }
        }

        internal bool Annehmen(Socket s)
        {
            for (int i = 0; i < Stroeme - 1; i++)
            {
                var t = S[1 + (reihe + i) % (Stroeme - 1)];
                if (t.Benutzt)
                    continue;
                t.Oeffnen((byte)(t.Gen + 1), s);
                t.AufFaellig = true;
                return true;
            }
            return false;
        }

        internal void Lesen(Strom t)
        {
            while (t.KannLesen)
            {
                int ab = (int)(t.AusEnde % Strom.Aus),
                    k = Math.Min((int)(Strom.Aus - (t.AusEnde - t.AusBasis)), Strom.Aus - ab),
                    r = t.S.Receive(t.AusB, ab, k, SocketFlags.None, out var f);
                if (f == SocketError.WouldBlock)
                    return;
                if (f != SocketError.Success)
                {
                    t.Abbrechen();
                    return;
                }
                if (r == 0)
                    t.Eof = true;
                else
                {
                    t.AusEnde += (uint)r;
                    Raus += r;
                }
            }
        }

        internal void Schreiben(Strom t, long jetzt)
        {
            if (t.Abbruch || t.Waehlt || t.S == null)
                return;
            t.Voll = false;
            while (t.EinOben != t.EinBasis)
            {
                int ab = (int)(t.EinBasis % Strom.Ein),
                    k = Math.Min((int)(t.EinOben - t.EinBasis), Strom.Ein - ab),
                    r = t.S.Send(t.EinB, ab, k, SocketFlags.None, out var f);
                if (f == SocketError.WouldBlock || f == SocketError.Success && r <= 0)
                {
                    t.Voll = true;
                    return;
                }
                if (f != SocketError.Success)
                {
                    t.Abbrechen();
                    return;
                }
                t.EinBasis += (uint)r;
                Rein += r;
                if (t.EinBasis + Strom.Ein - t.Gesagt >= Strom.Ein / 4)
                    bestaetigen = true;
            }
            if (t.EndeDa && t.EinBasis == t.EndeBei && !t.Zu)
            {
                try
                {
                    t.S.Shutdown(SocketShutdown.Send);
                }
                catch (SocketException) { }
                t.Zu = true;
                t.ZuUm = jetzt;
            }
        }

        bool Daten(Strom t, uint ab, byte[] b, int bei, int n, byte zeichen, long jetzt)
        {
            uint bis = ab + (uint)n;
            if (t.Abbruch)
                return true;
            if (Strom.Links(bis, t.EinBasis + Strom.Ein) > 0)
                return false;
            if ((zeichen & ZEnde) != 0)
            {
                t.EndeDa = true;
                t.EndeBei = bis;
            }
            if (Strom.Links(ab, t.EinOben) < 0)
            {
                int k = Math.Min(Strom.Links(t.EinOben, ab), n);
                ab += (uint)k;
                bei += k;
                n -= k;
            }
            if (n > 0)
            {
                int i = 0,
                    k;
                while (i < t.NR && Strom.Links(t.R[i].B, ab) < 0)
                    i++;
                k = i;
                while (k < t.NR && Strom.Links(t.R[k].A, bis) <= 0)
                    k++;
                if (k == i)
                {
                    if (ab != t.EinOben)
                    {
                        if (t.NR == Strom.Luecken)
                            return false;
                        Array.Copy(t.R, i, t.R, i + 1, t.NR - i);
                        t.NR++;
                        t.R[i] = new Strom.Bereich { A = ab, B = bis };
                    }
                }
                else
                {
                    if (Strom.Links(ab, t.R[i].A) < 0)
                        t.R[i].A = ab;
                    t.R[i].B = Strom.Links(bis, t.R[k - 1].B) > 0 ? bis : t.R[k - 1].B;
                    Array.Copy(t.R, k, t.R, i + 1, t.NR - k);
                    t.NR -= k - i - 1;
                }
                int o = (int)(ab % Strom.Ein),
                    l = Math.Min(n, Strom.Ein - o);
                Buffer.BlockCopy(b, bei, t.EinB, o, l);
                Buffer.BlockCopy(b, bei + l, t.EinB, 0, n - l);
                if (ab == t.EinOben)
                    t.EinOben = bis;
                if (t.NR > 0 && Strom.Links(t.R[0].A, t.EinOben) <= 0)
                {
                    if (Strom.Links(t.R[0].B, t.EinOben) > 0)
                        t.EinOben = t.R[0].B;
                    t.NR--;
                    Array.Copy(t.R, 1, t.R, 0, t.NR);
                }
            }
            if (t == S[0])
                PostRaus();
            else
                Schreiben(t, jetzt);
            return true;
        }

        bool NaechstesSegment(out Strom t, out int seg)
        {
            blockiert = false;
            t = null;
            seg = -1;
            for (int i = 0; i < Stroeme; i++)
            {
                t = S[(reihe + i) % Stroeme];
                if (!t.Benutzt)
                    continue;
                seg = -1;
                if (t.NVerloren > 0)
                {
                    uint k = t.SegKopf;
                    while (k != t.SegEnde && t.Seg[k % Strom.Segmente].Lage != Strom.Lage.Verloren)
                        k++;
                    if (k != t.SegEnde)
                        seg = (int)(k % Strom.Segmente);
                    else
                        t.NVerloren = 0;
                }
                if (seg < 0 && !t.Abbruch && t.SegEnde - t.SegKopf < Strom.Segmente)
                {
                    int n = (int)Math.Min(t.AusEnde - t.AusNaechst, MaxDaten),
                        platz = Strom.Links(t.AusMax, t.AusNaechst);
                    if (n > 0 && platz <= 0)
                        blockiert = true;
                    else
                    {
                        n = Math.Min(n, Math.Max(platz, 0));
                        if (n > 0 || t.AufFaellig || t.Eof && !t.EndeGesendet && t.AusNaechst == t.AusEnde)
                        {
                            bool ende = t.Eof && t.AusNaechst + (uint)n == t.AusEnde;
                            seg = t.NeuesSegment(t.AusNaechst, n, ende ? ZEnde : (byte)0);
                            t.AusNaechst += (uint)n;
                            t.EndeGesendet |= ende;
                        }
                    }
                }
                if (seg >= 0)
                {
                    t.AufFaellig = false;
                    reihe = (reihe + i + 1) % Stroeme;
                    return true;
                }
            }
            return false;
        }

        void Nonce(long nr)
        {
            Array.Clear(nonce, 0, 12);
            for (int i = 0; i < 8; i++)
                nonce[i] = (byte)(nr >> 8 * i);
        }

        static void S48(byte[] b, int i, long v)
        {
            for (int k = 0; k < 6; k++)
                b[i + k] = (byte)(v >> 8 * k);
        }

        internal static long L48(byte[] b, int i)
        {
            long v = 0;
            for (int k = 5; k >= 0; k--)
                v = v << 8 | b[i + k];
            return v;
        }

        void Beginnen()
        {
            if (!Sicher)
            {
                erstKopf.CopyTo(p, 0);
                pn = erstKopf.Length;
            }
            else
            {
                p[0] = PDaten;
                ChaPoly.S32(p, 1, Nummer);
                pn = 5;
            }
            pNr = naechste++;
            S48(p, pn, pNr);
            pn += 6;
            pKopf = pn;
        }

        void Verlieren(int i)
        {
            unterwegs -= g[i].Groesse;
            unterwegsN--;
            g[i].Belegt = false;
            var t = S[g[i].Platz];
            if (g[i].Daten && t.Benutzt && t.Gen == g[i].Gen)
                t.SegmentLage(g[i].Seg, g[i].Pn, Strom.Lage.Verloren);
        }

        void Abschicken(Adr an, bool antwort, Strom t, int seg, long jetzt)
        {
            Nonce(pNr);
            ChaPoly.Versiegeln(sende, nonce, p, 0, pKopf, pn - pKopf);
            pn += Siegel;
            raus(p, pn, an);
            NRaus++;
            if (!antwort)
                return;
            int i = (int)(pNr % Gemerkt);
            if (g[i].Belegt)
                Verlieren(i);
            g[i] = new Gesendet
            {
                Pn = pNr,
                Um = jetzt,
                Groesse = pn,
                Belegt = true,
                Daten = seg >= 0,
            };
            if (seg >= 0)
            {
                g[i].Platz = (byte)Array.IndexOf(S, t);
                g[i].Gen = t.Gen;
                g[i].Seg = t.Seg[seg].Nr;
                t.Seg[seg].Lage = Strom.Lage.Unterwegs;
                t.Seg[seg].Pn = pNr;
                t.NVerloren--;
            }
            unterwegs += pn;
            unterwegsN++;
            Gesagt = jetzt;
            ptoUm = 0;
        }

        bool Bekannt(long nr) => nr <= oben && (oben - nr >= Gemerkt || (gesehen[nr / 32 % gesehen.Length] >> (int)(nr & 31) & 1) != 0);

        void Merken(long nr)
        {
            if (nr > oben)
            {
                if (nr - oben >= Gemerkt)
                    Array.Clear(gesehen, 0, gesehen.Length);
                else
                    for (long i = oben + 1; i <= nr; i++)
                        gesehen[i / 32 % gesehen.Length] &= ~(1u << (int)(i & 31));
                oben = nr;
            }
            gesehen[nr / 32 % gesehen.Length] |= 1u << (int)(nr & 31);
            juengst++;
        }

        void Bestaetigung()
        {
            int w = Math.Min(2 + juengst / 24, MaxWoerter);
            p[pn] = FBestaetigt;
            S48(p, pn + 1, oben);
            p[pn + 7] = (byte)w;
            Array.Clear(p, pn + 8, 4 * w);
            for (int i = 0; i < w * 32 && i + 1 < oben; i++)
                if (Bekannt(oben - 1 - i))
                    p[pn + 8 + i / 8] |= (byte)(1 << (i & 7));
            pn += 8 + 4 * w;
            for (int i = 0; i < Stroeme; i++)
            {
                var t = S[i];
                if (!t.Benutzt || t.Abbruch || !alleFenster && t.Gesagt == t.EinBasis + Strom.Ein)
                    continue;
                t.Gesagt = t.EinBasis + Strom.Ein;
                p[pn] = FFenster;
                p[pn + 1] = (byte)i;
                p[pn + 2] = t.Gen;
                ChaPoly.S32(p, pn + 3, t.Gesagt);
                pn += 7;
            }
            bestaetigen = alleFenster = false;
        }

        internal void Anklopfen(Adr an, long jetzt)
        {
            Beginnen();
            p[pn++] = FPing;
            Abschicken(an, true, null, -1, jetzt);
        }

        internal void Verabschieden(long jetzt)
        {
            Beginnen();
            p[pn++] = FTschuess;
            Abschicken(Gegen, false, null, -1, jetzt);
        }

        long Pto
        {
            get
            {
                long t = Rtt != 0 ? Rtt + Math.Max(4 * abw, 10000) + 5000 : 300000;
                t <<= Math.Min(geduld, 6);
                return Math.Min(Math.Max(t, 30000), 1000000);
            }
        }
        long Rack => Rtt + Math.Max(Math.Max(10000, Rtt / 8), 2 * abw);

        void VerloreneFinden(long jetzt)
        {
            rackUm = 0;
            while (aelteste < naechste && !(g[aelteste % Gemerkt].Belegt && g[aelteste % Gemerkt].Pn == aelteste))
                aelteste++;
            if (naechste - aelteste > Gemerkt)
                aelteste = naechste - Gemerkt;
            for (long i = aelteste; i < naechste; i++)
            {
                int k = (int)(i % Gemerkt);
                if (!g[k].Belegt || g[k].Pn != i)
                    continue;
                if (g[k].Um >= bestaetigtUm)
                    break;
                if (jetzt - g[k].Um >= Rack)
                {
                    if (g[k].Daten)
                        NVerloren++;
                    Verlieren(k);
                    if (i > erholt)
                    {
                        erholt = naechste - 1;
                        fenster = schwelle = Math.Max(fenster * 7 / 10, MinFenster);
                    }
                }
                else if (rackUm == 0)
                    rackUm = g[k].Um + Rack;
            }
        }

        bool Bestaetigt(byte[] b, int ab, int woerter, long jetzt)
        {
            long hoch = L48(b, ab);
            if (hoch >= naechste)
                return false;
            int neu = 0;
            bool voll = unterwegs + 3 * MaxPaket >= fenster;
            for (int i = -1; i < woerter * 32; i++)
            {
                if (i >= 0 && (b[ab + 7 + i / 8] >> (i & 7) & 1) == 0)
                    continue;
                long nr = hoch - 1 - i;
                if (nr < 1)
                    break;
                int k = (int)(nr % Gemerkt);
                if (!g[k].Belegt || g[k].Pn != nr)
                    continue;
                if (i < 0)
                {
                    long r = Math.Max(jetzt - g[k].Um, 1);
                    if (Rtt == 0)
                    {
                        Rtt = r;
                        abw = r / 2;
                    }
                    else
                    {
                        abw += (Math.Abs(r - Rtt) - abw) / 4;
                        Rtt = Math.Max(Rtt + (r - Rtt) / 8, 1);
                    }
                }
                if (g[k].Um > bestaetigtUm)
                    bestaetigtUm = g[k].Um;
                neu += g[k].Groesse;
                unterwegs -= g[k].Groesse;
                unterwegsN--;
                g[k].Belegt = false;
                var t = S[g[k].Platz];
                if (g[k].Daten && t.Benutzt && t.Gen == g[k].Gen)
                    t.SegmentLage(g[k].Seg, nr, Strom.Lage.Da);
            }
            if (neu > 0)
            {
                geduld = 0;
                ptoUm = 0;
                if (voll)
                    fenster += fenster < schwelle ? neu : Math.Max((int)((long)MaxPaket * neu / fenster), 1);
                fenster = Math.Min(fenster, MaxFenster);
                VerloreneFinden(jetzt);
            }
            return true;
        }

        void SpielAnwaehlen(Strom t, byte gen)
        {
            Socket s = Waehlen?.Invoke();
            t.Oeffnen(gen, null);
            if (s == null)
            {
                t.Abbrechen();
                return;
            }
            t.S = s;
            t.Waehlt = true;
        }

        bool Rahmen(byte[] b, int ab, int bis, long jetzt)
        {
            bool gut = true;
            int daten = 0;
            while (ab < bis)
            {
                int rest = bis - ab;
                switch (b[ab])
                {
                    case FPing:
                        bestaetigen = alleFenster = true;
                        ab++;
                        break;
                    case FBestaetigt:
                        if (rest < 8 || b[ab + 7] > MaxWoerter || rest < 8 + 4 * b[ab + 7] || !Bestaetigt(b, ab + 1, b[ab + 7], jetzt))
                            return false;
                        ab += 8 + 4 * b[ab + 7];
                        break;
                    case FFenster:
                        if (rest < 7 || b[ab + 1] >= Stroeme)
                            return false;

                        {
                            var t = S[b[ab + 1]];
                            uint m = ChaPoly.L32(b, ab + 3);
                            if (t.Benutzt && t.Gen == b[ab + 2] && Strom.Links(m, t.AusMax) > 0 && Strom.Links(m, t.AusBasis) <= Strom.Aus)
                                t.AusMax = m;
                        }
                        ab += 7;
                        break;
                    case FStrom:
                    {
                        if (rest < 10 || b[ab + 1] >= Stroeme || daten++ > 0)
                            return false;
                        int n = b[ab + 8] | b[ab + 9] << 8,
                            nr = b[ab + 1];
                        if (rest < 10 + n)
                            return false;
                        var t = S[nr];
                        byte gen = b[ab + 2],
                            z = b[ab + 3];
                        if (nr == 0 && (z & (ZEnde | ZAbbruch)) != 0)
                            return false;
                        if (!Gast && nr != 0 && gen == (byte)(t.Gen + 1))
                            SpielAnwaehlen(t, gen);
                        if (t.Benutzt && t.Gen == gen)
                        {
                            if ((z & ZAbbruch) != 0)
                            {
                                if (t.S != null)
                                    try
                                    {
                                        t.S.LingerState = new LingerOption(true, 0);
                                    }
                                    catch (SocketException) { }
                                t.Schliessen();
                            }
                            else
                                gut = Daten(t, ChaPoly.L32(b, ab + 4), b, ab + 10, n, z, jetzt);
                        }
                        bestaetigen = true;
                        ab += 10 + n;
                        break;
                    }
                    case FTschuess:
                        Tschuess = true;
                        ab++;
                        break;
                    default:
                        return false;
                }
            }
            return gut;
        }

        internal bool Paket(byte[] b, int n, int kopf, Adr von, long jetzt)
        {
            if (n < kopf + Siegel)
                return false;
            long nr = L48(b, kopf - 6);
            if (nr == 0 || Bekannt(nr))
                return false;
            Nonce(nr);
            if (!ChaPoly.Oeffnen(lese, nonce, b, 0, kopf, n - kopf - Siegel))
                return false;
            Gehoert = jetzt;
            if (nr > oben)
                Gegen = von;
            Sicher = true;
            if (Rahmen(b, kopf, n - Siegel, jetzt))
                Merken(nr);
            return true;
        }

        internal void Spuelen(long jetzt)
        {
            PostRein();
            double rate = Math.Max(1.5 * fenster / Math.Max(Rtt, 1000), 0.1);
            tempo = Math.Min(tempo + rate * (jetzt - tempoUm), Math.Max(12.0 * MaxPaket, rate * 20000));
            tempoUm = jetzt;
            for (int i = 0; i < 500; i++)
            {
                Strom t = null;
                int seg = -1;
                if (probe > 0 || unterwegs + MaxPaket <= fenster && unterwegsN < MaxUnterwegs && tempo > 0 && jetzt - Gehoert < Stille)
                    if (!NaechstesSegment(out t, out seg))
                        seg = -1;
                if (seg < 0 && !bestaetigen && !ping)
                    break;
                Beginnen();
                if (bestaetigen)
                    Bestaetigung();
                if (seg >= 0)
                {
                    var q = t.Seg[seg];
                    int ab = (int)(q.Ab % Strom.Aus),
                        k = Math.Min(q.Laenge, Strom.Aus - ab);
                    p[pn] = FStrom;
                    p[pn + 1] = (byte)Array.IndexOf(S, t);
                    p[pn + 2] = t.Gen;
                    p[pn + 3] = q.Zeichen;
                    ChaPoly.S32(p, pn + 4, q.Ab);
                    p[pn + 8] = (byte)q.Laenge;
                    p[pn + 9] = (byte)(q.Laenge >> 8);
                    Buffer.BlockCopy(t.AusB, ab, p, pn + 10, k);
                    Buffer.BlockCopy(t.AusB, 0, p, pn + 10 + k, q.Laenge - k);
                    pn += 10 + q.Laenge;
                    tempo -= pn;
                    if (probe > 0)
                        probe--;
                }
                else if (ping)
                    p[pn++] = FPing;
                bool antwort = seg >= 0 || ping;
                if (antwort)
                    ping = false;
                Abschicken(Gegen, antwort, t, seg, jetzt);
            }
        }

        void Nachfassen(long jetzt)
        {
            geduld++;
            if (geduld == 3)
                fenster = MinFenster;
            int k = 0;
            for (int i = 0; i < Stroeme && k < 2; i++)
            {
                var t = S[i];
                if (t.Benutzt)
                    for (uint nr = t.SegKopf; nr != t.SegEnde && k < 2; nr++)
                        if (t.Seg[nr % Strom.Segmente].Lage == Strom.Lage.Unterwegs)
                        {
                            t.SegmentLage(nr, t.Seg[nr % Strom.Segmente].Pn, Strom.Lage.Verloren);
                            k++;
                        }
            }
            probe = k;
            if (k == 0)
                ping = true;
            ptoUm = jetzt + Pto;
        }

        internal void Takt(long jetzt)
        {
            if (jetzt - juengstUm > 500000)
            {
                juengstUm = jetzt;
                juengst /= 2;
            }
            if (jetzt - Gehoert <= Stille && jetzt - Gesagt >= Weiter)
                ping = true;
            if (rackUm != 0 && jetzt >= rackUm)
                VerloreneFinden(jetzt);
            if (unterwegsN > 0)
            {
                if (ptoUm == 0)
                    ptoUm = Gesagt + Pto;
                if (jetzt >= ptoUm)
                    Nachfassen(jetzt);
            }
            else if (blockiert && jetzt - Gesagt > 400000)
                ping = true;
            for (int i = 1; i < Stroeme; i++)
            {
                var t = S[i];
                if (t.Benutzt && t.Zu && !t.Eof && jetzt - t.ZuUm > 60000000)
                    t.Abbrechen();
                if (t.Benutzt && t.Fertig)
                    t.Schliessen();
            }
        }

        internal long Warten(long jetzt)
        {
            long t = 50000;
            if (rackUm != 0)
                t = Math.Min(t, rackUm - jetzt);
            if (unterwegsN > 0 && ptoUm != 0)
                t = Math.Min(t, ptoUm - jetzt);
            if (tempo <= 0)
                t = Math.Min(t, 2000);
            return Math.Max(t, 1000);
        }
    }
}
