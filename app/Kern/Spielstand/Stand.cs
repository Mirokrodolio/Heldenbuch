using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Spielstand
{
    public enum Ort
    {
        Angelegt,
        Waffenplatz,
        Rucksack,
        Truhe,
        Begleiter,
        Fach,
        GemeinsameTruhe,
        Boden,
    }

    public sealed class Fund
    {
        public Gegenstand G;
        public Ort Ort;
        public int Platz = -1,
            Spalte = -1,
            Zeile = -1;
        public Stand Stand;
        public string Von = "";
        public string Ortstext => Orte.Text(Ort, Platz);
        public string Held => Stand?.Held.Name ?? Von;
        public string Quelle => Stand == null ? T.X("Gemeinsame Truhe", "Shared stash") : Stand.Titel;
    }

    public static class Orte
    {
        public static string Text(Ort o, int platz) =>
            o == Ort.Angelegt ? T.X("trägt es", "wearing it")
            : o == Ort.Waffenplatz ? T.X("Waffenplatz ", "weapon slot ") + (platz + 1)
            : o == Ort.Rucksack ? T.X("Rucksack", "backpack")
            : o == Ort.Truhe ? T.X("Truhe", "chest")
            : o == Ort.Begleiter ? T.X("Begleiter", "companion")
            : o == Ort.GemeinsameTruhe ? T.X("gemeinsame Truhe", "shared stash")
            : o == Ort.Boden ? T.X("liegt am Boden", "lying on the ground")
            : T.X("anderes Fach", "other storage");
    }

    public sealed class HeldInfo
    {
        public string Name = "";
        public int Klasse,
            Stufe;
        public long Erfahrung,
            Gold;
        public string Klassenname => Gegenstaende.Klassenname(Klasse);
    }

    public sealed class Stand
    {
        public string Pfad,
            Datei,
            EigenerName = "",
            Fehler;

        public string Warnung;
        public bool IstHeld,
            Netz;
        public DateTime Zeit;
        public HeldInfo Held = new HeldInfo();
        public ushort[] Bild;
        public int Jahr,
            Monat,
            Tag,
            Stunde,
            Minute;

        public int RucksackFrei = -1;
        public bool RucksackEng;
        public const int BildBreite = 128,
            BildHoehe = 96;

        public int Nummer
        {
            get
            {
                var z = new string(Path.GetFileNameWithoutExtension(Datei).SkipWhile(c => !char.IsDigit(c)).ToArray());
                return int.TryParse(z, out var n) ? n : -1;
            }
        }
        public string Titel =>
            IstHeld ? T.X("Heldendatei ", "Hero file ") + Nummer.ToString("00")
            : Nummer == 0 ? T.X("Schnellspeicherung", "Quicksave")
            : Nummer > 0 ? T.X("Stand ", "Save ") + Nummer
            : Datei;
        public string Spielzeit =>
            Jahr == 0 ? "" : T.X($"Tag {Tag}.{Monat}.{Jahr}, {Stunde}:{Minute:00} Uhr", $"day {Tag}/{Monat}/{Jahr}, {Stunde}:{Minute:00}");
        public string NameUndKlasse => Held.Klasse + "|" + Held.Name.ToUpperInvariant();

        public int HeldNr;

        public string Heldenschluessel => NameUndKlasse + "|" + HeldNr;

        public static Stand Kurz(string pfad)
        {
            var s = new Stand
            {
                Pfad = pfad,
                Datei = Path.GetFileName(pfad),
                IstHeld = !pfad.EndsWith(".pak", StringComparison.OrdinalIgnoreCase),
            };
            try
            {
                s.Zeit = File.GetLastWriteTime(pfad);
                var f = new SacredDatei(pfad);
                s.IstHeld = f.IstHeld;
                s.Netz = f.Netz;
                s.Zeit = f.Zeit;
                if (f.Abgeschnitten)
                    s.Warnung = T.X(
                        "Diese Datei ist unvollständig. Du siehst nur, was noch lesbar ist, und das Spiel kann sie vielleicht nicht mehr laden.",
                        "This file is incomplete. You only see what can still be read, and the game may no longer be able to load it."
                    );
                var c3 = f.Abschnitt(0xC3);
                if (c3 == null)
                    throw SacredDatei.Kaputt();
                s.Held = new HeldInfo
                {
                    Stufe = Lies.I32(c3, 0),
                    Klasse = Lies.I32(c3, 4),
                    Name = Lies.Text16(c3, 8, 64).Trim(),
                    Erfahrung = Lies.U32(c3, 0xFC),
                    Gold = Lies.I32(c3, 0x100),
                };
                if (s.Held.Stufe < 0 || s.Held.Stufe > 999)
                    throw SacredDatei.Kaputt();
                if (!s.IstHeld)
                {
                    var n = f.Abschnitt(0x83);
                    if (n != null)
                    {
                        var t = Lies.Text(n, 0, 64).Trim();
                        s.EigenerName = t.StartsWith("<") || t == "QUICKSAVE" ? "" : t;
                    }
                    var b = f.Abschnitt(0x93);
                    if (b != null && b.Length >= BildBreite * BildHoehe * 2)
                    {
                        s.Bild = new ushort[BildBreite * BildHoehe];
                        Buffer.BlockCopy(b, 0, s.Bild, 0, s.Bild.Length * 2);
                    }
                    var zeit = f.Abschnitt(0x95);
                    if (zeit != null)
                    {
                        var m = System.Text.RegularExpressions.Regex.Match(
                            Lies.Text16(zeit, 0, 100),
                            @"\[\s*(\d+)/\s*(\d+)/\s*(\d+)\].*\[\s*(\d+)\.\s*(\d+)\]"
                        );
                        if (m.Success && Enumerable.Range(1, 5).All(i => m.Groups[i].Length <= 6))
                        {
                            int Z(int i) => int.Parse(m.Groups[i].Value);
                            s.Tag = Z(1);
                            s.Monat = Z(2);
                            s.Jahr = Z(3);
                            s.Stunde = Z(4);
                            s.Minute = Z(5);
                        }
                    }
                }
            }
            catch (LeseFehler e)
            {
                s.Fehler = e.Message;
            }
            catch (Exception)
            {
                s.Fehler = SacredDatei.Kaputt().Message;
            }
            return s;
        }

        public static List<Stand> Alle(string spielordner, bool auchHelden = true)
        {
            if (!Directory.Exists(spielordner))
                throw new LeseFehler(T.X("Der Spielordner ist nicht mehr da: ", "The game folder is gone: ") + spielordner);
            var o = Ancaria.Kern.Startzentrale.Spielart.Ordner(spielordner);
            if (!Ancaria.Kern.Startzentrale.Spielart.Offen(o))
                return new List<Stand>();
            var l = Directory
                .GetFiles(o)
                .Where(p =>
                {
                    var n = Path.GetFileName(p).ToUpperInvariant();
                    return n.StartsWith("GAME") && n.EndsWith(".PAK") || auchHelden && n.StartsWith("HERO") && n.EndsWith(".PAX");
                });
            return l.Select(Kurz)
                .OrderBy(s => s.IstHeld)
                .ThenBy(s => s.Fehler != null)
                .ThenByDescending(s => s.Zeit)
                .ThenBy(s => s.Datei, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public Questbuch QuestsLesen(Spieltexte t)
        {
            if (IstHeld)
                throw new LeseFehler(
                    T.X(
                        "Heldendateien enthalten keine Quests. Bitte einen Spielstand wählen.",
                        "Hero files contain no quests. Please choose a save."
                    )
                );
            return new Questbuch(new SacredDatei(Pfad).Abschnitt(0xA1) ?? throw SacredDatei.Kaputt(), t, Held.Klasse);
        }

        const int Zellen = 1036,
            Behaelter = 4444,
            Waffenplaetze = 0x100C,
            Koerperplaetze = 19;

        public List<Fund> GegenstaendeLesen(Gegenstaende db, bool boden = false)
        {
            var f = new SacredDatei(Pfad);
            var l = f.IstHeld ? AusHeld(f, db) : AusStand(f, db, boden);
            foreach (var x in l)
                x.Stand = this;
            return l;
        }

        sealed class Objekt
        {
            public int Ort,
                Satz,
                Anzahl,
                Typ;
            public uint Name;
            public bool Welt;
        }

        static readonly byte[] Objektmarke = { 0xEF, 0xBE, 0xAD, 0xBA, 0x0D, 0xF0, 0xED, 0xFE };

        List<Fund> AusStand(SacredDatei f, Gegenstaende db, bool boden)
        {
            var a = f.Abschnitt(0xA0);
            var x = f.Abschnitt(0x8D);
            if (a == null || x == null)
                throw SacredDatei.Kaputt();
            var dinge = new Dictionary<int, Objekt>();
            var wesen = new Dictionary<int, int>();
            for (int q = Lies.Suche(a, Objektmarke, 8); q >= 0; q = Lies.Suche(a, Objektmarke, q + 8))
            {
                int r = q - 4;
                if (r + 0x40 > a.Length)
                    break;
                int nr = Lies.I32(a, r + 0x12),
                    typ = Lies.I32(a, r + 0x16);

                int n = r + 260 <= a.Length && Lies.U32(a, r + 0xFF) == 0xBAADC0DE ? a[r + 259] : -1,
                    satz = r + 260 + Gegenstaende.Satz * n;
                if (n >= 0 && n <= 8 && satz + Gegenstaende.Satz <= a.Length)
                    dinge[nr] = new Objekt
                    {
                        Ort = r,
                        Anzahl = n,
                        Satz = satz,
                        Typ = typ,
                        Name = Lies.U32(a, r + 0x3B),
                        Welt = (a[r + 0x1A] & 2) == 0,
                    };
                else if (nr >= 1 && nr <= 16)
                    wesen[nr] = r;
            }
            var l = new List<Fund>();
            var fertig = new HashSet<int>();
            Fund Neu(int nr, Ort ort, int platz)
            {
                if (nr == 0 || !dinge.TryGetValue(nr, out var o) || !fertig.Add(nr))
                    return null;
                var g = db.Bauen(a, o.Satz, o.Typ, o.Name, o.Anzahl);
                g.Nummer = nr;
                var fu = new Fund
                {
                    G = g,
                    Ort = ort,
                    Platz = platz,
                };
                l.Add(fu);
                return fu;
            }
            foreach (var w in wesen.OrderBy(k => k.Key))
                for (int i = 0; i < Koerperplaetze; i++)
                    if (w.Value + 0x1AB + 4 * i + 4 <= a.Length)
                        Neu(Lies.I32(a, w.Value + 0x1AB + 4 * i), w.Key == 1 ? Ort.Angelegt : Ort.Begleiter, i);
            int zahl = Lies.I32(x, 0),
                p = 4;
            if (zahl < 0 || zahl > 256)
                throw SacredDatei.Kaputt();
            for (int c = 0; c < zahl; c++)
            {
                if (Lies.U32(x, p) != 0xDEADC0DE)
                    throw SacredDatei.Kaputt();

                if (c < 20 || c > 22)
                {
                    var ort =
                        c == 1 ? Ort.Rucksack
                        : c == 17 ? Ort.Truhe
                        : c >= 2 && c <= 16 ? Ort.Begleiter
                        : Ort.Fach;
                    Raster(x, p + 4, ort, Neu, c == 1);
                    if (c >= 1 && c <= 16)
                        for (int i = 0; i < 10; i++)
                            Neu(Lies.I32(x, p + 4 + Waffenplaetze + 12 * i), c == 1 ? Ort.Waffenplatz : Ort.Begleiter, i / 2);
                }
                p += 4 + Behaelter;
                if (c == zahl - 1)
                    break;
                int weiter = p;
                while (weiter < p + 512 && weiter + 4 <= x.Length && Lies.U32(x, weiter) != 0xDEADC0DE)
                    weiter++;
                p = weiter;
            }
            if (boden)
                foreach (var o in dinge.Where(k => k.Value.Welt && !fertig.Contains(k.Key)).OrderBy(k => k.Key).ToList())
                    if (Gegenstaende.GruppeVon(a[o.Value.Satz + 5]) != Gruppe.Sonstiges)
                        Neu(o.Key, Ort.Boden, -1);
            return l;
        }

        public void RucksackLesen()
        {
            var x = new SacredDatei(Pfad).Abschnitt(IstHeld ? 0xCAu : 0x8Du) ?? throw SacredDatei.Kaputt();
            int p = 0;
            if (!IstHeld)
            {
                p = 4 + 4 + Behaelter;
                while (p < 4 + 4 + Behaelter + 512 && Lies.U32(x, p) != 0xDEADC0DE)
                    p++;
                if (Lies.U32(x, p) != 0xDEADC0DE)
                    throw SacredDatei.Kaputt();
                p += 4;
            }
            Raster(x, p, Ort.Rucksack, (nr, ort, platz) => null, true);
        }

        void Raster(byte[] x, int b, Ort ort, Func<int, Ort, int, Fund> neu, bool rucksack)
        {
            int w = Lies.U16(x, b + 8),
                h = Lies.U16(x, b + 10);
            if (w == 0 || h == 0 || w > 64 || h > 64 || Zellen + 12 * w * h > Behaelter)
                return;
            var belegt = new bool[w, h];
            for (int k = 0; k < w * h; k++)
            {
                int z = b + Zellen + 12 * k;
                if (z + 12 > x.Length)
                    throw SacredDatei.Kaputt();
                int nr = Lies.I32(x, z);
                if (nr == 0)
                    continue;
                for (int i = 0; i < x[z + 5] && k % w + i < w; i++)
                for (int j = 0; j < x[z + 6] && k / w + j < h; j++)
                    belegt[k % w + i, k / w + j] = true;
                var f = neu(nr, ort, -1);
                if (f != null)
                {
                    f.Spalte = k % w;
                    f.Zeile = k / w;
                }
            }
            if (!rucksack)
                return;
            RucksackFrei = belegt.Cast<bool>().Count(v => !v);
            RucksackEng = true;
            for (int i = 0; i + 2 <= w && RucksackEng; i++)
            for (int j = 0; j + 4 <= h && RucksackEng; j++)
            {
                bool frei = true;
                for (int m = 0; m < 8 && frei; m++)
                    frei = !belegt[i + m % 2, j + m / 2];
                if (frei)
                    RucksackEng = false;
            }
        }

        List<Fund> AusHeld(SacredDatei f, Gegenstaende db)
        {
            var c8 = f.Abschnitt(0xC8);
            var c7 = f.Abschnitt(0xC7);
            if (c8 == null || c7 == null)
                throw SacredDatei.Kaputt();
            var dinge = new Dictionary<int, Objekt>();
            int zahl = Lies.I32(c8, 0),
                p = 4;
            for (int i = 0; i < zahl && p + 4 <= c8.Length; )
            {
                uint typ = Lies.U32(c8, p);
                if (typ == 0)
                {
                    p += 4;
                    i++;
                    continue;
                }
                if (typ == 0xBAADF00D)
                {
                    p += 20;
                    continue;
                }
                if (Lies.U32(c8, p + 4) != 0xFEEDF00D || p + 256 > c8.Length)
                    throw SacredDatei.Kaputt();
                int art = Lies.U16(c8, p + 8),
                    n = c8[p + 255],
                    q = p + 256,
                    letzter = q,
                    groesse = 0;
                for (int s = 0; s <= n; s++)
                {
                    int gr = Gegenstaende.Satz;
                    if (art == 257)
                        gr = 0x379;
                    else if (art == 385 && Lies.U32(c8, q) == 33554432)
                        gr = Math.Max(Lies.I32(c8, q + 12), 0x379);
                    letzter = q;
                    groesse = gr;
                    if (gr <= 0 || q + (long)gr > c8.Length)
                        throw SacredDatei.Kaputt();
                    q += gr;
                }
                if (groesse == Gegenstaende.Satz)
                    dinge[Lies.I32(c8, p + 0xE)] = new Objekt
                    {
                        Ort = p,
                        Satz = letzter,
                        Anzahl = n,
                        Typ = (int)typ,
                        Name = Lies.U32(c8, p + 0x37),
                    };
                p = q + 12;
                i++;
            }
            var l = new List<Fund>();
            var fertig = new HashSet<int>();
            Fund Neu(int nr, Ort ort, int platz)
            {
                if (nr == 0 || !dinge.TryGetValue(nr, out var o) || !fertig.Add(nr))
                    return null;
                var g = db.Bauen(c8, o.Satz, o.Typ, o.Name, o.Anzahl);
                g.Nummer = nr;
                var fu = new Fund
                {
                    G = g,
                    Ort = ort,
                    Platz = platz,
                };
                l.Add(fu);
                return fu;
            }
            for (int i = 0; i < Koerperplaetze; i++)
                Neu(Lies.I32(c7, 0x1B3 + 4 * i), Ort.Angelegt, i);
            var ca = f.Abschnitt(0xCA);
            if (ca != null)
            {
                Raster(ca, 0, Ort.Rucksack, Neu, true);
                if (ca.Length >= Waffenplaetze + 120)
                    for (int i = 0; i < 10; i++)
                        Neu(Lies.I32(ca, Waffenplaetze + 12 * i), Ort.Waffenplatz, i / 2);
            }
            var cb = f.Abschnitt(0xCB);
            if (cb != null)
                Raster(cb, 0, Ort.Truhe, Neu, false);
            return l;
        }
    }
}
