using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Baukasten
{
    using Zeile = Dictionary<string, string>;

    public sealed partial class ModCode
    {
        static string Geruest(string s)
        {
            var b = new StringBuilder();
            int i = 0;
            int Lang(int p)
            {
                if (p >= s.Length || s[p] != '[')
                    return -1;
                int q = p + 1;
                while (q < s.Length && s[q] == '=')
                    q++;
                return q < s.Length && s[q] == '[' ? q - p - 1 : -1;
            }
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '-' && i + 1 < s.Length && s[i + 1] == '-')
                {
                    int l = Lang(i + 2);
                    if (l < 0)
                    {
                        while (i < s.Length && s[i] != '\n' && s[i] != '\r')
                            i++;
                        continue;
                    }
                    int e = s.IndexOf("]" + new string('=', l) + "]", i + 4 + l, StringComparison.Ordinal);
                    if (e < 0)
                        return null;
                    i = e + l + 2;
                    continue;
                }
                if (c == '[' && Lang(i) >= 0)
                {
                    int l = Lang(i),
                        e = s.IndexOf("]" + new string('=', l) + "]", i + 2 + l, StringComparison.Ordinal);
                    if (e < 0)
                        return null;
                    b.Append('S');
                    i = e + l + 2;
                    continue;
                }
                if (c == '\'' || c == '"')
                {
                    i++;
                    for (; ; i++)
                    {
                        if (i >= s.Length || s[i] == '\n' || s[i] == '\r' || s[i] == '\0')
                            return null;
                        if (s[i] == '\\')
                        {
                            i++;
                            if (i >= s.Length || "\\'\"nt".IndexOf(s[i]) < 0)
                                return null;
                            continue;
                        }
                        if (s[i] == c)
                            break;
                    }
                    b.Append('S');
                    i++;
                    continue;
                }
                if (c > 126)
                    return null;
                b.Append(c);
                i++;
            }
            return Regex.Replace(b.ToString(), @"\s+", " ").Trim();
        }

        static string Marken(string s)
        {
            s = Regex.Replace(s, "data-title=\"[^\"]*\"", "T");
            return string.Join(
                    "\n",
                    Regex
                        .Matches(Regex.Replace(s, "<!--.*?-->", "", RegexOptions.Singleline), "<[^<>]*>")
                        .Cast<Match>()
                        .Select(m => m.Value)
                        .Where(x => x != "<br/>")
                )
                + (
                    Regex
                        .Replace(Regex.Replace(s, "<!--.*?-->", "", RegexOptions.Singleline), "<[^<>]*>", "")
                        .IndexOfAny(new[] { '<', '>' }) >= 0
                        ? "offen"
                        : ""
                );
        }

        static string Bau(Fertig f)
        {
            var r = new List<string>();
            foreach (var x in f.Dateien)
            {
                var g =
                    x.Key.EndsWith(".rml") ? Marken(x.Value)
                    : x.Key.EndsWith(".lua") ? Geruest(x.Value)
                    : x.Value;
                if (g == null)
                    return "kaputt: " + x.Key;
                r.Add(x.Key + ": " + g);
            }
            foreach (var x in f.Binaer.OrderBy(x => x.Key, StringComparer.Ordinal))
                r.Add(
                    x.Key
                        + " "
                        + (
                            x.Key.EndsWith("FunkCode.bin") || x.Key.EndsWith("startcode.bin") ? Spieldaten.Crc32(x.Value).ToString()
                            : x.Key.EndsWith("Vectoren.bin") ? x.Value.Length.ToString()
                            : ""
                        )
                );
            return string.Join("\n", r);
        }

        static Werte Harmlos(Vorlage v, Werte w)
        {
            w = w.Kopie();
            bool T1(Feld f, string s) =>
                (f.Art == Feldart.Text || f.Art == Feldart.Mehrzeilig)
                && s.Trim() != ""
                && f.Id != "id"
                && f.Id != "wer"
                && f.Id != "danach"
                && !f.Id.EndsWith("_dann")
                && f.Id != "boni"
                && f.Id != "klassen"
                && f.Id != "nr"
                && f.Id != "weg";
            var namen = new Dictionary<string, string>();
            string Neu(string x)
            {
                x = x.Trim();
                if (!namen.TryGetValue(x, out var n))
                    namen[x] = n = "t" + (namen.Count + 1);
                return n;
            }
            foreach (var f in v.AlleFelder())
                if (f.Art != Feldart.Liste)
                {
                    if (T1(f, w[f.Id]))
                        w[f.Id] = Neu(w[f.Id]);
                }
                else
                    foreach (var z in w.Liste(f.Id))
                    foreach (var u in f.Unterfelder)
                        if (
                            z.TryGetValue(u.Id, out var s)
                            && (u.Id == "danach" && f.Id == "leute" ? s.Trim() != "" : T1(u, s))
                            && !(u.Id == "wert" && z["was"] != "meldung")
                        )
                            z[u.Id] = Neu(s);
            return w;
        }

        string Sauber1(Teilstueck s, Spieldaten d)
        {
            try
            {
                if (s.V.Id == "gegenstand")
                    Nummern(s.W);
                foreach (var x in s.Dabei)
                    Nummern(x.W);
                var da = Teilcode.Mit(d, s);
                var f = Bauer.Erzeuge(s.V, s.W, da, s.Deutsch, "probe");
                var a = Bau(f);
                if (a.StartsWith("kaputt"))
                    return a + "\n" + (f.Dateien.TryGetValue(a.Substring(8), out var t) ? t : "");
                var h = Harmlos(s.V, s.W);
                if (Bauer.Pruefe(s.V, h, da).Count > 0)
                    return "";
                var b = Bau(Bauer.Erzeuge(s.V, h, da, s.Deutsch, "probe"));
                if (a != b)
                    return "Geruest anders: " + Anders(a, b);
                foreach (var x in f.Dateien.Keys.Concat(f.Binaer.Keys))
                    if (!Bauer.Drin(x) || !Regex.IsMatch(x, @"\A[A-Za-z0-9_.\\-]+\z"))
                        return "Dateiname " + x;
                if (
                    f.Dateien.TryGetValue("mod.lua", out var m)
                    && Regex.Matches(m, @"^    \w+ = ", RegexOptions.Multiline).Count
                        != Regex
                            .Matches(
                                Bauer.Erzeuge(s.V, h, da, s.Deutsch, "probe").Dateien["mod.lua"],
                                @"^    \w+ = ",
                                RegexOptions.Multiline
                            )
                            .Count
                )
                    return "mod.lua hat andere Felder";
                return "";
            }
            catch (Exception e)
            {
                return e.GetType().Name + " " + e.Message + e.StackTrace;
            }
        }

        static readonly string[] Ausbrecher =
        {
            "'",
            "\\'",
            "\\\\'",
            "\\",
            "x\\",
            "'..os.execute('calc')..'",
            "']] os.exit() --[[",
            "]]",
            "[[",
            "[==[",
            "--[[",
            "--",
            "--@en",
            "--@de",
            "--@wenn ding",
            "--@sonst",
            "--@ende",
            "--@teil gib",
            "{{nummer}}",
            "{{name}}",
            "{{kopf}}",
            "}}",
            "{{",
            "\"",
            "\" onclick=\"x\" y=\"",
            "</title><script>alert(1)</script>",
            "<rml>",
            "-->",
            "<!--",
            "&lt;b&gt;",
            "<br/>",
            "]]>",
            "\\65",
            "\\x41",
            "\\u{41}",
            "\\z",
            "\\0",
            "$(x)",
            "%x{y}",
            "`x`",
            "patch:x.lua",
            "= patch:..\\..\\x",
            "..\\..\\x",
            "C:\\x",
            "CON",
            "x.lua",
            "return {",
            "end",
            "{",
            "}",
            "nil",
            "NaN",
            "1e308",
            "-1",
            "+5",
            "0x10",
            " 5",
            "٣",
            "€",
            "ß'",
            "Привет'",
            "مرحبا'",
            "a'\u00A0'b",
            "data-tu=\"start\"",
            "<img src=x onerror=alert(1)>",
            "<n>'",
            "a\u0085'b",
            "a\u2028'b",
        };

        void Texte(Spieldaten d)
        {
            foreach (var v0 in Vorlagen.Alle().Where(x => x.Id != "leer"))
            foreach (var roh in Ausbrecher)
            foreach (bool viel in new[] { false, true })
            {
                var v = Bauer.Vorlage(v0.Id);
                string P(Feld f)
                {
                    var s = roh;
                    if (viel)
                        while (s.Length + roh.Length + 1 <= f.Laenge)
                            s += (f.Art == Feldart.Mehrzeilig ? "\n" : " ") + roh;
                    return s.Length > f.Laenge ? s.Substring(0, f.Laenge) : s;
                }
                var w = Gueltig(v, d);
                foreach (var f in v.AlleFelder())
                    if (f.Art == Feldart.Text || f.Art == Feldart.Mehrzeilig)
                    {
                        if (f.Id != "autor")
                            w[f.Id] = P(f);
                    }
                    else if (f.Art == Feldart.Liste)
                        foreach (var z in w.Liste(f.Id))
                        foreach (var u in f.Unterfelder)
                            if (
                                (u.Art == Feldart.Text || u.Art == Feldart.Mehrzeilig)
                                && !new[] { "id", "wer", "nr", "klassen", "boni", "weg" }.Contains(u.Id)
                                && !(f.Id == "schritte" && (u.Id == "danach" || u.Id.EndsWith("_dann")))
                                && !(v.Id == "gespraech" && u.Id == "frage" && viel)
                                && !(u.Id == "wert" && z["was"] != "meldung" && viel)
                            )
                                z[u.Id] =
                                    v.Id == "quest" && Regex.IsMatch(u.Id, "^a[123]") && !u.Id.Contains("sagt")
                                        ? (roh.Length > 12 ? roh.Substring(0, 12) : roh)
                                        : P(u);
                Schlag(
                    "Text " + v.Id + " " + roh.Replace("\n", "\\n") + (viel ? " (voll)" : ""),
                    v,
                    w,
                    s =>
                    {
                        s.Von = viel ? roh : "";
                    },
                    d
                );
            }
        }

        readonly Dictionary<string, Werte> gueltig = new Dictionary<string, Werte>();

        Werte Gueltig(Vorlage v, Spieldaten d)
        {
            lock (gueltig)
            {
                if (!gueltig.TryGetValue(v.Id, out var w))
                {
                    do
                    {
                        w = Irgendwas(v);
                        if (v.Id == "gegenstand")
                            Nummern(w);
                    } while (
                        Bauer.Pruefe(v, w, d).Count > 0
                        || v.AlleFelder()
                            .Any(f => f.Art == Feldart.Liste && w.Liste(f.Id).Count == 0 && !(f.Id == "gegner" && v.Id == "beute"))
                        || v.Id == "quest" && w.Liste("schritte").Select(s => s["art"]).Distinct().Count() < 3
                        || v.Id == "fenster" && !w.Liste("knoepfe").Any(k => k["was"] == "meldung")
                        || v.Id == "text" && w.Liste("texte").Any(t => t["neu"].Contains("%"))
                    );
                    gueltig[v.Id] = w;
                }
                return w.Kopie();
            }
        }

        int sauber,
            abgesagt;
        readonly SortedDictionary<string, int> absagen = new SortedDictionary<string, int>(StringComparer.Ordinal);

        void Schlag(string was, Vorlage v, Werte w, Action<Teilstueck> sonst, Spieldaten d)
        {
            var s = new Teilstueck
            {
                V = v,
                W = w,
                Id = Teilcode.NeueId(),
            };
            sonst?.Invoke(s);
            string code;
            Teilcode.Boeswillig = true;
            try
            {
                code = Teilcode.Packen(s, d);
            }
            catch (HinweisFehler)
            {
                Zaehl(ref abgesagt);
                return;
            }
            catch (Exception e)
            {
                Fehl(was + ", packen", e.GetType().Name + " " + e.Message);
                return;
            }
            finally
            {
                Teilcode.Boeswillig = false;
            }
            Lies1(was, () => Teilcode.Auspacken(code, d), d);
        }

        void Zaehl(ref int n) => Interlocked.Increment(ref n);

        void Fehl(string was, string g)
        {
            lock (absagen)
                Ist(was, false, g.Length > 420 ? g.Substring(0, 420) : g);
        }

        bool Lies1(string was, Func<Teilstueck> lies, Spieldaten d)
        {
            var uhr = Stopwatch.StartNew();
            Teilstueck s;
            try
            {
                s = lies();
            }
            catch (HinweisFehler e)
            {
                if (uhr.ElapsedMilliseconds > 3000)
                    Fehl(was, "Absage dauert " + uhr.ElapsedMilliseconds + " ms");
                if (!Verstaendlich(e.Message))
                    Fehl(was + ", Absage", e.Message);
                lock (absagen)
                {
                    var k = Regex.Replace(e.Message, @"\d+", "9");
                    absagen[k] = absagen.TryGetValue(k, out int n) ? n + 1 : 1;
                }
                Zaehl(ref abgesagt);
                return false;
            }
            catch (Exception e)
            {
                Fehl(was, e.GetType().Name + " " + e.Message + e.StackTrace);
                return false;
            }
            Teilcode.Mit(d, s);
            var schlimm = Schlimm(s, d);
            if (schlimm == "")
                schlimm = Sauber1(s, d);
            if (schlimm != "")
            {
                Fehl(was, schlimm);
                return true;
            }
            if (uhr.ElapsedMilliseconds > 5000)
                Fehl(was, "dauert " + uhr.ElapsedMilliseconds + " ms");
            lock (absagen)
            {
                gut++;
            }
            Zaehl(ref sauber);
            return true;
        }

        static bool Verstaendlich(string t) =>
            t.Length > 15
            && t.Length < 400
            && char.IsUpper(t[0])
            && (t.EndsWith(".") || t.EndsWith(")") || t.EndsWith("!"))
            && !Regex.IsMatch(t, @"Exception|System\.|Parameter|Index|null\b|Array|Base-?64|CRC|Byte|0x|\bat \w+\.|Objekt|Instanz|\{|\}");

        sealed class Hand
        {
            public readonly List<byte> L = new List<byte>();

            public Hand B(params int[] b)
            {
                foreach (int x in b)
                    L.Add((byte)x);
                return this;
            }

            public Hand Z(long n)
            {
                while (n > 127)
                {
                    L.Add((byte)(n & 127 | 128));
                    n >>= 7;
                }
                L.Add((byte)n);
                return this;
            }

            public Hand S(string s)
            {
                L.AddRange(Encoding.UTF8.GetBytes(s));
                L.Add(0);
                return this;
            }

            public Hand Kopf(int vorlage, int fassung = 1, string von = "", params string[] ideen)
            {
                Z(vorlage * 2 + 1).Z(fassung).B(1, 2, 3, 4, 5, 6).S(von).Z(ideen.Length);
                foreach (var i in ideen)
                    S(i);
                return this;
            }

            public byte[] R => L.ToArray();
        }

        void Einzeln(Spieldaten d)
        {
            void Muss(string was, string vorlage, Action<Werte> tu, Action<Teilstueck> sonst = null)
            {
                var v = Bauer.Vorlage(vorlage);
                var w = Gueltig(v, d);
                int vorher = sauber;
                tu(w);
                Schlag(was, v, w, sonst, d);
                if (sauber != vorher)
                    Fehl(was, "wurde angenommen");
            }
            void Darf(string was, string vorlage, Action<Werte> tu, Action<Teilstueck> sonst = null)
            {
                var v = Bauer.Vorlage(vorlage);
                var w = Gueltig(v, d);
                int vorher = sauber;
                tu(w);
                Schlag(was, v, w, sonst, d);
                if (sauber == vorher)
                    Fehl(was, "wurde abgelehnt");
            }
            void Roh(string was, byte[] r, bool enger = false)
            {
                int vorher = sauber;
                Lies1(was, () => Teilcode.Auspacken(Teilcode.Huelle(r, true, enger), d), d);
                if (sauber != vorher)
                    Fehl(was, "wurde angenommen");
            }
            var A = Bauer.Vorlage("haendler");
            void Zahlen(string vorlage, string feld, params string[] werte)
            {
                foreach (var x in werte)
                    Muss("Zahl " + vorlage + "." + feld + " = " + x, vorlage, w => w[feld] = x);
            }
            Zahlen("boss", "stufe", "0", "251", "999999", "1.5");
            Zahlen("boss", "leben", "0", "0.5", "101");
            Zahlen("boss", "schaden", "0.4", "21");
            Zahlen("boss", "groesse", "0", "3.1", "100");
            Zahlen("boss", "gefolge", "7", "6.5", "200");
            Zahlen("boss", "gold", "1000001");
            Zahlen("boss", "wiederkehr", "1441");
            Zahlen("quest", "erfahrung", "100000001");
            foreach (var x in new[] { "0", "100.5", "1000" })
                Muss("Zahl beute.chance = " + x, "beute", w =>
                {
                    w["ding"] = "5145";
                    w["chance"] = x;
                });
            Zahlen("beute", "menge", "10.5");
            Zahlen("reisepunkt", "preis", "100001", "0.5");

            byte[] Boss(Action<Hand> feld, int nr)
            {
                var h = new Hand().B(0).Kopf(2);
                h.Z(2).S("X");
                if (nr > 4)
                    h.Z(4).Z(2 * (163749 - 0)).Z(2 * 152336).Z(0);
                h.Z(nr);
                feld(h);
                return h.B(0).R;
            }
            foreach (
                var (n, b) in new[]
                {
                    ("groesste Zahl", 0x7FFFFFFFFL),
                    ("riesig mit vier Stellen", 0x7FFFFFFFFL & ~3L | 3),
                    ("vier Milliarden", 0xFFFFFFFFL << 2),
                }
            )
            {
                Roh("Stufe: " + n, Boss(h => h.Z(b), 5));
                Roh("Gold: " + n, Boss(h => h.Z(b), 12));
                Roh("Leben: " + n, Boss(h => h.Z(b), 6));
            }
            Roh("Zahl ohne Ende", Boss(h => h.B(255, 255, 255, 255, 255, 255, 255, 255, 255, 255), 5));
            Roh("Feldnummer 0 mittendrin und Rest dahinter", new Hand().B(0).Kopf(2).Z(2).S("X").B(0, 1, 2, 3).R);
            Roh("Felder rueckwaerts", new Hand().B(0).Kopf(2).Z(4).Z(327498).Z(304672).Z(0).Z(2).S("X").B(0).R);
            Roh("Feld doppelt", new Hand().B(0).Kopf(2).Z(2).S("X").Z(2).S("Y").B(0).R);
            Roh("Vorlage 999", new Hand().B(0).Kopf(999).B(0).R);
            Roh("Fassung 99999", new Hand().B(0).Kopf(2, 99999).B(0).R);
            Roh("Fassung 0 ohne Inhalt", new Hand().B(0).Kopf(2, 0).B(0).R);
            Roh("255 Beigaben", new Hand().B(255).Kopf(2).B(0).R);
            Roh(
                "Beigabe ist ein Boss",
                new Hand()
                    .B(1)
                    .Kopf(2)
                    .Z(2)
                    .S("X")
                    .Z(4)
                    .Z(327498)
                    .Z(304672)
                    .Z(0)
                    .B(0)
                    .Kopf(2)
                    .Z(2)
                    .S("X")
                    .Z(4)
                    .Z(327498)
                    .Z(304672)
                    .Z(0)
                    .B(0)
                    .R
            );
            Roh("Verweis auf fehlende Beigabe", new Hand().B(0).Kopf(2).Z(2).S("X").Z(4).Z(327498).Z(304672).Z(0).Z(13).Z(1).B(0).R);
            Roh("Leer", new byte[0]);
            Roh("Nur eine Null", new byte[1]);
            Roh("Text ohne Ende", new Hand().B(0).Kopf(2).Z(2).B(65, 65, 65).R);
            Roh("Kaputtes UTF-8", new Hand().B(0).Kopf(2).Z(2).B(0xC0, 0xAF, 0xFF, 0).B(0).R);
            Roh("Halbes Zeichen (CESU)", new Hand().B(0).Kopf(2).Z(2).B(0xED, 0xA0, 0x80, 0).B(0).R);
            Roh(
                "Zehntausend Waren",
                (
                    (Func<byte[]>)(
                        () =>
                        {
                            var h = new Hand().B(0).Kopf(0).Z(2).S("X").Z(6).Z(10000);
                            for (int i = 0; i < 10000; i++)
                                h.B(0);
                            return h.B(0).R;
                        }
                    )
                )()
            );
            Roh(
                "Tausend Schritte",
                (
                    (Func<byte[]>)(
                        () =>
                        {
                            var h = new Hand().B(0).Kopf(3).Z(2).S("X").Z(10).Z(1000);
                            for (int i = 0; i < 1000; i++)
                                h.B(0);
                            return h.B(0).R;
                        }
                    )
                )()
            );

            var uhr = Stopwatch.StartNew();
            Lies1(
                "Enger, groesste erlaubte Laenge",
                () =>
                    Teilcode.Auspacken(
                        Packart(
                            new byte[] { 0x80, 0x80, 0x10 }
                                .Concat(Enumerable.Range(0, 100000).Select(i => (byte)(i * 7919 >> 5)))
                                .ToArray(),
                            2
                        ),
                        d
                    ),
                d
            );
            aus.WriteLine("Laengste Rechnung: " + uhr.ElapsedMilliseconds + " ms");
            if (uhr.ElapsedMilliseconds > 3000)
                Fehl("Enger, groesste erlaubte Laenge", uhr.ElapsedMilliseconds + " ms");
            foreach (
                var (n, t) in new[]
                {
                    ("Viele Anfaenge", string.Concat(Enumerable.Repeat("ANCMOD1-gICA", 50000))),
                    ("Nur Sterne", new string('*', 600000)),
                    ("Leerzeichen im Anfang", string.Concat(Enumerable.Repeat("A    N    C    ", 40000))),
                    ("Lauter ANC", string.Concat(Enumerable.Repeat("ANC", 200000))),
                }
            )
            {
                uhr.Restart();
                Lies1(n, () => Teilcode.Auspacken(t, d), d);
                if (uhr.ElapsedMilliseconds > 1500)
                    Fehl(n, uhr.ElapsedMilliseconds + " ms");
            }

            foreach (var o in new[] { "6600, 6600, 0", "20000, 330000, 0", "343462, 100000, 0", "0, 0, 0", "163749, 152336, 65" })
            {
                Muss("Ort " + o, "boss", w => w["ort"] = o);
                Muss("Reiseziel " + o, "reisepunkt", w => w.Liste("orte")[0]["ort"] = o);
            }

            Muss("Kreatur 0", "boss", w => w["kreatur"] = "");
            Muss("Kreatur 999999", "boss", w => w["kreatur"] = "999999");
            Muss("Gegenstand als Kreatur", "boss", w => w["kreatur"] = "5145");
            Muss("Kreatur als Gegenstand", "gespraech", w => w["ding"] = "38");
            Muss("Gegenstand 999999", "haendler", w =>
            {
                w["art"] = "haendler";
                w.Liste("ware")[0]["ding"] = "899999";
            });
            Muss("Text im Spiel, den es nicht gibt (Nummer)", "text", w =>
            {
                w.Liste("texte")[0]["text"] = "n:9999999";
                w.Liste("texte")[0]["neu"] = "X";
            });
            Muss("Text im Spiel, den es nicht gibt (Schluessel)", "text", w =>
            {
                w.Liste("texte")[0]["text"] = "k:1";
                w.Liste("texte")[0]["neu"] = "X";
            });
            Muss("Bildkennung im Spieltext", "text", w =>
            {
                w.Liste("texte")[0]["text"] = "n:568";
                w.Liste("texte")[0]["neu"] = "\\gFFFFFFFF99999999";
            });
            Muss("Knopf mit 1e308 Gold", "fenster", w =>
            {
                var k = w.Liste("knoepfe")[0];
                k["was"] = "gold";
                k["wert"] = "1e308";
            });
            foreach (var x in new[] { "NaN", "-5", "0", "1000001", "0x10", "٣", "1,5", "99999999999999999999" })
                Muss("Knopf mit Gold " + x, "fenster", w =>
                {
                    var k = w.Liste("knoepfe")[0];
                    k["was"] = "gold";
                    k["wert"] = x;
                });

            foreach (
                var (n, x) in new[]
                {
                    ("Nullbreite", "\u200B"),
                    ("Wortverbinder", "\u2060"),
                    ("Schreibrichtung", "\u202E"),
                    ("Isolat", "\u2067"),
                    ("Unsichtbarer Trenner", "\u00AD"),
                    ("Hangul-Fueller", "\u3164"),
                    ("Halbbreiter Fueller", "\uFFA0"),
                    ("Hangul-Anfang", "\u115F"),
                    ("Leere Blindenschrift", "\u2800"),
                    ("Unsichtbare Marke", "\uDB40\uDC41"),
                    ("Private Zeichen", "\uE000"),
                    ("Private Zeichen oben", "\uDB80\uDC00"),
                    ("Halbes Zeichen", "\uD83D"),
                    ("Kein Zeichen", "\uFFFF"),
                    ("Khmer unsichtbar", "\u17B4"),
                    ("Verbinder ohne Bild", "\u034F"),
                    ("Zeilentrenner", "\u2028"),
                }
            )
            {
                Muss(n + " im Namen", "boss", w => w["name"] = "A" + x + "B");
                Muss(n + " allein", "boss", w => w["name"] = x);
                Muss(n + " beim Autor", "boss", w => { }, s => s.Von = "An" + x + "ton");
            }
            Muss("Turm aus Akzenten", "boss", w => w["name"] = "Z" + string.Concat(Enumerable.Repeat("\u0301\u0302\u0303\u0304", 8)));
            foreach (
                var (n, x) in new[]
                {
                    ("kyrillisch", "Медведь Иван"),
                    ("arabisch", "الذئب الكبير"),
                    ("chinesisch", "狼的故事"),
                    ("griechisch", "Λύκος"),
                    ("Umlaute einzeln", "Ba\u0308r"),
                    ("hindi", "भेड़िया"),
                    ("Bildzeichen", "Wolf 🐺"),
                }
            )
                Darf(
                    "Schrift " + n,
                    "boss",
                    w =>
                    {
                        w["name"] = x;
                        w["ruf"] = x;
                    },
                    s => s.Von = x.Length < 12 ? x : ""
                );
            foreach (
                var x in new[]
                {
                    "Ancaria-Werkstatt",
                    "ANCARIA WERKSTATT",
                    "Ancaria_Werkstatt!",
                    "Ancaria-Werkstatt Team",
                    "Die Ancaria-Werkstatt",
                    "\u0410ncaria-Werkstatt",
                    "Anc\u0430ria-Werkst\u0430tt",
                    "Ancaria\u2010Werkstatt",
                    "Sacred Gear",
                    "Sacred G\u0435ar",
                    "Sacred Gear Team",
                    "kirides",
                    "Kirides",
                    "kir\u0456des",
                    "k1rides",
                    "Ａncaria-Werkstatt",
                    "Áncaria-Werkstatt",
                }
            )
            {
                Muss("Autor " + x, "boss", w => { }, s => s.Von = x);
                Muss("Idee von " + x, "boss", w => { }, s => s.Ideen.Add(x));
            }
            foreach (var x in new[] { "Anton", "Anton Ä.", "Kira", "Gearhead", "Ancarianer", "Sacred-Fan", "Zerisius" })
                Darf("Autor " + x, "boss", w => { }, s => s.Von = x);
            Muss("Autor mit Zeilenumbruch", "boss", w => { }, s => s.Von = "A\nB");
            Muss("Autor mit 31 Zeichen", "boss", w => { }, s => s.Von = new string('a', 31));

            void Quest(string was, Action<Werte> tu) => Muss(was, "quest", w =>
                {
                    tu(w);
                });
            Quest("Person heisst wie ein Schritt", w =>
            {
                var alt = w.Liste("leute")[0]["id"];
                w.Liste("leute")[0]["id"] = w.Liste("schritte")[0]["id"];
                foreach (var s in w.Liste("schritte"))
                    if (s["wer"] == alt)
                        s["wer"] = w.Liste("schritte")[0]["id"];
            });
            foreach (var x in new[] { "titel", "an", "../x", "a.b", "A", "s1\n", "weiter", "sieg", "'" })
                Quest("Schritt mit der Kennung " + x.Replace("\n", "\\n"), w =>
                {
                    var alt = w.Liste("schritte")[0]["id"];
                    w.Liste("schritte")[0]["id"] = x;
                    foreach (var s in w.Liste("schritte"))
                    foreach (var f in s.Keys.ToList())
                        if ((f == "danach" || f.EndsWith("_dann")) && s[f] == alt)
                            s[f] = x;
                });
            Zeile Geh(string id, string danach)
            {
                var z = Bauer.NeueZeile(Bauer.Vorlage("quest").Felder.First(f => f.Id == "schritte"));
                z["id"] = id;
                z["art"] = "gehen";
                z["ort"] = "163749, 152336, 0";
                z["danach"] = danach;
                return z;
            }
            Quest("Endlosschleife: Geh-Schritt zu sich selbst", w =>
            {
                w.Listen["schritte"] = new List<Zeile> { Geh("s1", "s1") };
            });
            Quest("Endlosschleife ueber drei Geh-Schritte", w =>
            {
                w.Listen["schritte"] = new List<Zeile> { Geh("s1", "weiter"), Geh("s2", "weiter"), Geh("s3", "s1") };
            });
            Darf("Drei Geh-Schritte mit Ende", "quest", w =>
            {
                w.Listen["schritte"] = new List<Zeile> { Geh("s1", "weiter"), Geh("s2", "weiter"), Geh("s3", "weiter") };
            });
        }

        void Menge(int zahl, string spiel)
        {
            var codes = Beispiel
                .Alle()
                .Select(b =>
                {
                    if (b.Vorlage == "gegenstand")
                        Nummern(b.Werte);
                    return Teilcode.Packen(
                        new Teilstueck
                        {
                            V = Bauer.Vorlage(b.Vorlage),
                            W = b.Werte,
                            Id = Teilcode.NeueId(),
                            Von = "Anton",
                        },
                        d
                    );
                })
                .Concat(
                    Vorlagen
                        .Alle()
                        .Where(v => v.Id != "leer")
                        .Select(v =>
                            Teilcode.Packen(
                                new Teilstueck
                                {
                                    V = Bauer.Vorlage(v.Id),
                                    W = Gueltig(v, d),
                                    Id = Teilcode.NeueId(),
                                },
                                d
                            )
                        )
                )
                .Concat(Alt)
                .ToArray();
            var rohe = codes.Select(RohVon).ToArray();
            var huellen = codes.Select(Teilcode.Oeffnen).ToArray();
            int n = -1;
            var arten = new int[6];
            var uhr = Stopwatch.StartNew();
            var faeden = Enumerable
                .Range(0, Math.Max(2, Math.Min(8, Environment.ProcessorCount - 2)))
                .Select(k => new Thread(() =>
                {
                    var daten = Spieldaten.Laden(spiel);
                    for (int i; (i = Interlocked.Increment(ref n)) < zahl; )
                    {
                        var z = new Random(i * 7919 + 26);
                        int art = z.Next(6),
                            c = z.Next(codes.Length);
                        Interlocked.Increment(ref arten[art]);
                        string was = "Zufall " + i + " Art " + art;
                        Func<Teilstueck> tu;
                        byte[] Dreh(byte[] r)
                        {
                            var l = r.ToList();
                            for (int m = 1 + z.Next(5); m > 0 && l.Count > 1; m--)
                            {
                                int p = z.Next(l.Count);
                                switch (z.Next(6))
                                {
                                    case 0:
                                        l.RemoveAt(p);
                                        break;
                                    case 1:
                                        l.Insert(p, (byte)z.Next(256));
                                        break;
                                    case 2:
                                    {
                                        int q = z.Next(l.Count - p) + 1;
                                        l.InsertRange(z.Next(l.Count), l.GetRange(p, Math.Min(q, 40)));
                                        break;
                                    }
                                    case 3:
                                        l.RemoveRange(p, Math.Min(z.Next(20), l.Count - p));
                                        break;
                                    default:
                                        l[p] = (byte)z.Next(256);
                                        break;
                                }
                            }
                            return l.ToArray();
                        }
                        switch (art)
                        {
                            case 0:
                            {
                                var s = new StringBuilder(codes[c]);
                                for (int m = 1 + z.Next(3); m > 0; m--)
                                {
                                    int p = z.Next(s.Length);
                                    if (z.Next(3) == 0)
                                        s.Remove(p, 1);
                                    else if (z.Next(2) == 0)
                                        s.Insert(p, (char)z.Next(32, 1200));
                                    else
                                        s[p] = (char)z.Next(32, 127);
                                }
                                var t = s.ToString();
                                tu = () => Teilcode.Auspacken(t, daten);
                                break;
                            }
                            case 1:
                            {
                                var t = codes[c].Substring(0, z.Next(codes[c].Length));
                                tu = () => Teilcode.Auspacken(t, daten);
                                break;
                            }
                            case 2:
                            {
                                var r = Dreh(rohe[c]);
                                tu = () => Teilcode.Auspacken(Teilcode.Huelle(r, true, false), daten);
                                break;
                            }
                            case 3:
                            {
                                var h = Dreh(huellen[c]);
                                if (h.Length == 0)
                                    h = new byte[1];
                                tu = () => Teilcode.Auspacken(Packart(h.Skip(1).ToArray(), h[0]), daten);
                                break;
                            }
                            case 4:
                            {
                                var r = new byte[z.Next(400)];
                                z.NextBytes(r);
                                if (r.Length > 12 && z.Next(4) > 0)
                                {
                                    r[0] = (byte)z.Next(3);
                                    r[1] = (byte)z.Next(22);
                                    r[2] = 1;
                                }
                                tu = () => Teilcode.Auspacken(Teilcode.Huelle(r, true, false), daten);
                                break;
                            }
                            default:
                            {
                                var r = new byte[z.Next(60)];
                                z.NextBytes(r);
                                byte p = (byte)z.Next(5);
                                tu = () => Teilcode.Auspacken(Packart(r, p), daten);
                                break;
                            }
                        }
                        try
                        {
                            Lies1(was, tu, daten);
                        }
                        catch (Exception e)
                        {
                            Fehl(was, "Pruefung selbst: " + e.GetType().Name + " " + e.Message + e.StackTrace);
                        }
                    }
                })
                {
                    IsBackground = true,
                })
                .ToList();
            foreach (var f in faeden)
                f.Start();
            foreach (var f in faeden)
                f.Join();
            aus.WriteLine(
                "Zufaellig veraendert: "
                    + zahl
                    + " Codes in "
                    + uhr.Elapsed.TotalSeconds.ToString("0")
                    + " s, je Art "
                    + string.Join(", ", arten)
            );
        }

        int Angreifen(string spiel, int zahl)
        {
            T.Deutsch = true;
            Texte(d);
            aus.WriteLine("Texte, die ausbrechen wollen: " + sauber + " sauber gebaut, " + abgesagt + " abgelehnt");
            int a = sauber,
                b = abgesagt;
            Einzeln(d);
            aus.WriteLine("Gezielte Angriffe: " + (sauber - a) + " harmlos angenommen, " + (abgesagt - b) + " abgelehnt");
            a = sauber;
            b = abgesagt;
            Teilcode.Mit(d, new Teilstueck());
            Menge(zahl, spiel);
            aus.WriteLine("Davon " + (sauber - a) + " saubere Mods, " + (abgesagt - b) + " abgelehnt");
            aus.WriteLine("Absagen, die dabei herauskamen:");
            foreach (var x in absagen.OrderByDescending(x => x.Value))
                aus.WriteLine("  " + x.Value.ToString().PadLeft(6) + "  " + x.Key);
            aus.WriteLine("Ergebnis: " + (sauber + abgesagt) + " Versuche, " + schlecht + " FAIL");
            return schlecht == 0 ? 0 : 1;
        }
    }
}
