using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Spielstand;

namespace Ancaria.Kern.Held
{
    public sealed class Teilwerte
    {
        public int Nr,
            Typ,
            Angriff,
            Schutz,
            Stufe,
            Ab;
        public int[] Schaden = new int[8],
            Wider = new int[4];
    }

    public sealed class Heldwunsch
    {
        public int? Stufe;
        public long? Gold,
            Erfahrung;
        public string Abdruck;
        public int?[] Attribute;
        public Dictionary<string, int> Faehigkeiten;
        public Dictionary<string, Teilwunsch> Traegt;
        public int? Portale,
            Portalmaske;
        public Dictionary<string, string> Quests;
        public int[] Weg,
            Dazu;
    }

    public sealed class Teilwunsch
    {
        public int Typ;
        public int[] Schaden,
            Wider;
    }

    public sealed partial class Heldenwerk
    {
        public static readonly Dictionary<string, int> Plaetze = new Dictionary<string, int>
        {
            ["kopf"] = 0,
            ["brust"] = 1,
            ["guertel"] = 2,
            ["fuesse"] = 3,
            ["haende"] = 4,
            ["arme"] = 5,
            ["schild"] = 12,
            ["waffe"] = 13,
            ["schultern2"] = 14,
            ["schultern"] = 15,
            ["beine"] = 16,
            ["fluegel"] = 17,
        };
        static readonly HashSet<int> LinkeHand = new HashSet<int> { 7, 8, 9 };
        const uint Anfang = 0xDEADC0DE,
            Marke = 0xBAADBEEF,
            Marke2 = 0xFEEDF00D,
            Ende = 0xBAADC0DE;
        const int Kopf = 260,
            Satz = 0x82,
            Zellen = 1036,
            Waffen = 0x100C,
            Gewaehlt = 26 * 12 + 8;
        readonly string ordner;
        readonly Schreibdatei f;
        readonly byte[] w;
        readonly Dictionary<int, int> satzVon = new Dictionary<int, int>();
        byte[] held,
            dinge,
            taschen;
        readonly int o,
            tasche;
        Dictionary<int, int> ort;
        public bool IstHeld => f.IstHeld;
        public int Klasse => Lies.I32(held, o + 0x3DD);
        public string Name;

        public Heldenwerk(byte[] roh, string spiel)
        {
            ordner = spiel;
            f = new Schreibdatei(roh);
            w = SacredDatei.Roh(Path.Combine(spiel, @"PAK\Weapon.pak"));
            int n = Lies.I32(w, 4);
            for (int i = 0; i < n; i++)
            {
                int t = Lies.I32(w, 0x180 + 0x102 * i);
                if (t > 0)
                    satzVon[t] = 0x180 + 0x102 * i;
            }
            Name = Lies.Text16(f.Lesen(0xC3) ?? throw SacredDatei.Kaputt(), 8, 64).Trim();
            if (IstHeld)
            {
                held = f.Lesen(0xC7);
                dinge = f.Lesen(0xC8);
                taschen = f.Lesen(0xCA);
                o = 0;
                tasche = 0;
                if (held == null || dinge == null || taschen == null)
                    throw SacredDatei.Kaputt();
                Suchen();
            }
            else
            {
                dinge = held = f.Lesen(0xA0);
                taschen = f.Lesen(0x8D);
                if (dinge == null || taschen == null)
                    throw SacredDatei.Kaputt();
                Suchen();
                if (!ort.TryGetValue(1, out int r))
                    throw SacredDatei.Kaputt();
                o = r - 8;
                int p = 4 + 4 + 4444,
                    e = p + 512;
                while (p < e && Lies.U32(taschen, p) != Anfang)
                    p++;
                if (Lies.U32(taschen, p) != Anfang)
                    throw SacredDatei.Kaputt();
                tasche = p + 4;
            }
            var k = f.Lesen(0xC3);
            if (
                Klasse != Lies.I32(k, 4)
                || Klasse < 1
                || Klasse > 9
                || Lies.U16(taschen, tasche + 8) != 20
                || Lies.U16(taschen, tasche + 10) != 8
            )
                throw new LeseFehler(
                    T.X("Diesen Spielstand kann ich lesen, aber nicht sicher ändern.", "I can read this save, but not change it safely.")
                );
        }

