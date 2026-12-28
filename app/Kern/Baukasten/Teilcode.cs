using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Baukasten
{
    using Zeile = Dictionary<string, string>;

    public sealed class Teilstueck
    {
        public Vorlage V;
        public string Ordner;
        public Werte W;
        public bool Deutsch = true;
        public string Id,
            Von = "";
        public List<string> Ideen = new List<string>();
        public List<Teilstueck> Dabei = new List<Teilstueck>();
    }

    public static class Teilcode
    {
        public const string Vorsatz = "ANCMOD1-";
        public const int Leih = 900000,
            HoechstensRoh = 1 << 18,
            HoechstensCode = 170000,
            HoechstensNamen = 3;
        const int Dabeimax = 6;
        static readonly Regex Anfang = new Regex(
            string.Join(@"[\s\u200B-\u200D\uFEFF`>*]{0,4}", "ANCMOD".Select(c => c.ToString()))
                + @"[\s\u200B-\u200D\uFEFF`>*]{0,4}(\d{1,3})[\s\u200B-\u200D\uFEFF`>*]{0,4}[-\u2010-\u2013]",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        );

        static readonly string[] Boss6 =
        {
            "name",
            "name_en",
            "stufe=0",
            "leben=5",
            "schaden=1.5",
            "groesse=1.3",
            "ruf",
            "ruf_en",
            "gefolge=0",
            "gefolge_art=85",
        };

        static string Antwort(int n) => $"a{n} a{n}_en a{n}_sagt a{n}_sagt_en a{n}_dann=weiter a{n}_gold=0";

        static readonly (string Id, int Fassung, string Felder)[] Tafel =
        {
            ("haendler", 1, "name art=haendler ort aussehen=692 ware[ding guete=0] nur_eigene=1"),
            ("gespraech", 1, "name ort aussehen=646 begruessung fragen[frage antwort] abschied gold=0 ding geschenktext"),
            (
                "boss",
                1,
                "name kreatur=38 ort stufe=20 leben=5 schaden=1.5 groesse=1.3 ruf gefolge=0 gefolge_art=85 gold=1000 ding wiederkehr=0"
            ),
            (
                "quest",
                1,
                "titel titel_en gold=500 erfahrung=1000 ding schluss schluss_en leute[id name name_en aussehen=640 ort sonst sonst_en danach danach_en] schritte[id art=reden wer ding kreatur=512 anzahl=1 wo=hier liegt=1 ort weite=8 "
                    + string.Join(" ", Boss6)
                    + " text text_en "
                    + Antwort(1)
                    + " "
                    + Antwort(2)
                    + " "
                    + Antwort(3)
                    + " knopf knopf_en dank dank_en ankunft ankunft_en aufgabe aufgabe_en danach=weiter]"
            ),
            (
                "gegenstand",
                1,
                "bekommen=rucksack teile[nr ding name name_en klassen guete=8 fassungen=0 von0=0 bis0=0 von1=0 bis1=0 von2=0 bis2=0 von3=0 bis3=0 schutz0=0 schutz1=0 schutz2=0 schutz3=0 angriff=0 verteidigung=0 boni] set=0 setname setname_en setboni[ab=2 was=angriff wert=20]"
            ),
            ("beute", 1, "ding chance=10 wer=alle gegner[kreatur] menge=1 selten=1"),
            ("gegnerwerte", 1, "gegner[kreatur leben=2 schaden=1] alle_leben=1 alle_schaden=1"),
            ("text", 1, "texte[text neu]"),
            ("fenster", 1, "titel text taste=insert knoepfe[name was=heilen wert]"),
            ("reisepunkt", 1, "titel orte[name ort] taste=insert preis=0 kampf=1"),
            (
                "aufstellen",
                1,
                "figuren[id art=figur kreatur name ort richtung=0 spruch stufe=0 staerke=normal verhalten=wacht wieder=0 weg wegart=kreis gang=gehen pause=0]"
            ),
        };

        static readonly string[] Worte = (
            "0 1 2 3 4 5 6 7 8 12 13 15 haendler schmied kampfkunst reden besiegen bringen gehen boss hier ueberall rucksack nein angriff ruestung tempo lauf kunst leben schaden0 schaden1 schaden2 schaden3 schutz0 schutz1 schutz2 schutz3 alle bestimmte "
            + "insert delete home pageup pagedown pause f4 f12 t z x g k u y num0 num1 num2 num3 num4 num5 num6 num7 num8 num9 mouse4 mouse5 heilen gold meldung schliessen figur gegner schwach normal stark riese wacht jagt kreis rueck rennen"
        ).Split(' ');
        static readonly string[] Wohin = { "weiter", "bleib", "sieg", "ende" };

        sealed class Spalte
        {
            public string Id,
                Sonst = "";
            public List<Spalte> Unter;
        }

        static List<Spalte> Spalten(string s)
        {
            var l = new List<Spalte>();
            foreach (Match m in Regex.Matches(s, @"(\w+)(?:=(\S+?))?(?:\[([^\]]*)\])?(?=\s|$)"))
                l.Add(
                    new Spalte
                    {
                        Id = m.Groups[1].Value,
                        Sonst = m.Groups[2].Value,
                        Unter = m.Groups[3].Success ? Spalten(m.Groups[3].Value) : null,
                    }
                );
            return l;
        }

        static readonly Dictionary<string, List<Spalte>> spalten = new Dictionary<string, List<Spalte>>();

        static List<Spalte> SpaltenVon(string vorlage)
        {
            lock (spalten)
            {
                if (!spalten.TryGetValue(vorlage, out var l))
                    spalten[vorlage] = l = Spalten("modname " + Tafel.First(t => t.Id == vorlage).Felder);
                return l;
            }
        }

        internal static List<string> Luecken()
        {
            var r = new List<string>();
            foreach (var v in Vorlagen.Alle())
            {
                if (v.Id == "leer")
                    continue;
                if (!Tafel.Any(t => t.Id == v.Id))
                {
                    r.Add("Vorlage fehlt: " + v.Id);
                    continue;
                }
                void Reihe(string wo, IEnumerable<Feld> felder, List<Spalte> l)
                {
                    foreach (var f in felder)
                    {
                        if (wo == v.Id && f.Id == "autor")
                            continue;
                        var s = l.FirstOrDefault(x => x.Id == f.Id);
                        if (s == null)
                        {
                            r.Add("Feld fehlt: " + wo + "." + f.Id);
                            continue;
                        }
                        if (f.Art == Feldart.Liste)
                        {
                            if (s.Unter == null)
                                r.Add("Keine Liste: " + wo + "." + f.Id);
                            else
                                Reihe(wo + "." + f.Id, f.Unterfelder, s.Unter);
                        }
                        else if (f.Art == Feldart.Auswahl)
                        {
                            foreach (var a in f.Auswahl)
                                if (!Worte.Contains(a.Key))
                                    r.Add("Wort fehlt: " + wo + "." + f.Id + "=" + a.Key);
                            if (!f.Auswahl.Any(a => a.Key == s.Sonst))
                                r.Add("Vorgabe unbekannt: " + wo + "." + f.Id);
                        }
                    }
                    foreach (var s in l)
                        if (!felder.Any(f => f.Id == s.Id))
                            r.Add("Feld gibt es nicht mehr: " + wo + "." + s.Id);
                }
                Reihe(v.Id, v.AlleFelder(), SpaltenVon(v.Id));
            }
            return r;
        }

        static readonly Regex Farbe = new Regex(@"\\[cgw][0-9A-Fa-f]{8}|<n>", RegexOptions.CultureInvariant),
            Bild = new Regex(@"\\g[0-9A-Fa-f]{8}", RegexOptions.CultureInvariant),
            Setzt = new Regex(@"%(?:%|[-+ #0]*[\d*]*(?:\.[\d*]+)?(?:I64|I32|hh|h|ll|l|L|w)?([a-zA-Z]))", RegexOptions.CultureInvariant),
            Boese = new Regex(@"%[-+#0]*[\d*]*(?:\.[\d*]+)?(?:I64|I32|hh|h|ll|l|L|w)?[nsS]", RegexOptions.CultureInvariant);

        static bool Unsichtbar(string s, int i, bool zeilen)
        {
            char c = s[i];
            if (c == '\n')
                return !zeilen;
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= s.Length || !char.IsLowSurrogate(s[i + 1]))
                    return true;
                int p = char.ConvertToUtf32(c, s[i + 1]);
                return p >= 0xE0000 || (p & 0xFFFE) == 0xFFFE;
            }
            if (char.IsLowSurrogate(c))
                return i == 0 || !char.IsHighSurrogate(s[i - 1]) || Unsichtbar(s, i - 1, zeilen);
            if (
                Fueller.IndexOf(c) >= 0
                || c >= '\uFE00' && c < '\uFE0E'
                || Akzent(c) && i > 2 && Akzent(s[i - 1]) && Akzent(s[i - 2]) && Akzent(s[i - 3])
            )
                return true;
            var k = CharUnicodeInfo.GetUnicodeCategory(c);
            return k == UnicodeCategory.Control
                || k == UnicodeCategory.Format
                || k == UnicodeCategory.PrivateUse
                || k == UnicodeCategory.OtherNotAssigned
                || k == UnicodeCategory.LineSeparator
                || k == UnicodeCategory.ParagraphSeparator;
        }

        const string Fueller = "\u034F\u115F\u1160\u17B4\u17B5\u180B\u180C\u180D\u180E\u2800\u3164\uFFA0\uFFFD";

        static bool Akzent(char c)
        {
            var k = CharUnicodeInfo.GetUnicodeCategory(c);
            return k == UnicodeCategory.NonSpacingMark || k == UnicodeCategory.EnclosingMark;
        }

        static bool Sichtbar(string s) => s.Any(c => !char.IsWhiteSpace(c) && !Akzent(c));

        internal static string Rein(string s, bool zeilen, bool farben, int laenge)
        {
            if (Boeswillig)
                return s;
            s = (s ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace('\t', ' ');
            if (!zeilen)
                s = s.Replace('\n', ' ');
            var b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
                if (!Unsichtbar(s, i, zeilen))
                    b.Append(s[i]);
            s = b.ToString();
            while (Bild.IsMatch(s))
                s = Bild.Replace(s, "");
            if (!farben)
                while (Farbe.IsMatch(s))
                    s = Farbe.Replace(s, "");
            if (s.Length > laenge)
                s = s.Trim();
            return s;
        }

        public static string Name(string s)
        {
            s = Regex.Replace(Rein(s, false, false, 200), @"\s+", " ").Trim();
            if (s.Length > 30)
                s = s.Substring(0, char.IsHighSurrogate(s[29]) ? 29 : 30).Trim();
            return !Sichtbar(s) || Vergeben(s) ? "" : s;
        }

        public static bool Vergeben(string s)
        {
            var x = Umriss(s);
            return new[] { "ancariawerkstatt", "sacredgear", "kirides" }.Any(n => x.Contains(Umriss(n)));
        }

        static string Umriss(string s)
        {
            const string so =
                    "\u0430\u0435\u043E\u0440\u0441\u0443\u0445\u0456\u0455\u0501\u0261\u043A\u0442\u0432\u043C\u043D\u0433\u051D\u03BF\u03B1\u03B5\u03B9\u03BA\u03BD\u03C1\u03C4\u03C5\u0131\u04CF0134578|l$@!",
                ist = "aeopcyxisdgktbmhrwoaeiknptuiioieastbiisai";
            try
            {
                s = (s ?? "").Normalize(NormalizationForm.FormKD);
            }
            catch (ArgumentException)
            {
                return "";
            }
            var b = new StringBuilder();
            foreach (var c in s.ToLowerInvariant())
            {
                int i = so.IndexOf(c);
                if (i >= 0)
                    b.Append(ist[i]);
                else if (c >= 'a' && c <= 'z')
                    b.Append(c);
            }
            return b.ToString();
        }

        static HinweisFehler Passtnicht(string was, string de, string en) =>
            new HinweisFehler(
                T.X(
                    "Mit diesem Code stimmt etwas nicht, darum habe ich nichts eingebaut. Lass ihn dir noch einmal schicken. (",
                    "Something is wrong with this code, so nothing was installed. Ask for it to be sent again. ("
                )
                    + (was == null ? "" : was + ": ")
                    + T.X(de, en)
                    + ")"
            );

        static HinweisFehler Zuneu() =>
            new HinweisFehler(
                T.X(
                    "Dein Ancaria ist zu alt für diesen Mod. Er wurde mit einer neueren Fassung gebaut. Hol dir die neueste, dann füg den Code noch einmal ein.",
                    "Your Ancaria is too old for this mod. It was built with a newer version. Get the latest one, then paste the code again."
                )
            );

        static HinweisFehler Kaputt() =>
            new HinweisFehler(
                T.X(
                    "Der Code ist unvollständig oder hat einen Tippfehler. Bitte kopier ihn noch einmal ganz.",
                    "The code is incomplete or has a typo. Please copy all of it again."
                )
            );

        static void Textpruefen(Feld f, string wo, string s, bool spieltext, string vorher)
        {
            if (s.Length > f.Laenge)
                throw Passtnicht(wo, "zu lang", "too long");
            bool zeilen = f.Art == Feldart.Mehrzeilig;
            for (int i = 0; i < s.Length; i++)
                if (Unsichtbar(s, i, zeilen))
                    throw Passtnicht(wo, "unerlaubtes Zeichen", "character not allowed");
            if (s.Trim() != "" && !Sichtbar(s))
                throw Passtnicht(wo, "unerlaubtes Zeichen", "character not allowed");
            if (!zeilen && Farbe.IsMatch(s))
                throw Passtnicht(wo, "Farbzeichen im Namen", "color code in a name");
            if (Bild.Matches(s).Count > Bild.Matches(vorher ?? "").Count)
                throw Passtnicht(wo, "Bildzeichen im Text", "picture code in a text");
            var p = Prozent(s, spieltext, vorher);
            if (p != null)
                throw Passtnicht(wo, p, p);
        }

        internal static string Prozent(string s, bool spieltext, string vorher)
        {
            if (s.IndexOf('%') < 0)
                return null;
            string satz = T.X("das Zeichen % geht hier nicht", "the character % does not work here");
            if (!spieltext)
                return Boese.IsMatch(s) ? satz : null;
            List<string> Liste(string x) => Setzt.Matches(x ?? "").Cast<Match>().Where(m => m.Value != "%%").Select(m => m.Value).ToList();
            var neu = Liste(s);
            var alt = Liste(vorher);
            return neu.Count <= alt.Count && neu.SequenceEqual(alt.Take(neu.Count)) ? null : satz;
        }

        sealed class Rein1
        {
            public readonly MemoryStream M = new MemoryStream();

            public void B(int b) => M.WriteByte((byte)b);

            public void Z(long n)
            {
                while (n > 127)
                {
                    B((int)(n & 127) | 128);
                    n >>= 7;
                }
                B((int)n);
            }

            public void S(string s)
            {
                var u = Encoding.UTF8.GetBytes(s);
                M.Write(u, 0, u.Length);
                B(0);
            }

            public void D(long n) => Z(n < 0 ? -2 * n - 1 : 2 * n);

            public int X,
                Y;

            public void Ort(int x, int y)
            {
                D(x - X);
                D(y - Y);
                X = x;
                Y = y;
            }
        }

        sealed class Raus
        {
            readonly byte[] d;
            int p;
            public int X,
                Y;

            public Raus(byte[] b)
            {
                d = b;
            }

            public bool Ende => p == d.Length;

            public int B() => p < d.Length ? d[p++] : throw Kaputt();

            public long Z()
            {
                long n = 0;
                for (int s = 0; s < 35; s += 7)
                {
                    int b = B();
                    n |= (long)(b & 127) << s;
                    if (b < 128)
                        return n;
                }
                throw Kaputt();
            }

            public int I(int hoch)
            {
                long n = Z();
                return n <= hoch ? (int)n : throw Passtnicht(null, "eine Zahl ist zu groß", "a number is too large");
            }

            public string S(int hoch)
            {
                int a = p;
                while (B() != 0)
                    if (p - a > hoch)
                        throw Passtnicht(null, "ein Text ist zu lang", "a text is too long");
                try
                {
                    return new UTF8Encoding(false, true).GetString(d, a, p - a - 1);
                }
                catch (ArgumentException)
                {
                    throw Kaputt();
                }
            }

            public byte[] R(int n)
            {
                if (n > d.Length - p)
                    throw Kaputt();
                var r = d.Skip(p).Take(n).ToArray();
                p += n;
                return r;
            }

            int D()
            {
                long n = Z();
                return (int)((n & 1) == 1 ? -((n + 1) >> 1) : n >> 1);
            }

            public void Ort(string wo)
            {
                X += D();
                Y += D();
                if (X < 6500 || Y < 6500 || X > Kartenrand || Y > Kartenrand)
                    throw Passtnicht(wo, "der Ort liegt nicht auf der Karte", "the place is not on the map");
            }
        }

        const int Kartenrand = (int)(6400 * Ort.Feld);

        static decimal Zahl(string s) =>
            decimal.TryParse(
                (s ?? "").Trim().Replace(',', '.'),
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var d
            )
                ? Math.Round(d, 4)
                : throw Passtnicht(null, "keine Zahl", "not a number");

        static string Zahl(decimal d) => d.ToString("0.####", CultureInfo.InvariantCulture);

        static string G(Zeile z, string f) => z.TryGetValue(f, out var s) ? s ?? "" : "";

        static int Figur(string id)
        {
            var m = Regex.Match(id, @"\Af([0-9a-f]{3})\z");
            return m.Success ? Convert.ToInt32(m.Groups[1].Value, 16) : (int)(Spieldaten.Crc32(Encoding.UTF8.GetBytes(id)) & 4095);
        }

        internal static List<string> Figuren(List<Zeile> l)
        {
            var da = new HashSet<int>();
            return Platzvorlage
                .Kennungen(l)
                .Select(id =>
                {
                    int n = Figur(id);
                    while (!da.Add(n))
                        n = (n + 1) & 4095;
                    return "f" + n.ToString("x3");
                })
                .ToList();
        }

        [ThreadStatic]
        internal static bool Boeswillig;

        sealed class Zusammenhang
        {
            public string Vorlage,
                Liste;
            public Werte W;
            public Spieldaten D;
            public List<Teilstueck> Dabei;
            public int Nr;
            public List<string> Figuren;
            public Zeile Z;
            public string Wo;
        }

        static bool Verweis(Zusammenhang z, string f) =>
            z.Vorlage == "quest" && z.Liste == "schritte" && (f == "wer" || f == "danach" || f.EndsWith("_dann"));

        static void Wert(Rein1 a, Feld f, string s, Zusammenhang c)
        {
            if (c.Vorlage == "quest" && f.Id == "id")
            {
                a.S(s);
                return;
            }
            if (c.Liste == Platzvorlage.Liste && f.Id == "id")
            {
                a.Z(Figur(c.Figuren[c.Nr]));
                return;
            }
            if (Verweis(c, f.Id))
            {
                int w = f.Id == "wer" ? -1 : Array.IndexOf(Wohin, s);
                a.Z(w >= 0 ? w : 4 + Math.Max(0, c.W.Liste(f.Id == "wer" ? "leute" : "schritte").FindIndex(z => G(z, "id") == s)));
                return;
            }
            if (c.Liste == "teile" && f.Id == "klassen")
            {
                a.Z(int.TryParse(s, out int k) ? k & 255 : 0);
                return;
            }
            if (c.Liste == "teile" && f.Id == "boni")
            {
                var b = Eigenstueck.LiesBoni(s);
                a.Z(b.Count);
                foreach (var x in b)
                {
                    a.Z(x.Key.Nr);
                    a.Z(x.Key.Art);
                    a.Z(x.Value);
                }
                return;
            }
            if (c.Liste == Platzvorlage.Liste && f.Id == "weg")
            {
                var w = Platzvorlage.Weg(s);
                a.Z(w.Count);
                foreach (var p in w)
                    a.Ort(p[0], p[1]);
                return;
            }
            switch (f.Art)
            {
                case Feldart.Zahl:
                {
                    var d = Zahl(s);
                    int st =
                        d == Math.Floor(d) ? 0
                        : d * 10 == Math.Floor(d * 10) ? 1
                        : d * 100 == Math.Floor(d * 100) ? 2
                        : 3;
                    a.Z((long)(d * new[] { 1, 10, 100, 10000 }[st]) * 4 + st);
                    break;
                }
                case Feldart.Schalter:
                    a.Z(s == "1" ? 1 : 0);
                    break;
                case Feldart.Auswahl:
                case Feldart.Taste:
                    a.Z(Array.IndexOf(Worte, s));
                    break;
                case Feldart.Kreatur:
                    a.Z(s.Trim() == "" ? 0 : int.Parse(s, CultureInfo.InvariantCulture));
                    break;
                case Feldart.Gegenstand:
                {
                    int n = s.Trim() == "" ? 0 : int.Parse(s, CultureInfo.InvariantCulture);
                    if (n >= Leih)
                    {
                        a.Z((n - Leih) * 2 + 1);
                        break;
                    }
                    if (!Eigenstueck.Eigen(n))
                    {
                        a.Z(n * 2);
                        break;
                    }
                    for (int i = 0; i < c.Dabei.Count; i++)
                    {
                        int t = c.Dabei[i].W.Liste("teile").FindIndex(z => G(z, "nr") == n.ToString());
                        if (t >= 0)
                        {
                            a.Z((i * 8 + t) * 2 + 1);
                            return;
                        }
                    }
                    throw new HinweisFehler(
                        T.X(
                            "Der Gegenstand Nummer "
                                + n
                                + " kommt aus einem anderen Mod und lässt sich nicht mitschicken. Nimm einen anderen, oder verschick deinen Mod als ZIP.",
                            "Item number "
                                + n
                                + " comes from another mod and cannot be sent along. Take another one, or send your mod as a ZIP."
                        )
                    );
                }
                case Feldart.Ort:
                {
                    var o = Ort.Lies(s) ?? throw Passtnicht(f.Name, "kein Ort", "not a place");
                    a.Ort(o.X, o.Y);
                    a.Z(o.Ebene);
                    break;
                }
                case Feldart.Spieltext:
                    if (s.StartsWith("n:"))
                    {
                        a.B(0);
                        a.Z(int.Parse(s.Substring(2), CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        a.B(1);
                        uint k = uint.Parse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                        for (int i = 0; i < 4; i++)
                            a.B((int)(k >> (8 * i)) & 255);
                    }
                    break;
                default:
                    a.S(s);
                    break;
            }
        }

        static string Wert(Raus a, Feld f, Zusammenhang c)
        {
            string wo = c.Wo == null ? f.Name : c.Wo + ", " + f.Name;
            if (c.Vorlage == "quest" && f.Id == "id")
            {
                var s = a.S(8);
                return Regex.IsMatch(s, @"\A[a-z0-9]{1,8}\z") && !Wohin.Contains(s)
                    ? s
                    : throw Passtnicht(null, "unbekannte Kennung", "unknown id");
            }
            if (c.Liste == Platzvorlage.Liste && f.Id == "id")
                return "f" + a.I(4095).ToString("x3");
            if (Verweis(c, f.Id))
            {
                int n = a.I(103);
                return n < 4
                    ? f.Id == "wer"
                        ? throw Kaputt()
                        : Wohin[n]
                    : "#" + (n - 4);
            }
            if (c.Liste == "teile" && f.Id == "nr")
                throw Kaputt();
            if (c.Liste == "teile" && f.Id == "klassen")
                return a.I(255).ToString();
            if (c.Liste == "teile" && f.Id == "boni")
            {
                int n = a.I(8);
                var l = new List<KeyValuePair<Bonus, int>>();
                for (int i = 0; i < n; i++)
                {
                    int nr = a.I(100000),
                        art = a.I(65535),
                        v = a.I(100000);
                    var b = Eigenstueck.Boni.FirstOrDefault(x => x.Nr == nr && x.Art == art) ?? throw Zuneu();
                    if (v < b.Min || v > b.Max || l.Any(x => x.Key == b))
                        throw Passtnicht(b.Name, "von " + b.Min + " bis " + b.Max, b.Min + " to " + b.Max);
                    l.Add(new KeyValuePair<Bonus, int>(b, v));
                }
                return Eigenstueck.SchreibBoni(l);
            }
            if (c.Liste == Platzvorlage.Liste && f.Id == "weg")
            {
                int n = a.I(Platzvorlage.Punkte);
                var l = new List<int[]>();
                for (int i = 0; i < n; i++)
                {
                    a.Ort(wo);
                    l.Add(new[] { a.X, a.Y });
                }
                return Platzvorlage.Weg(l);
            }
            switch (f.Art)
            {
                case Feldart.Zahl:
                {
                    long n = a.Z();
                    decimal d = (n >> 2) / new[] { 1m, 10m, 100m, 10000m }[n & 3];
                    if (d < (decimal)f.Min || d > (decimal)f.Max || f.Ganz && d != Math.Floor(d))
                        throw Passtnicht(wo, "erlaubt ist " + f.Min + " bis " + f.Max, "allowed is " + f.Min + " to " + f.Max);
                    return Zahl(d);
                }
                case Feldart.Schalter:
                    return a.I(1).ToString();
                case Feldart.Auswahl:
                case Feldart.Taste:
                {
                    long n = a.Z();
                    var s = n < Worte.Length ? Worte[n] : throw Zuneu();
                    return f.Auswahl.Any(x => x.Key == s) ? s : throw Passtnicht(wo, "unbekannte Auswahl", "unknown choice");
                }
                case Feldart.Kreatur:
                {
                    int n = a.I(1000000);
                    return n == 0 ? ""
                        : c.D == null || c.D.Kreatur(n) != null ? n.ToString()
                        : throw Passtnicht(wo, "diese Kreatur gibt es nicht", "there is no such creature");
                }
                case Feldart.Gegenstand:
                {
                    int n = a.I(2000000);
                    if ((n & 1) == 1)
                        return c.Vorlage != "gegenstand" && n >> 1 < Dabeimax * 8 ? (Leih + (n >> 1)).ToString() : throw Kaputt();
                    n >>= 1;
                    return n == 0 ? ""
                        : !Eigenstueck.Eigen(n) && (c.D == null || c.D.Gegenstand(n) != null) ? n.ToString()
                        : throw Passtnicht(wo, "diesen Gegenstand gibt es nicht", "there is no such item");
                }
                case Feldart.Ort:
                {
                    a.Ort(wo);
                    int e = a.I(64);
                    if (e == 0 && c.D != null && !c.D.Welt(a.X, a.Y))
                        throw Passtnicht(wo, "der Ort liegt nicht auf der Karte", "the place is not on the map");
                    return a.X + ", " + a.Y + ", " + e;
                }
                case Feldart.Spieltext:
                {
                    string t;
                    if (a.B() == 0)
                        t = "n:" + a.I(10000000);
                    else
                    {
                        uint k = 0;
                        for (int i = 0; i < 4; i++)
                            k |= (uint)a.B() << (8 * i);
                        t = "k:" + k.ToString("x");
                    }
                    return c.D == null || Vorher(c.D, t) != null
                        ? t
                        : throw Passtnicht(wo, "diesen Text gibt es in deinem Spiel nicht", "your game does not have this text");
                }
                default:
                {
                    var s = a.S(4 * f.Laenge + 8);
                    Textpruefen(f, wo, s, false, null);
                    return s;
                }
            }
        }

        static void Zeile1(
            Rein1 a,
            IEnumerable<Feld> felder,
            List<Spalte> l,
            Func<string, string> lies,
            Func<Feld, bool> gilt,
            Zusammenhang c
        )
        {
            for (int i = 0; i < l.Count; i++)
            {
                var f = felder.FirstOrDefault(x => x.Id == l[i].Id);
                if (f == null || !gilt(f))
                    continue;
                if (f.Art == Feldart.Liste)
                {
                    var z = c.W.Liste(f.Id).Take(f.MaxZeilen).ToList();
                    if (z.Count == 0)
                        continue;
                    a.Z(i + 1);
                    a.Z(z.Count);
                    var figuren = f.Id == Platzvorlage.Liste ? Figuren(z) : null;
                    for (int n = 0; n < z.Count; n++)
                    {
                        var r = z[n];
                        Zeile1(
                            a,
                            f.Unterfelder,
                            l[i].Unter,
                            x => G(r, x),
                            u => u.Gilt(r) && (u.BeiWas == null || u.BeiWas.Split(',').Contains(G(r, "was"))),
                            new Zusammenhang
                            {
                                Vorlage = c.Vorlage,
                                Liste = f.Id,
                                W = c.W,
                                D = c.D,
                                Dabei = c.Dabei,
                                Nr = n,
                                Figuren = figuren,
                                Z = r,
                            }
                        );
                    }
                    continue;
                }
                var s = lies(f.Id);
                if (c.Liste == "teile" && f.Id == "nr")
                    continue;
                if (c.Liste == Platzvorlage.Liste && f.Id == "id")
                {
                    a.Z(i + 1);
                    Wert(a, f, s, c);
                    continue;
                }
                bool text = f.Art == Feldart.Text || f.Art == Feldart.Mehrzeilig;
                if (
                    text
                    && !(c.Vorlage == "quest" && (f.Id == "id" || Verweis(c, f.Id)))
                    && f.Id != "boni"
                    && f.Id != "klassen"
                    && f.Id != "weg"
                )
                {
                    var roh = s;
                    s = Rein(s, f.Art == Feldart.Mehrzeilig, f.Art == Feldart.Mehrzeilig, f.Laenge);
                    bool spieltext = c.Vorlage == "text" && f.Id == "neu";
                    var p = Prozent(s, spieltext, spieltext ? Vorher(c.D, G(c.Z, "text")) : null);
                    if (p != null && !Boeswillig)
                        throw new HinweisFehler(
                            "„" + f.Name + "“: " + p + ". " + T.X("Schreib stattdessen „Prozent“.", "Write “percent” instead.")
                        );
                }
                else if (c.Vorlage == "quest" && f.Id == "id" && s == (c.Liste == "leute" ? "p" : "s") + (c.Nr + 1))
                    continue;
                else if (
                    s.Trim() == "" && (f.Art == Feldart.Zahl || f.Art == Feldart.Schalter || f.Art == Feldart.Auswahl)
                    || Verweis(c, f.Id) && f.Id != "wer" && s.Trim() == ""
                )
                    continue;
                var sonst = l[i].Sonst;
                if (
                    f.Art == Feldart.Zahl
                        ? Zahl(s) == Zahl(sonst)
                        : s == sonst || (f.Art == Feldart.Kreatur || f.Art == Feldart.Gegenstand) && s.Trim() == sonst
                )
                    continue;
                a.Z(i + 1);
                Wert(a, f, s, c);
            }
            a.Z(0);
        }

        static string Vorher(Spieldaten d, string t) =>
            d
                ?.Texte.FirstOrDefault(x =>
                    t.StartsWith("n:")
                        ? x.Nummer != null && "n:" + x.Nummer == t
                        : "k:" + x.Schluessel.ToString("x") == t.ToLowerInvariant()
                )
                ?.Text;

        static byte[] Koerper(Teilstueck s, List<Teilstueck> dabei, Spieldaten d)
        {
            var a = new Rein1();
            Zeile1(
                a,
                s.V.AlleFelder(),
                SpaltenVon(s.V.Id),
                x => s.W[x],
                f => Bauer.Sichtbar(f, s.W),
                new Zusammenhang
                {
                    Vorlage = s.V.Id,
                    W = s.W,
                    D = d,
                    Dabei = dabei,
                }
            );
            return a.M.ToArray();
        }

        public static string Abdruck(Teilstueck s, Spieldaten d)
        {
            {
                var w = s.W.Kopie();
                w["modname"] = "";
                if (w.Einzeln.ContainsKey("taste"))
                    w["taste"] = "";
                s = new Teilstueck
                {
                    V = s.V,
                    W = w,
                    Deutsch = s.Deutsch,
                    Dabei = s.Dabei,
                };
            }
            using (var h = SHA256.Create())
                return BitConverter
                    .ToString(
                        h.ComputeHash(Encoding.ASCII.GetBytes(s.V.Id + (s.Deutsch ? "d" : "e")).Concat(Koerper(s, s.Dabei, d)).ToArray()),
                        0,
                        8
                    )
                    .Replace("-", "")
                    .ToLowerInvariant();
        }

        public static string NeueId()
        {
            var b = new byte[6];
            using (var r = RandomNumberGenerator.Create())
                r.GetBytes(b);
            return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();
        }

        public static bool Verschickbar(string vorlage) => Tafel.Any(t => t.Id == vorlage);

        static byte[] Roh(Teilstueck s, Spieldaten d)
        {
            var a = new Rein1();
            a.B(s.Dabei.Count);
            foreach (var x in new[] { s }.Concat(s.Dabei))
            {
                int nr = Array.FindIndex(Tafel, t => t.Id == x.V.Id);
                if (nr < 0)
                    throw new HinweisFehler(
                        T.X("Diese Vorlage lässt sich nur als ZIP verschicken.", "This template can only be sent as a ZIP.")
                    );
                a.Z(nr * 2 + (x.Deutsch ? 1 : 0));
                a.Z(Tafel[nr].Fassung);
                for (int i = 0; i < 12; i += 2)
                    a.B(Convert.ToInt32(x.Id.Substring(i, 2), 16));
                a.S(Boeswillig ? x.Von : Name(x.Von));
                var ideen = Boeswillig ? x.Ideen : x.Ideen.Select(Name).Where(n => n != "").Take(HoechstensNamen).ToList();
                a.Z(ideen.Count);
                foreach (var n in ideen)
                    a.S(n);
                var k = Koerper(x, x == s ? s.Dabei : new List<Teilstueck>(), d);
                a.M.Write(k, 0, k.Length);
            }
            return a.M.ToArray();
        }

        public static string Packen(Teilstueck s, Spieldaten d)
        {
            if (s.Dabei.Count > Dabeimax)
                throw new HinweisFehler(
                    T.X(
                        "So viele eigene Gegenstände passen nicht in einen Code. Verschick den Mod als ZIP.",
                        "That many own items do not fit into one code. Send the mod as a ZIP."
                    )
                );
            var roh = Roh(s, d);
            if (roh.Length > HoechstensRoh)
                throw new HinweisFehler(
                    T.X(
                        "Dieser Mod ist zu groß für einen Code. Verschick ihn als ZIP.",
                        "This mod is too large for a code. Send it as a ZIP."
                    )
                );
            return Huelle(roh, s.Deutsch, roh.Length <= 40000);
        }

        internal static string Huelle(byte[] roh, bool deutsch, bool enger)
        {
            byte[] klein;
            using (var m = new MemoryStream())
            {
                using (var f = new DeflateStream(m, CompressionLevel.Optimal, true))
                    f.Write(roh, 0, roh.Length);
                klein = m.ToArray();
            }
            int art = klein.Length < roh.Length ? 1 : 0;
            if (art == 0)
                klein = roh;
            if (enger)
            {
                var e = new Rein1();
                e.Z(roh.Length);
                var k = Enger.Packe(roh, deutsch);
                e.M.Write(k, 0, k.Length);
                if (e.M.Length < klein.Length)
                {
                    klein = e.M.ToArray();
                    art = deutsch ? 2 : 3;
                }
            }
            var a = new Rein1();
            a.B(art);
            a.M.Write(klein, 0, klein.Length);
            var c = Spieldaten.Crc32(a.M.ToArray());
            for (int i = 24; i >= 0; i -= 8)
                a.B((int)(c >> i) & 255);
            var kopf = new Rein1();
            kopf.Z(a.M.Length);
            return Vorsatz + Convert.ToBase64String(kopf.M.ToArray().Concat(a.M.ToArray()).ToArray()).TrimEnd('=').Replace('/', '-');
        }

        public static bool SiehtSoAus(string t) => t != null && Anfang.IsMatch(t);

        internal static byte[] Oeffnen(string text)
        {
            text = text ?? "";
            HinweisFehler fehler = null;
            if (text.Length > 4 * HoechstensCode)
                throw new HinweisFehler(T.X("Das ist zu viel Text für einen Code.", "This is too much text for a code."));
            foreach (Match m in Anfang.Matches(text).Cast<Match>().Take(8))
            {
                if (m.Groups[1].Value != "1")
                {
                    fehler = Zuneu();
                    continue;
                }
                var b = new StringBuilder();
                long soll = -1;
                for (int i = m.Index + m.Length; i < text.Length && (soll < 0 || b.Length < soll); i++)
                {
                    char ch = text[i];
                    if (ch >= 'A' && ch <= 'Z' || ch >= 'a' && ch <= 'z' || ch >= '0' && ch <= '9' || ch == '+')
                        b.Append(ch);
                    else if (ch == '-' || ch == '\u2013' || ch == '\u2010' || ch == '\u2011')
                        b.Append('/');
                    else if (ch == '\u2014')
                        b.Append("//");
                    else if (
                        char.IsWhiteSpace(ch)
                        || char.IsControl(ch)
                        || "`\"'„“”‚‘’«»>=*|_~".IndexOf(ch) >= 0
                        || CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.Format
                    )
                        continue;
                    else
                        break;
                    if (soll < 0 && b.Length == 4)
                    {
                        var k = Convert.FromBase64String(b.ToString());
                        long n = 0;
                        int j = 0;
                        for (; j < 3; j++)
                        {
                            n |= (long)(k[j] & 127) << (7 * j);
                            if (k[j] < 128)
                                break;
                        }
                        if (j == 3 || n < 6 || n > HoechstensCode)
                            break;
                        soll = ((n + j + 1) * 8 + 5) / 6;
                    }
                }
                if (soll < 0 || b.Length < soll)
                {
                    fehler = fehler ?? Kaputt();
                    continue;
                }
                var s = b.ToString(0, (int)soll);
                byte[] d;
                try
                {
                    d = Convert.FromBase64String(s + new string('=', (4 - s.Length % 4) % 4));
                }
                catch (FormatException)
                {
                    fehler = fehler ?? Kaputt();
                    continue;
                }
                int v = 0;
                while (d[v++] >= 128) { }
                uint c = (uint)d[d.Length - 4] << 24 | (uint)d[d.Length - 3] << 16 | (uint)d[d.Length - 2] << 8 | d[d.Length - 1];
                var r = d.Skip(v).Take(d.Length - 4 - v).ToArray();
                if (Spieldaten.Crc32(r) == c)
                    return r;
                fehler = fehler ?? Kaputt();
            }
            throw fehler
                ?? new HinweisFehler(
                    T.X(
                        "Darin steckt kein Code für einen Mod. Er fängt mit „ANCMOD1-“ an.",
                        "There is no code for a mod in this. It starts with “ANCMOD1-”."
                    )
                );
        }

        static byte[] Entpacken(byte[] r)
        {
            if (r[0] == 0)
                return r.Skip(1).ToArray();
            if (r[0] == 1)
            {
                using (var z = new DeflateStream(new MemoryStream(r, 1, r.Length - 1), CompressionMode.Decompress))
                using (var a = new MemoryStream())
                {
                    var b = new byte[4096];
                    int n;
                    try
                    {
                        while ((n = z.Read(b, 0, b.Length)) > 0)
                        {
                            a.Write(b, 0, n);
                            if (a.Length > HoechstensRoh)
                                throw Passtnicht(null, "zu groß", "too large");
                        }
                    }
                    catch (InvalidDataException)
                    {
                        throw Kaputt();
                    }
                    return a.ToArray();
                }
            }
            if (r[0] > 3)
                throw Zuneu();
            int l = 0,
                p = 1;
            for (int s = 0; ; s += 7)
            {
                if (p >= r.Length || s > 21)
                    throw Kaputt();
                l |= (r[p] & 127) << s;
                if (r[p++] < 128)
                    break;
            }
            if (l > HoechstensRoh)
                throw Passtnicht(null, "zu groß", "too large");
            return Enger.Entpacke(r, p, l, r[0] == 2);
        }

        public static Teilstueck Auspacken(string text, Spieldaten d) => Lesen(Entpacken(Oeffnen(text)), d);

        internal static Teilstueck Lesen(byte[] roh, Spieldaten d)
        {
            var a = new Raus(roh);
            int dabei = a.B();
            if (dabei > Dabeimax)
                throw Zuneu();
            var l = new List<Teilstueck>();
            for (int i = 0; i <= dabei; i++)
            {
                l.Add(Eins(a, d));
                if (i > 0 && l[i].V.Id != "gegenstand")
                    throw Passtnicht(null, "unerwartete Beigabe", "unexpected attachment");
            }
            if (!a.Ende)
                throw Kaputt();
            var s = l[0];
            s.Dabei = l.Skip(1).ToList();
            foreach (var (f, w) in Dinge(s))
                if (
                    int.TryParse(w(null), out int n)
                    && n >= Leih
                    && ((n - Leih) / 8 >= dabei || (n - Leih) % 8 >= s.Dabei[(n - Leih) / 8].W.Liste("teile").Count)
                )
                    throw Passtnicht(f.Name, "der Gegenstand fehlt im Code", "the item is missing in the code");
            foreach (var x in l)
            {
                x.W["autor"] = x.Von;
                var da = d;
                if (d != null && s.Dabei.Count > 0 && x == s)
                    da = Mit(d, s);
                var h = Bauer.Pruefe(x.V, x.W, da);
                if (h.Count > 0)
                    throw new HinweisFehler(
                        T.X(
                            "Dieser Mod passt nicht zu deinem Spiel, darum habe ich nichts eingebaut. (",
                            "This mod does not fit your game, so nothing was installed. ("
                        )
                            + h[0].Text
                            + ")"
                    );
            }
            return s;
        }

        internal static IEnumerable<(Feld, Func<string, string>)> Dinge(Teilstueck s)
        {
            foreach (var f in s.V.AlleFelder())
                if (f.Art == Feldart.Gegenstand)
                    yield return (f, x => x == null ? s.W[f.Id] : s.W[f.Id] = x);
                else if (f.Art == Feldart.Liste)
                    foreach (var u in f.Unterfelder.Where(u => u.Art == Feldart.Gegenstand))
                    foreach (var z in s.W.Liste(f.Id))
                        yield return (u, x => x == null ? G(z, u.Id) : z[u.Id] = x);
        }

        public static Spieldaten Mit(Spieldaten d, Teilstueck s)
        {
            if (d == null)
                return null;
            var l = d.Eigene.Where(e => e.Id < Leih).ToList();
            for (int i = 0; i < s.Dabei.Count; i++)
            {
                int t = 0;
                foreach (var z in s.Dabei[i].W.Liste("teile"))
                    l.Add(
                        Spieldaten.Suchbar(
                            new Eintrag
                            {
                                Id = Leih + 8 * i + t++,
                                Name = Eigenstueck.Name(z, T.Deutsch),
                                Intern = "",
                                HatName = true,
                                Art = T.X("Kommt mit", "Comes along"),
                                Kategorie = -1,
                                Bild = int.TryParse(G(z, "ding"), out int b) ? b : 0,
                                Mod = "",
                            }
                        )
                    );
            }
            d.Eigene = l;
            return d;
        }

        static Teilstueck Eins(Raus a, Spieldaten d)
        {
            int k = a.I(2000),
                nr = k >> 1;
            if (nr >= Tafel.Length)
                throw Zuneu();
            if (a.I(100000) > Tafel[nr].Fassung)
                throw Zuneu();
            var v = Bauer.Vorlage(Tafel[nr].Id);
            var s = new Teilstueck
            {
                V = v,
                Deutsch = (k & 1) == 1,
                W = new Werte(),
                Id = BitConverter.ToString(a.R(6)).Replace("-", "").ToLowerInvariant(),
            };
            string N()
            {
                var n = a.S(130);
                return n == "" || Name(n) == n ? n : throw Passtnicht(null, "unerlaubter Name", "name not allowed");
            }
            s.Von = N();
            int ideen = a.I(HoechstensNamen);
            for (int i = 0; i < ideen; i++)
            {
                var n = N();
                if (n != "")
                    s.Ideen.Add(n);
            }
            var w = s.W;
            foreach (var f in v.AlleFelder())
                if (f.Art == Feldart.Liste)
                    w.Liste(f.Id);
                else
                    w[f.Id] = f.Vorgabe;
            var c = new Zusammenhang
            {
                Vorlage = v.Id,
                W = w,
                D = d,
            };
            Zeile2(a, v.AlleFelder(), SpaltenVon(v.Id), (x, y) => w[x] = y, c);
            if (v.Id == "quest")
                Verweise(w);
            if (v.Id == "text")
                foreach (var z in w.Liste("texte"))
                    Textpruefen(
                        v.Felder[0].Unterfelder.First(u => u.Id == "neu"),
                        T.X("Neuer Text", "New text"),
                        G(z, "neu"),
                        true,
                        Vorher(d, G(z, "text"))
                    );
            if (
                v.Id == Platzvorlage.Id
                && w.Liste(Platzvorlage.Liste).Select(z => G(z, "id")).Distinct().Count() != w.Liste(Platzvorlage.Liste).Count
            )
                throw Passtnicht(null, "doppelte Kennung", "duplicate id");
            return s;
        }

        static void Zeile2(Raus a, IEnumerable<Feld> felder, List<Spalte> l, Action<string, string> setze, Zusammenhang c)
        {
            foreach (var s in l)
                if (s.Unter == null)
                {
                    var f = felder.FirstOrDefault(x => x.Id == s.Id);
                    if (f != null)
                        setze(f.Id, c.Vorlage == "quest" && f.Id == "id" ? (c.Liste == "leute" ? "p" : "s") + (c.Nr + 1) : s.Sonst);
                }
            for (int vor = 0; ; )
            {
                long i = a.Z();
                if (i == 0)
                    return;
                if (i > l.Count)
                    throw Zuneu();
                if (i <= vor)
                    throw Kaputt();
                vor = (int)i;
                var s = l[vor - 1];
                var f = felder.FirstOrDefault(x => x.Id == s.Id) ?? throw Zuneu();
                if (f.Art != Feldart.Liste)
                {
                    setze(f.Id, Wert(a, f, c));
                    continue;
                }
                int n = a.I(1000);
                if (n > f.MaxZeilen)
                    throw Passtnicht(f.Name, "höchstens " + f.MaxZeilen, "at most " + f.MaxZeilen);
                for (int q = 0; q < n; q++)
                {
                    var z = f.Unterfelder.ToDictionary(u => u.Id, u => u.Vorgabe);
                    Zeile2(
                        a,
                        f.Unterfelder,
                        s.Unter,
                        (x, y) => z[x] = y,
                        new Zusammenhang
                        {
                            Vorlage = c.Vorlage,
                            Liste = f.Id,
                            W = c.W,
                            D = c.D,
                            Nr = q,
                            Wo = f.ZeileName + " " + (q + 1),
                        }
                    );
                    c.W.Liste(f.Id).Add(z);
                }
            }
        }

        static void Verweise(Werte w)
        {
            var ids = w.Liste("leute").Concat(w.Liste("schritte")).Select(z => G(z, "id")).ToList();
            if (ids.Distinct().Count() != ids.Count || ids.Contains("titel") || ids.Contains("an"))
                throw Passtnicht(null, "doppelte Kennung", "duplicate id");
            foreach (var z in w.Liste("schritte"))
            foreach (var f in z.Keys.ToList())
                if ((f == "wer" || f == "danach" || f.EndsWith("_dann")) && z[f].StartsWith("#"))
                {
                    var l = w.Liste(f == "wer" ? "leute" : "schritte");
                    int i = int.Parse(z[f].Substring(1));
                    z[f] = i < l.Count ? G(l[i], "id") : throw Passtnicht(null, "ein Schritt führt ins Leere", "a step leads nowhere");
                }
        }
    }
}