        int Vor => IstHeld ? 0 : 4;

        void Suchen()
        {
            ort = new Dictionary<int, int>();
            if (!IstHeld)
            {
                var m = new byte[8];
                BitConverter.GetBytes(Marke).CopyTo(m, 0);
                BitConverter.GetBytes(Marke2).CopyTo(m, 4);
                for (int q = Lies.Suche(dinge, m, 8); q >= 0; q = Lies.Suche(dinge, m, q + 8))
                {
                    int r = q - 4;
                    if (r + 0x40 > dinge.Length)
                        break;
                    int nr = Lies.I32(dinge, r + 0x12);
                    if (!ort.ContainsKey(nr))
                        ort[nr] = r;
                }
                return;
            }
            int zahl = Lies.I32(dinge, 0),
                p = 4,
                i = 0;
            while (i < zahl && p + 4 <= dinge.Length)
            {
                uint t = Lies.U32(dinge, p);
                if (t == 0)
                {
                    p += 4;
                    i++;
                    continue;
                }
                if (t == 0xBAADF00D)
                {
                    p += 20;
                    continue;
                }
                if (Lies.U32(dinge, p + 4) != Marke2)
                    throw SacredDatei.Kaputt();
                int art = Lies.U16(dinge, p + 8),
                    n = dinge[p + 255],
                    q = p + 256;
                ort[Lies.I32(dinge, p + 0xE)] = p - 4;
                for (int s = 0; s <= n; s++)
                    q +=
                        art == 257 ? 0x379
                        : art == 385 && Lies.U32(dinge, q) == 33554432 ? Math.Max(Lies.I32(dinge, q + 12), 0x379)
                        : Satz;
                p = q + 12;
                i++;
            }
        }

        bool Ding(int nr, out int r, out int satz)
        {
            satz = 0;
            if (nr == 0 || !ort.TryGetValue(nr, out r))
            {
                r = 0;
                return false;
            }
            int n = dinge[r + 259];
            satz = r + Kopf + Satz * n;
            return n <= 8 && satz + Satz <= dinge.Length && (IstHeld || Lies.U32(dinge, r + 0xFF) == Ende);
        }

        int Angelegt(int platz) => Lies.I32(held, o + 0x1B3 + 4 * platz);

        static short S(byte[] b, int q) => BitConverter.ToInt16(b, q);

        static void S(byte[] b, int q, int v) => BitConverter.GetBytes((short)Math.Max(-32768, Math.Min(32767, v))).CopyTo(b, q);

        static void I(byte[] b, int q, int v) => BitConverter.GetBytes(v).CopyTo(b, q);

        static void H(byte[] b, int q, int v) => BitConverter.GetBytes((ushort)Math.Max(0, Math.Min(65535, v))).CopyTo(b, q);

        public static readonly int[] SchadenOrt =  { 0x1C, 0x1E, 0x20, 0x22, 0x24, 0x26, 0x28, 0x2A },
            WiderOrt =  { 0x32, 0x34, 0x36, 0x38 };

        public int Stufe => Lies.U16(held, o + 0x42B);
        public long Erfahrung => Lies.U32(held, o + 0x3E1);
        public int Gold => Lies.I32(held, o + 0x41B);
        public int[] Attribute => Enumerable.Range(0, 6).Select(i => Lies.U16(held, o + 0x3E5 + 2 * i)).ToArray();
        public List<KeyValuePair<int, int>> Faehigkeiten =>
            Enumerable
                .Range(0, 8)
                .Where(i => held[o + 0x3F9 + i] != 0)
                .Select(i => new KeyValuePair<int, int>(held[o + 0x3F9 + i], held[o + 0x401 + i]))
                .ToList();

        public Dictionary<string, Teilwerte> Traegt()
        {
            var l = new Dictionary<string, Teilwerte>();
            foreach (var p in Plaetze)
                if (Ding(Angelegt(p.Value), out int r, out int s))
                    l[p.Key] = new Teilwerte
                    {
                        Nr = Angelegt(p.Value),
                        Typ = Lies.I32(dinge, r + 0x16),
                        Schaden = SchadenOrt.Select(x => (int)S(dinge, s + x)).ToArray(),
                        Wider = WiderOrt.Select(x => (int)S(dinge, s + x)).ToArray(),
                        Angriff = S(dinge, s + 0x2C),
                        Schutz = S(dinge, s + 0x2E),
                        Stufe = dinge[s + 0x19],
                        Ab = dinge[s + 0x14],
                    };
            if (LinksHauptwaffe())
            {
                l["waffe"] = l["schild"];
                l.Remove("schild");
            }
            return l;
        }

        public int[] Schmuck() =>
            Enumerable
                .Range(6, 6)
                .Where(i => Ding(Angelegt(i), out int r, out int s))
                .Select(i =>
                {
                    Ding(Angelegt(i), out int r, out int s);
                    return Lies.I32(dinge, r + 0x16);
                })
                .ToArray();

        public Dictionary<string, long[]> Eigenwerte()
        {
            var l = new Dictionary<string, long[]>();
            foreach (var nr in Rucksack().Select(x => x.Nr).Concat(Plaetze.Values.Select(Angelegt)))
                if (Ding(nr, out int r, out int s))
                    l[nr.ToString()] = new long[] { Lies.U32(dinge, s + 8), dinge[s + 0x14], dinge[s + 0x19] }
                        .Concat(SchadenOrt.Concat(WiderOrt).Select(x => (long)S(dinge, s + x)))
                        .Concat(new long[] { S(dinge, s + 0x2E) })
                        .ToArray();
            return l;
        }

        public static long ErfahrungFuer(int stufe)
        {
            if (stufe <= 1)
                return 0;
            long k = stufe - 1;
            return (110 - 200 + 200 * k + 150 * k * k + 40 * k * k * k + k * k * k * k) / 100 * 100;
        }

        public void Aendern(Heldwunsch h)
        {
            int stufeAlt = Stufe;
            if (h.Stufe is int st && st != Stufe)
            {
                st = Math.Max(1, Math.Min(216, st));
                if (h.Erfahrung == null || h.Erfahrung < ErfahrungFuer(st) || st < 216 && h.Erfahrung >= ErfahrungFuer(st + 1))
                    h.Erfahrung = ErfahrungFuer(st);
                I(held, o + 0x42B, st | Lies.I32(held, o + 0x42B) & unchecked((int)0xFFFF0000));
            }
            if (h.Erfahrung is long ep)
                BitConverter.GetBytes((uint)Math.Max(0, Math.Min(4000000000L, ep))).CopyTo(held, o + 0x3E1);
            if (h.Gold is long g)
                I(held, o + 0x41B, (int)Math.Max(0, Math.Min(2000000000L, g)));
            for (int i = 0; i < 6; i++)
            {
                int alt = Lies.U16(held, o + 0x3E5 + 2 * i);
                if (h.Attribute != null && i < h.Attribute.Length && h.Attribute[i] is int wert)
                {
                    int neu = Math.Max(0, Math.Min(9999, wert));
                    if (neu != alt || Stufe != stufeAlt)
                        Attribut(i, alt, neu, stufeAlt);
                }
                else if (Stufe != stufeAlt)
                {
                    int start = Lies.U16(held, o + 0x41F + 2 * i);
                    H(held, o + 0x3E5 + 2 * i, alt + Wuchs(start, Stufe) - Wuchs(start, stufeAlt));
                }
            }
            if (h.Faehigkeiten != null)
                for (int i = 0; i < 8; i++)
                    if (h.Faehigkeiten.TryGetValue(held[o + 0x3F9 + i].ToString(), out int v) && held[o + 0x3F9 + i] != 0)
                        held[o + 0x401 + i] = (byte)Math.Max(1, Math.Min(255, v));

            if (h.Weg != null)
                foreach (var nr in h.Weg)
                    Weg(nr);
            if (h.Traegt != null)
                foreach (var t in h.Traegt.OrderBy(x => x.Value.Typ != 0))
                    Anlegen(t.Key, t.Value);
            StandAendern(h);
            if (h.Gold != null || h.Erfahrung != null)
                Schatten();
            var k = f.Lesen(0xC3);
            I(k, 0, Stufe);
            BitConverter.GetBytes((uint)Erfahrung).CopyTo(k, 0xFC);
            I(k, 0x100, Gold);
            f.Setzen(0xC3, k);
        }

        void Attribut(int i, int alt, int neu, int stufeAlt)
        {
            int start = Lies.U16(held, o + 0x41F + 2 * i),
                ruestung = Math.Max(0, alt - Wuchs(start, stufeAlt) - held[o + 0x3F1 + i]),
                ziel = Math.Max(0, neu - ruestung),
                b0 = Startwert(i) ?? start,
                platz = Math.Max(0, 255 - held[o + 0x3F8] - Math.Max(0, 216 - Stufe));
            while (b0 > 0 && Wuchs(b0, Stufe) > ziel)
                b0--;
            while (ziel - Wuchs(b0, Stufe) > platz && Wuchs(b0 + 1, Stufe) <= ziel)
                b0++;
            H(held, o + 0x3E5 + 2 * i, neu);
            H(held, o + 0x41F + 2 * i, b0);
            held[o + 0x3F1 + i] = (byte)(ziel - Wuchs(b0, Stufe));
        }

        static int Wuchs(int start, int stufe) => start + start * (Math.Max(1, stufe) - 1) / 10;

        int? Startwert(int i)
        {
            if (wesen == null)
                try
                {
                    wesen = File.ReadAllBytes(Path.Combine(ordner, @"PAK\Creature.pak"));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    wesen = new byte[0];
                }
            for (int p = 0x100; p + 86 <= wesen.Length; p += 86)
                if (Lies.I32(wesen, p) == Klasse)
                    return wesen[p + 12 + i];
            return null;
        }

        byte[] wesen;

        bool Alleinwaffe(int nr) =>
            Ding(nr, out int r, out _)
            && satzVon.TryGetValue(Lies.I32(dinge, r + 0x16), out int q)
            && (w[q + 5] == 8 || w[q + 5] == 9 || Beidhaendig(Lies.I32(dinge, r + 0x16)));

        bool LinksHauptwaffe() => Angelegt(13) == 0 && Alleinwaffe(Angelegt(12));

        int Platzwahl => Lies.U16(taschen, tasche + Waffen + Gewaehlt);

        int Paar(int platz) => tasche + Waffen + 24 * Platzwahl + 12 * (platz - 12);

        bool PaarPasst => Platzwahl < 5 && Lies.I32(taschen, Paar(12)) == Angelegt(12) && Lies.I32(taschen, Paar(13)) == Angelegt(13);

        public Dictionary<int, int> Besitz()
        {
            var l = Enumerable.Range(0, 19).Select(Angelegt).Concat(Rucksack().Select(x => x.Nr));
            bool passt = PaarPasst;
            for (int p = 0; p < 5; p++)
                if (!passt || p != Platzwahl)
                {
                    int q = tasche + Waffen + 24 * p;
                    l = l.Concat(new[] { Lies.I32(taschen, q), Lies.I32(taschen, q + 12) });
                }
            return l.Where(nr => nr != 0 && ort.ContainsKey(nr)).GroupBy(nr => nr).ToDictionary(g => g.Key, g => g.Count());
        }

        public int Art(int nr) => ort.TryGetValue(nr, out int r) ? Lies.I32(dinge, r + 0x16) : 0;

        public readonly List<int> Neue = new List<int>();

        bool Beidhaendig(int typ) =>
            satzVon.TryGetValue(typ, out int q)
            && (w[q - 0x62] == 2 || w[q - 0x62] == 3 || w[q - 0x62] == 4 || w[q - 0x62] == 7 || w[q - 0x62] == 12);

        void Anlegen(string platz, Teilwunsch t)
        {
            if (!Plaetze.TryGetValue(platz, out int i))
                throw new LeseFehler(T.X("Unbekannter Platz: ", "Unknown slot: ") + platz);
            if (LinksHauptwaffe())
            {
                if (platz == "waffe")
                    i = 12;
                else if (platz == "schild" && t.Typ == 0)
                    return;
            }
            int alt = Angelegt(i),
                quelle = 0;
            if (t.Typ != 0 && !satzVon.TryGetValue(t.Typ, out quelle))
                throw new LeseFehler(T.X("Diesen Gegenstand kennt das Spiel nicht: ", "The game does not know this item: ") + t.Typ);
            bool gleich = Ding(alt, out int r, out int s) && Lies.I32(dinge, r + 0x16) == t.Typ;
            if (!gleich)
            {
                if ((platz == "waffe" || platz == "schild") && !PaarPasst)
                    throw new LeseFehler(
                        T.X(
                            "In diesem Spielstand passen die Waffenplätze nicht zu dem, was der Held in den Händen hat. Waffe und Schild kann ich hier nicht sicher ändern, deshalb ist nichts gespeichert. Lade den Stand einmal in Sacred und speichere dort neu, dann geht es.",
                            "In this save the weapon slots do not match what the hero is holding. I cannot change weapon and shield safely here, so nothing was saved. Load the save once in Sacred and save again there, then it works."
                        )
                    );
                if (alt != 0)
                    Wegstecken(i);
                if (t.Typ == 0)
                    return;
                int art = w[quelle + 5];
                if (platz == "waffe")
                {
                    i = LinkeHand.Contains(art) ? 12 : 13;
                    if (Beidhaendig(t.Typ))
                    {
                        Wegstecken(12);
                        Wegstecken(13);
                    }
                    else if (Alleinwaffe(Angelegt(12)))
                        Wegstecken(12);
                }
                if (platz == "schild" && Ding(Angelegt(13), out int r3, out int s3) && Beidhaendig(Lies.I32(dinge, r3 + 0x16)))
                    throw new LeseFehler(
                        T.X("Mit einer Zweihandwaffe geht kein Schild.", "A shield does not work with a two-handed weapon.")
                    );
                if (Angelegt(i) != 0)
                    Wegstecken(i);
                int nr = Neu(t.Typ, quelle);
                Binden(i, nr);
                Ding(nr, out r, out s);
            }
            if (t.Schaden != null)
                for (int e = 0; e < 4 && e < t.Schaden.Length; e++)
                {
                    int bisAlt = S(dinge, s + SchadenOrt[4 + e]),
                        von = S(dinge, s + SchadenOrt[e]),
                        bis = Math.Max(0, Math.Min(32000, t.Schaden[e]));
                    if (bis == bisAlt)
                        continue;
                    S(dinge, s + SchadenOrt[4 + e], bis);
                    S(dinge, s + SchadenOrt[e], bisAlt > 0 ? (int)((long)von * bis / bisAlt) : bis * 7 / 10);
                }
            if (t.Wider != null)
                for (int e = 0; e < 4 && e < t.Wider.Length; e++)
                    S(dinge, s + WiderOrt[e], Math.Max(0, Math.Min(32000, t.Wider[e])));
        }

        void Binden(int platz, int nr)
        {
            I(held, o + 0x1B3 + 4 * platz, nr);
            if (platz == 12 || platz == 13)
                I(taschen, Paar(platz), nr);
        }

        void Zustand(int r, bool angelegt)
        {
            dinge[r + 0x1A] = 2;
            dinge[r + 0x1B] = (byte)(angelegt ? 0x14 : 0x02);
            dinge[r + 0x1C] = 0;
            dinge[r + 0x1D] = 4;
            dinge[r + 0x2D] = (byte)(angelegt ? 1 : 0);
        }

        void Wegstecken(int platz)
        {
            int nr = Angelegt(platz);
            if (nr == 0)
                return;
            if (!Ding(nr, out int r, out int s))
            {
                Binden(platz, 0);
                return;
            }

            Binden(platz, 0);
            if (Besitz().ContainsKey(nr))
                return;
            Hineinlegen(nr, Lies.I32(dinge, r + 0x16));
            Zustand(r, false);
        }

        void Hineinlegen(int nr, int typ)
        {
            int b = 2,
                h = 2;
            if (satzVon.TryGetValue(typ, out int q))
            {
                b = Math.Max(1, (int)w[q - 0x80 + 0x1C]);
                h = Math.Max(1, (int)w[q - 0x80 + 0x1D]);
            }
            int z = tasche + Zellen;
            const int B = 20,
                H = 8;
            bool Frei(int x, int y) => (taschen[z + 12 * (y * B + x) + 4] & 1) == 0 && Lies.U32(taschen, z + 12 * (y * B + x)) == 0;
            for (int y = 0; y + h <= H; y++)
            for (int x = 0; x + b <= B; x++)
            {
                bool frei = true;
                for (int j = 0; j < h && frei; j++)
                for (int i = 0; i < b && frei; i++)
                    frei = Frei(x + i, y + j);
                if (!frei)
                    continue;
                for (int j = 0; j < h; j++)
                for (int i = 0; i < b; i++)
                {
                    int c = z + 12 * ((y + j) * B + x + i);
                    Array.Clear(taschen, c, 12);
                    taschen[c + 4] = 1;
                    if (i == 0 && j == 0)
                    {
                        I(taschen, c, nr);
                        taschen[c + 5] = (byte)b;
                        taschen[c + 6] = (byte)h;
                        H2(c + 8, typ);
                    }
                    else
                    {
                        taschen[c + 5] = (byte)x;
                        taschen[c + 6] = (byte)y;
                    }
                }
                return;
            }
            throw new LeseFehler(
                T.X(
                    "Im Rucksack ist kein Platz mehr. Mach dort zuerst etwas frei.",
                    "Your backpack has no room left. Make some space first."
                )
            );
        }

        void H2(int q, int v) => BitConverter.GetBytes((ushort)v).CopyTo(taschen, q);

        int Familie(int quelle)
        {
            switch (w[quelle + 5])
            {
                case 7:
                    return 13;
                case 13:
                    return 6;
                case 16:
                    return 17;
                case 17:
                    return 22;
                case 18:
                    return 23;
                case 19:
                    return 19;
                case 20:
                    return 21;
                case 26:
                    return 18;
                case 27:
                    return 24;
                case 28:
                    return 25;
                case 32:
                    return 26;
                case 29:
                    return Modellart(quelle);
                default:
                    return 5;
            }
        }

        int Neu(int typ, int quelle)
        {
            int familie = Familie(quelle);
            if (familie == 1 || familie == 10 || familie == 27)
                throw new LeseFehler(
                    T.X("Dieses Stück verträgt das Spiel nicht im Rucksack.", "The game cannot handle this item in the backpack.")
                );
            int anhang = IstHeld ? 0
                : familie == 5 ? 24
                : familie == 4 ? 6
                : 4,
                art0 = familie == 15 || familie == 4 ? 0x102 : 0x182;
            var rec = new byte[Kopf + Satz + 12 + anhang];
            int lfd = 1 + ort.Where(k => IstHeld || k.Key > 16).Max(k => (int)Lies.U16(dinge, k.Value + 0x39));
            if (lfd > 65535)
                lfd = 1;
            int nr,
                stelle;
            if (IstHeld)
            {
                nr = ort.Keys.Max() + 1;
                stelle = -1;
                int zahl = Lies.I32(dinge, 0),
                    p = 4,
                    i = 0;
                var nach = ort.ToDictionary(k => k.Value + 4, k => k.Key);
                while (i < zahl && p + 4 <= dinge.Length)
                {
                    uint t = Lies.U32(dinge, p);
                    if (t == 0)
                    {
                        stelle = p;
                        p += 4;
                        i++;
                    }
                    else if (t == 0xBAADF00D)
                        p += 20;
                    else
                    {
                        int n = dinge[p + 255],
                            art = Lies.U16(dinge, p + 8),
                            q = p + 256;
                        for (int s = 0; s <= n; s++)
                            q +=
                                art == 257 ? 0x379
                                : art == 385 && Lies.U32(dinge, q) == 33554432 ? Math.Max(Lies.I32(dinge, q + 12), 0x379)
                                : Satz;
                        p = q + 12;
                        i++;
                    }
                }
            }
            else
            {
                nr = 0;
                stelle = -1;
                var l = ort.Where(k => k.Key > 16).OrderBy(k => k.Key).ToList();
                int zahl = Lies.I32(dinge, 4);
                for (int i = l.Count - 1; i >= 0 && stelle < 0; i--)
                {
                    bool letzter = i + 1 == l.Count;
                    int leer = (letzter ? zahl : l[i + 1].Key) - l[i].Key - 1;
                    if (leer < 1 || !Ding(l[i].Key, out int r, out int s))
                        continue;
                    int p = s + Satz + 12;
                    if (p + 32 > dinge.Length || Lies.U32(dinge, p - 4) != Ende)
                        continue;
                    if (Lies.U32(dinge, p) == 0xBAADF00D)
                        p += 20;
                    else if (Lies.U16(dinge, p) == 0)
                        p += 2;
                    if (Lies.U32(dinge, p) != Anfang)
                        continue;
                    p += 4;
                    if (
                        p + 4 * leer > dinge.Length
                        || !letzter && p + 4 * leer != l[i + 1].Value
                        || Enumerable.Range(p, 4 * leer).Any(q => dinge[q] != 0)
                    )
                        continue;
                    stelle = p;
                    nr = l[i].Key + 1;
                }
            }
            if (stelle < 0)
                throw new LeseFehler(
                    IstHeld
                        ? T.X(
                            "In dieser Heldendatei ist kein Platz für noch ein neues Stück. Nimm im Rucksack etwas heraus, dann klappt es.",
                            "This hero file has no room for another new item. Take something out of the backpack, then it works."
                        )
                        : T.X("In diesem Spielstand ist kein Platz für ein neues Stück.", "This save has no room for a new item.")
                );
            I(rec, 0, familie);
            I(rec, 4, IstHeld ? typ : unchecked((int)Marke));
            I(rec, 8, unchecked((int)Marke2));
            I(rec, 0xC, art0 | 0x10 << 16);
            I(rec, 0x12, nr);
            I(rec, 0x16, typ);
            var muster = ort.Where(k =>
                    (IstHeld || k.Key > 16)
                    && Ding(k.Key, out int r1, out int s1)
                    && Lies.U16(dinge, r1 + 0xC) == 386
                    && dinge[r1 + 0x1B] == 0x14
                )
                .Select(k => k.Value)
                .DefaultIfEmpty(-1)
                .First();
            if (muster >= 0)
            {
                Buffer.BlockCopy(dinge, muster + 0xE, rec, 0xE, 4);
                Buffer.BlockCopy(dinge, muster + 0x3F, rec, 0x3F, 0xFF - 0x3F);
            }
            H(rec, 0x39, lfd);
            I(rec, 0xFF, unchecked((int)Ende));
            rec[0x103] = 0;
            Buffer.BlockCopy(w, quelle, rec, Kopf, Satz);
            I(rec, Kopf + Satz + 8, unchecked((int)Ende));
            if (!IstHeld)
            {
                if (familie == 5)
                    I(rec, Kopf + Satz + 12, unchecked((int)0xBAADF00D));
                I(rec, rec.Length - 4, unchecked((int)Anfang));
            }
            if (IstHeld && muster >= 0)
                Buffer.BlockCopy(dinge, muster + 0xFF, rec, 0xFF, 4);
            int ab = 4 - Vor;
            var neu = new byte[dinge.Length - 4 + rec.Length - ab];
            Buffer.BlockCopy(dinge, 0, neu, 0, stelle);
            Buffer.BlockCopy(rec, ab, neu, stelle, rec.Length - ab);
            Buffer.BlockCopy(dinge, stelle + 4, neu, stelle + rec.Length - ab, dinge.Length - stelle - 4);
            bool eins = ReferenceEquals(held, dinge);
            dinge = neu;
            if (eins)
                held = neu;
            Suchen();
            if (!ort.TryGetValue(nr, out int hier))
                throw SacredDatei.Kaputt();
            Zustand(hier, true);
            Neue.Add(nr);
            return nr;
        }

        public byte[] Bauen()
        {
            if (IstHeld)
            {
                f.Setzen(0xC7, held);
                f.Setzen(0xC8, dinge);
                f.Setzen(0xCA, taschen);
            }
            else
            {
                f.Setzen(0xA0, dinge);
                f.Setzen(0x8D, taschen);
                if (skript != null)
                    f.Setzen(0xA1, skript);
            }
            return f.Bauen();
        }
    }
}
