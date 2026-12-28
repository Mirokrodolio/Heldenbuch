using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Baukasten
{
    using Zeile = Dictionary<string, string>;

    public sealed partial class ModCode : IBefehl
    {
        public string Name => "mod-code";
        public string Hilfe =>
            T.X(
                "mod-code MODORDNER  zeigt den Code zum Verschicken; mod-code pruefen --spiel ORDNER [--zufall N] [--projekte LISTE]; mod-code angreifen --spiel ORDNER [--zahl 25000]",
                "mod-code MOD-FOLDER  prints the code to share; mod-code pruefen --spiel FOLDER [--zufall N] [--projekte LIST]; mod-code angreifen --spiel FOLDER [--zahl 25000]"
            );
        int gut,
            schlecht;
        TextWriter aus;
        Spieldaten d;
        readonly Random z = new Random(26122026);

        void Ist(string was, bool ok, string sonst = "")
        {
            if (ok)
            {
                gut++;
                return;
            }
            schlecht++;
            if (schlecht < 60)
                aus.WriteLine("FAIL " + was + (sonst == "" ? "" : ": " + (sonst.Length > 500 ? sonst.Substring(0, 500) : sonst)));
        }

        static readonly string[] Alt =
        {
            "ANCMOD1-mQcCvxP-9VkF8MMc-+nGEalI-43GF3g5d+YyZ-jMHxhNOVYvkeFGKS8oRubbbBUsm+-iKezqGSU3j132MaeJD4p+XMCZJgiFY0RcAaMcDJJB3Zjbe4MtSoolj0fXn3k3aBSwvIgMQu+xb9WkjO2dEatgtjun4vlNZfITpyyux7J3ES1IPnCMu+dUTucOBvlDe+4NEo1-PLQBVvxzdyoCZDBQc6i+-Afuoe9kWFyCJQIVz2A2wJR1n++o0xJf3OeIka-66mwivDJaDzln5+7n-dJYOgeo3jdhqp-ZXP6O4848-GPg2lHqhu11yKkuZGpiKJ-o3iU2AxfFHurg-YGd2MYl6koZSMg9WmNXmSOAl8hG81RAkvWCq7dUJKFKEqtjgCteXWyaDZYPtQC1-XWt8685A5kjvtbv1l9aXQOxKtitPcNQrO4RzTM8Ggt6M1UEE2CY3L-vwfDolYyil99fm6NwlBORc8q9IL47tqIgX8otj9NnrHLuazlKy31mYfxtuScKVSnpI9SfSHcSZMZZjbMvOsgmObogzrvkzKKVWF96E3lYu8Ul7SH-VRFPEpAbYJKEJ9oFkliJXf2ws7srM4l5z03jMorCQefgKR-vUIvqDwaOalScssyPBOoR-dktJg2lG+Q5WOFuEzPn4si5klksqORS84yz2wVjlim1vJCwE+dsr6djTGgjlq+pKnHFGm2npoObonbZAUY90OicfT46MBDwl6hiP3ZkgLiJi74mlRatPoPbRcg0vxv0n5I1D7dwaO1Wa5lTYBgWFGzaf1vrrSjW-cUaqAmXwAvKQsHpUisYnt7m+Lb5ecpQeflkBSQRhD0RoxWBEQGTpW9ALqDWkz324195hYQL+-SYXGxRHetPANC+eVJmeNBV4sNYyIvDN+LJrrpXVuZGPpuXK7pDRwLqeBzpYExpNEN1SG--0JXCb89mSGY5vsZ8MTfzDT4JWZBCAH-TdtArdyQzXbExM53Ut60PdKCqmjqWgQ3cTHk1H2q+alZFnG6hMWzUoCiaDf6fVZXzL4GBxsikgNRF7o3QGqT3RbfPkSZ-UJ+QMIDz2qOr8t2Dn5DlGuC6q485kPIpMUMBkHDNX9UFg9FHIwnTBCflmkX7MxsBoEz2fzj+qn+-pFHMODukm4zM1oXn933SXKb9MCUsTZ8OA5xFZXTIhZZ4WnC3UiowMI8iM0b5mBfEWZ9lvZYgwIYI1LM876Ra1aqdUEY",
            "ANCMOD1-0AECpAK18WiOykvsHScAnoK1Ks3SZO6vz2VGCXQwl2ppULjrwWdWbUjgBi0Tg9NViHHWBcLgUrNFVx7yaTlQvCzmBfLw7UhWnFxJfSCCpthoVibk1zcLmM4MTDF7FgMpReuG3lct53oPr1WQrLDAi7Ahf058QOf5H8laN2orMg3nIRN28jurNeB8rGKd2lp5PWFj1BFLnCPyd1JvlfFEfcKSVCsgyvsoVhOA60oFVmNIYMAj0JWUeiPQ-tPIKWeatPXW8fKtM2lD+eHeaXsVY24S",
            "ANCMOD1-cQKCAf-1T4uPhZP-+0ptDSIuHllDcnLy9zvUJO4zcLOTd8Hejki-PnM-FEtm+tMJ-A39cp0QvNvU1WSalqfiC4miuzVZvHkaypi758hJAMELRt1loiRXXr1Jr83pQU8wKIFRIm7KwhujGtOXRaVJYp+V",
            "ANCMOD1-OAJK--VRUMBBN-v8Y+MBYD8vxCnwTmubgByCD+b+94mwZbIwcveBfJvnjKTGoRp94LUeM+YaYlOg",
            "ANCMOD1-hQIChQT-9U-u2drd--xY+rYHghtyreTAgHYaTmBODvRozrQqj6miCMxEbkQNE9by5PX8+cW-YHjreaw3i9JgLcRYwSo3le+Cy0lRalk+7bDjo4daQSNiqMUnu9eS-P8+qbOvd2VJn-byf2Qb+6vds1Fh3DNQqAyCMb6S3p6nNiiIRW+ZVXbOC9JoKR7cC3l3O+iLw-9vujyAb61rqRxZEq1zUJ1969U-fiVlegTemO4ZGoI+9SOcKRsAAASlmMIGb1IQgrkpwiLVyvELYJp5ETxtaI-ThtZdyeZsdRYHyCjk++Z-0mhfeb1jT6o4n-fV-J5xe9-AOZMhB9JxzEIE2cC3T6GCLCY",
            "ANCMOD1-QAJw--VZsGeri--p47d75Dy7Nk8XXeA03Cv7FYV-txxNkfP3cb2zkL5YHow6Wo3t9gB9cymlVTCO8TCkJnN2LrE",
        };

        public int Ausfuehren(string[] a, TextWriter w)
        {
            aus = w;
            string N(string n)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
            if (a.Length == 0)
            {
                w.WriteLine(Hilfe);
                return 2;
            }
            if (N("--spiel") != null)
                d = Spieldaten.Laden(N("--spiel"));
            if (a[0] != "pruefen" && a[0] != "angreifen")
            {
                var p = Bauer.Lies(a[0]);
                if (p == null)
                {
                    w.WriteLine(T.X("Das ist kein Mod aus dem Baukasten.", "This is not a mod from the builder."));
                    return 1;
                }
                var s = Herkunft.Stueck(p, Path.GetDirectoryName(Path.GetFullPath(a[0]).TrimEnd('\\')));
                if (s.Id == "")
                    s.Id = "000000000000";
                foreach (var x in s.Dabei)
                    if (x.Id == "")
                        x.Id = "000000000001";
                w.WriteLine(Teilcode.Packen(s, d));
                return 0;
            }
            if (d == null)
            {
                w.WriteLine(Hilfe);
                return 2;
            }
            if (a[0] == "angreifen")
                return Angreifen(N("--spiel"), int.TryParse(N("--zahl"), out int zahl) ? zahl : 25000);
            T.Deutsch = true;
            var l = Teilcode.Luecken();
            Ist("Tafel vollstaendig", l.Count == 0, string.Join("; ", l));
            foreach (bool de in new[] { true, false })
            {
                T.Deutsch = de;
                foreach (var b in Beispiel.Alle())
                    Hin("Beispiel " + b.Id, Bauer.Vorlage(b.Vorlage), b.Werte, de, true);
            }
            int zufall = int.TryParse(N("--zufall"), out int q) ? q : 40;
            foreach (var v in Vorlagen.Alle().Where(x => x.Id != "leer"))
            {
                int ok = 0,
                    versuch = 0;
                for (; ok < zufall && versuch < zufall * 100; versuch++)
                {
                    T.Deutsch = z.Next(2) == 0;
                    if (Hin("Zufall " + v.Id + " " + versuch, Bauer.Vorlage(v.Id), Irgendwas(Bauer.Vorlage(v.Id)), T.Deutsch, false))
                        ok++;
                }
                Ist("Genug gueltige Zufallswerte: " + v.Id, ok >= zufall, ok + " von " + versuch);
            }
            T.Deutsch = true;
            Fassungen();
            Boese();
            Namen();
            Verbiegen(zufall * 60);
            if (N("--projekte") != null)
                Echte(N("--projekte"));
            w.WriteLine(T.X("Ergebnis: ", "Result: ") + gut + " PASS, " + schlecht + " FAIL");
            return schlecht == 0 ? 0 : 1;
        }

        string Chat(string code)
        {
            var b = new StringBuilder();
            int art = z.Next(6);
            foreach (var c in code)
            {
                b.Append(c);
                if (art == 1 && z.Next(60) == 0)
                    b.Append("\r\n");
                if (art == 2 && z.Next(90) == 0)
                    b.Append("\n> ");
                if (art == 3 && z.Next(40) == 0)
                    b.Append("\u200B");
                if (art == 4 && z.Next(120) == 0)
                    b.Append(' ');
            }
            var s = b.ToString();
            return art == 0 ? s
                : art == 1 ? "Schau mal, was ich gebaut habe!\n```\n" + s + "\n```\nViel Spass damit"
                : art == 2 ? "> " + s + "\nAntwort: cool"
                : art == 3 ? "„" + s + "“ und noch Text dahinter 123"
                : art == 4 ? "`" + s + "`"
                : "ANC1-Quatsch davor\n**" + s + "**\nhttps://example.com/abc";
        }

        static string Dateien(Fertig f) =>
            string.Join("\n", f.Dateien.Select(x => "== " + x.Key + "\n" + x.Value))
            + "\n"
            + string.Join(
                "\n",
                f.Binaer.OrderBy(x => x.Key, StringComparer.Ordinal)
                    .Select(x => x.Key + " " + x.Value.Length + " " + Spieldaten.Crc32(x.Value))
            );

        static Werte Sauber(Vorlage v, Werte w)
        {
            w = w.Kopie();
            foreach (var f in v.AlleFelder())
            {
                bool t(Feld x) => x.Art == Feldart.Text || x.Art == Feldart.Mehrzeilig;
                if (t(f))
                    w[f.Id] = Teilcode.Rein(w[f.Id], f.Art == Feldart.Mehrzeilig, f.Art == Feldart.Mehrzeilig, f.Laenge);
                if (f.Art == Feldart.Liste)
                    foreach (var r in w.Liste(f.Id))
                    foreach (var u in f.Unterfelder)
                        if (t(u) && r.ContainsKey(u.Id))
                            r[u.Id] = Teilcode.Rein(r[u.Id], u.Art == Feldart.Mehrzeilig, u.Art == Feldart.Mehrzeilig, u.Laenge);
            }
            if (v.Id == Platzvorlage.Id)
            {
                var k = Teilcode.Figuren(w.Liste(Platzvorlage.Liste));
                for (int i = 0; i < k.Count; i++)
                    w.Liste(Platzvorlage.Liste)[i]["id"] = k[i];
            }
            return w;
        }

        static void Nummern(Werte w)
        {
            int n = 6151;
            foreach (var t in w.Liste("teile"))
                t["nr"] = n++.ToString();
        }

        bool Hin(string was, Vorlage v, Werte w, bool de, bool muss)
        {
            if (v.Id == "gegenstand")
                Nummern(w);
            var h = Bauer.Pruefe(v, w, d);
            if (h.Count > 0)
            {
                if (muss)
                    Ist(was + " ist gueltig", false, string.Join("; ", h));
                return false;
            }
            string code;
            var s = new Teilstueck
            {
                V = v,
                W = w,
                Deutsch = de,
                Id = Teilcode.NeueId(),
                Von = z.Next(3) == 0 ? "" : "Anton Ä.",
                Ideen = z.Next(3) == 0 ? new List<string> { "Berta", "Carl ß" } : new List<string>(),
            };
            try
            {
                code = Teilcode.Packen(s, d);
            }
            catch (HinweisFehler e)
            {
                if (muss || !e.Message.Contains("%"))
                    Ist(was + " packen", false, e.Message);
                return false;
            }
            Ist(was + ": nur harmlose Zeichen", Regex.IsMatch(code, @"\AANCMOD1-[A-Za-z0-9+\-]+\z"));
            try
            {
                var r = Teilcode.Auspacken(Chat(code), d);
                if (v.Id == "gegenstand")
                    Nummern(r.W);
                Ist(
                    was + ": Herkunft",
                    r.Id == s.Id && r.Von == s.Von && r.Ideen.SequenceEqual(s.Ideen) && r.Deutsch == de && r.V.Id == v.Id
                );
                var x = Sauber(v, w);
                x["autor"] = r.Von;
                var a = Dateien(Bauer.Erzeuge(v, x, d, de, "probe"));
                var b = Dateien(Bauer.Erzeuge(r.V, r.W, d, de, "probe"));
                Ist(was + ": baut denselben Mod", a == b, a == b ? "" : Anders(a, b));
                Ist(was + ": gleicher Abdruck", Teilcode.Abdruck(s, d) == Teilcode.Abdruck(r, d));
                Ist(was + ": noch einmal gepackt derselbe Code", Teilcode.Packen(r, d) == code);
            }
            catch (Exception e)
            {
                Ist(was + " auspacken", false, e.GetType().Name + " " + e.Message + e.StackTrace);
            }
            return true;
        }

        static string Anders(string a, string b)
        {
            var x = a.Split('\n');
            var y = b.Split('\n');
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
                if (i >= x.Length || i >= y.Length || x[i] != y[i])
                    return "Zeile " + i + "\n  vorher:  " + (i < x.Length ? x[i] : "-") + "\n  nachher: " + (i < y.Length ? y[i] : "-");
            return "";
        }

        static readonly string[] Brocken =
        {
            "Hallo",
            "Der Müller",
            "Ärger",
            "wölfe",
            "im Wald",
            "the old mill",
            "it's",
            "\"Gold\"",
            "\\",
            "\\n",
            "]]",
            "--",
            "--@de",
            "{{name}}",
            "}},",
            "'",
            "100",
            "%",
            "€",
            "ß",
            "–",
            "…",
            "🐺",
            "<b>",
            "&amp;",
            "end",
            "return",
            "Żółw",
            "Привет",
            "a",
            "I",
            ",",
            "!",
            "?",
        };

        string Text(Feld f)
        {
            if (z.Next(4) == 0)
                return f.Vorgabe;
            if (!f.Pflicht && z.Next(3) == 0)
                return "";
            int l = 1 + z.Next(f.Laenge);
            var s = "";
            while (s.Length < l)
                s +=
                    (
                        s == "" ? ""
                        : f.Art == Feldart.Mehrzeilig && z.Next(8) == 0 ? "\n"
                        : " "
                    ) + Brocken[z.Next(Brocken.Length)];
            s = s.Substring(0, Math.Min(s.Length, f.Laenge));
            return s.Trim() == "" || char.IsHighSurrogate(s[s.Length - 1]) ? "Name" : s;
        }

        string Wert(Feld f)
        {
            switch (f.Art)
            {
                case Feldart.Zahl:
                    if (z.Next(3) == 0)
                        return f.Vorgabe;

                    {
                        double x = f.Min + z.NextDouble() * (f.Max - f.Min);
                        if (z.Next(3) > 0)
                            x = f.Min + z.NextDouble() * Math.Min(20, f.Max - f.Min);
                        return Lua.Zahl(f.Ganz ? Math.Floor(x) : Math.Max(f.Min, Math.Round(x, z.Next(3))))
                            .Replace('.', z.Next(5) == 0 ? ',' : '.');
                    }
                case Feldart.Schalter:
                    return z.Next(2).ToString();
                case Feldart.Auswahl:
                    return f.Auswahl[z.Next(f.Auswahl.Count)].Key;
                case Feldart.Kreatur:
                    return d.Kreaturen[z.Next(d.Kreaturen.Count)].Id.ToString();
                case Feldart.Gegenstand:
                    return !f.Pflicht && z.Next(3) == 0 ? "" : d.Gegenstaende[z.Next(d.Gegenstaende.Count)].Id.ToString();
                case Feldart.Ort:
                {
                    int x,
                        y;
                    do
                    {
                        x = 100000 + z.Next(200000);
                        y = 90000 + z.Next(200000);
                    } while (!d.Welt(x, y));
                    return x + ", " + y + ", " + (z.Next(6) == 0 ? z.Next(1, 9) : 0);
                }
                case Feldart.Spieltext:
                {
                    var t = d.Texte[z.Next(d.Texte.Count)];
                    return t.Nummer != null ? "n:" + t.Nummer : "k:" + t.Schluessel.ToString("x");
                }
                default:
                    return Text(f);
            }
        }

        Werte Irgendwas(Vorlage v)
        {
            var w = Bauer.Vorgaben(v);
            foreach (var f in v.AlleFelder())
                if (f.Art != Feldart.Liste)
                    w[f.Id] = Wert(f);
                else
                    for (int i = z.Next(Math.Min(f.MaxZeilen, 7) + 1); i > 0; i--)
                        w.Liste(f.Id).Add(f.Unterfelder.ToDictionary(u => u.Id, Wert));
            if (v.Id == "gegenstand")
            {
                var bilder = d
                    .Gegenstaende.Where(e => d.Satz(e.Id) != null && Eigenstueck.Tragbar(d.Satz(e.Id)[5]) && !d.Setteil(e.Id))
                    .ToList();
                foreach (var t in w.Liste("teile"))
                {
                    t["nr"] = "";
                    t["klassen"] = z.Next(256).ToString();
                    t["ding"] = bilder[z.Next(bilder.Count)].Id.ToString();
                    if (t["name"].Trim() == "" && t["name_en"].Trim() == "")
                        t["name"] = "Schwert";
                    for (int e = 0; e < 4; e++)
                        if (int.Parse(t["von" + e]) > int.Parse(t["bis" + e]))
                            t["von" + e] = "0";
                    t["boni"] = Eigenstueck.SchreibBoni(
                        Eigenstueck
                            .Boni.OrderBy(x => z.Next())
                            .Take(z.Next(9))
                            .Select(b => new KeyValuePair<Bonus, int>(b, z.Next(b.Min, b.Max + 1)))
                    );
                }
                foreach (var r in w.Liste("setboni"))
                    r["ab"] = "2";
                if (w.Liste("teile").Count < 2 || w.Liste("setboni").Count == 0)
                    w["set"] = "0";
                else if (w["setname"].Trim() == "")
                    w["setname"] = "Set";
            }
            if (v.Id == "quest")
            {
                var leute = w.Liste("leute");
                var l = w.Liste("schritte");
                if (w["titel"].Trim() == "")
                    w["titel"] = "Titel";
                int n = 1;
                foreach (var p in leute)
                {
                    p["id"] = "p" + n;
                    n += z.Next(5) == 0 ? 2 : 1;
                    if (p["name"].Trim() == "")
                        p["name"] = "Hans";
                }
                if (leute.Count == 0)
                {
                    var p = v.Felder.First(f => f.Id == "leute").Unterfelder.ToDictionary(u => u.Id, Wert);
                    p["id"] = "p1";
                    p["name"] = "Eva";
                    leute.Add(p);
                }
                n = 1;
                foreach (var s in l)
                {
                    s["id"] = "s" + n;
                    n += z.Next(5) == 0 ? 2 : 1;
                }
                string Ziel() =>
                    z.Next(3) > 0 ? "weiter"
                    : z.Next(2) == 0 ? new[] { "bleib", "sieg", "ende" }[z.Next(3)]
                    : l[z.Next(l.Count)]["id"];
                foreach (var s in l)
                {
                    s["wer"] = leute[z.Next(leute.Count)]["id"];
                    foreach (var f in new[] { "danach", "a1_dann", "a2_dann", "a3_dann" })
                        s[f] = Ziel();
                    s["a1_dann"] = "weiter";
                    foreach (var f in new[] { "a1", "a2", "a3" })
                    foreach (var e in new[] { "", "_en" })
                        if (s[f + e].Length > 12)
                            s[f + e] = s[f + e].Substring(0, 12).TrimEnd('\uD83D');
                    if (s["text"].Trim() == "")
                        s["text"] = "Text";
                    if (s["name"].Trim() == "")
                        s["name"] = "Boss";
                    if (s["art"] == "besiegen")
                        s["anzahl"] = z.Next(1, 16).ToString();
                }
            }
            if (v.Id == Platzvorlage.Id)
                foreach (var f in w.Liste(Platzvorlage.Liste))
                {
                    f["id"] = z.Next(3) == 0 ? "h" + z.Next(99) : "b" + z.Next(int.MaxValue).ToString("x");
                    f["weg"] =
                        z.Next(3) > 0
                            ? ""
                            : Platzvorlage.Weg(
                                Enumerable.Range(0, z.Next(1, 13)).Select(i => new[] { 160000 + z.Next(9000), 150000 + z.Next(9000) })
                            );
                }
            if (v.Id == "gespraech")
                foreach (var f in w.Liste("fragen"))
                    if (f["frage"].Length > 9)
                        f["frage"] = f["frage"].Substring(0, 9).TrimEnd('\uD83D');
            if (v.Id == "fenster")
                foreach (var f in w.Liste("knoepfe"))
                    if (f["was"] != "meldung")
                        f["wert"] = z.Next(1, 3000).ToString();
            return w;
        }

        void Fassungen()
        {
            string Fehler(string code)
            {
                try
                {
                    Teilcode.Auspacken(code, d);
                    return "";
                }
                catch (HinweisFehler e)
                {
                    return e.Message;
                }
                catch (Exception e)
                {
                    return e.GetType().Name;
                }
            }
            const string neuer = "Dein Ancaria ist zu alt";
            var b = Beispiel.Alle().First(x => x.Id == "schlaechter");
            var s = new Teilstueck
            {
                V = Bauer.Vorlage(b.Vorlage),
                W = b.Werte,
                Id = Teilcode.NeueId(),
            };
            var code = Teilcode.Packen(s, d);
            byte[] Roh()
            {
                Teilcode.Boeswillig = false;
                return RohVon(code);
            }
            string Neu(Action<byte[]> tu)
            {
                var r = Roh();
                tu(r);
                return Teilcode.Huelle(r, true, true);
            }
            Ist("Neuere Codeart", Fehler(code.Replace("ANCMOD1-", "ANCMOD2-")).StartsWith(neuer));
            Ist("Neuere Fassung der Vorlage", Fehler(Neu(r => r[2] = 2)).StartsWith(neuer), Fehler(Neu(r => r[2] = 2)));
            Ist("Neue Vorlage", Fehler(Neu(r => r[1] = 100)).StartsWith(neuer));
            Ist("Neues Feld", Fehler(Neu(r => r[r.Length - 1] = 99)).StartsWith(neuer), Fehler(Neu(r => r[r.Length - 1] = 99)));
            Ist("Neue Packart", Fehler(Teilcode.Huelle(Roh(), true, false).Length > 0 ? Packart(Roh(), 7) : "").StartsWith(neuer));

            var leer = new byte[] { 0, 2 * 2 + 1, 1, 1, 2, 3, 4, 5, 6, 0, 0, 2, (byte)'X', 0, 4 }
                .Concat(new byte[] { 0xC0 | 0, 0xC9, 0x13 })
                .ToArray();
            var o = new Teilstueck
            {
                V = Bauer.Vorlage("boss"),
                W = Bauer.Vorgaben(Bauer.Vorlage("boss")),
                Id = "010203040506",
            };
            o.W["name"] = "X";
            o.W["ort"] = "163749, 152336, 0";
            o.W["ruf"] = "";
            var kurz = Teilcode.Auspacken(Teilcode.Packen(o, d), d);
            Ist(
                "Fehlende Felder bekommen die Vorgabe",
                kurz.W["leben"] == "5" && kurz.W["schaden"] == "1.5" && kurz.W["gold"] == "1000" && kurz.W["kreatur"] == "38"
            );
            Ist(
                "Ein Code mit einem Tippfehler",
                Fehler(code.Substring(0, 30) + (code[30] == 'A' ? 'B' : 'A') + code.Substring(31)).StartsWith("Der Code ist unvollständig")
            );
            Ist("Ein abgeschnittener Code", Fehler(code.Substring(0, code.Length - 5)).StartsWith("Der Code ist unvollständig"));
            Ist("Gar kein Code", Fehler("Hallo").StartsWith("Darin steckt kein Code"));
            for (int i = 0; i < Alt.Length; i++)
                Ist("Alter Code " + i, Fehler(Alt[i]) == "", Fehler(Alt[i]));
        }

        static byte[] RohVon(string code)
        {
            var r = Teilcode.Oeffnen(code);
            if (r[0] == 0)
                return r.Skip(1).ToArray();
            if (r[0] == 1)
                using (var m = new DeflateStream(new MemoryStream(r, 1, r.Length - 1), CompressionMode.Decompress))
                using (var a = new MemoryStream())
                {
                    m.CopyTo(a);
                    return a.ToArray();
                }
            int l = 0,
                p = 1;
            for (int s = 0; ; s += 7)
            {
                l |= (r[p] & 127) << s;
                if (r[p++] < 128)
                    break;
            }
            return Enger.Entpacke(r, p, l, r[0] == 2);
        }

        static string Packart(byte[] roh, byte art)
        {
            var r = new[] { art }.Concat(roh).ToArray();
            var c = Spieldaten.Crc32(r);
            var a = r.Concat(new[] { (byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c }).ToArray();
            var k = new List<byte>();
            int n = a.Length;
            while (n > 127)
            {
                k.Add((byte)(n & 127 | 128));
                n >>= 7;
            }
            k.Add((byte)n);
            return Teilcode.Vorsatz + Convert.ToBase64String(k.Concat(a).ToArray()).TrimEnd('=').Replace('/', '-');
        }

        void Boese()
        {
            void Nein(string was, string vorlage, Action<Werte> tu, Action<Teilstueck> sonst = null)
            {
                var v = Bauer.Vorlage(vorlage);
                var w = Beispiel.Alle().FirstOrDefault(x => x.Vorlage == vorlage)?.Werte ?? Irgendwas(v);
                if (vorlage == "text")
                {
                    w = Bauer.Vorgaben(v);
                    w.Liste("texte").Add(new Zeile { ["text"] = "n:568", ["neu"] = "Mondwolf" });
                }
                if (vorlage == "gegenstand" && w.Liste("teile").Count == 0)
                {
                    do w = Irgendwas(v);
                    while (w.Liste("teile").Count == 0);
                }
                tu(w);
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
                catch (Exception e)
                {
                    Ist("Boese, laesst sich nicht bauen: " + was, false, e.Message);
                    return;
                }
                finally
                {
                    Teilcode.Boeswillig = false;
                }
                try
                {
                    Teilcode.Auspacken(code, d);
                    Ist("Boese: " + was, false, "wurde angenommen");
                }
                catch (HinweisFehler)
                {
                    gut++;
                }
                catch (Exception e)
                {
                    Ist("Boese: " + was, false, e.GetType().Name + " " + e.Message);
                }
            }
            Nein("Name zu lang", "haendler", w => w["name"] = new string('x', 41));
            Nein("Text zu lang", "gespraech", w => w["begruessung"] = new string('x', 401));
            Nein("Steuerzeichen", "haendler", w => w["name"] = "A\u0007B");
            Nein("Zeilenumbruch im Namen", "haendler", w => w["name"] = "A\nB");
            Nein("Schreibrichtung", "gespraech", w => w["begruessung"] = "abc\u202Edef");
            Nein("Nullbreite", "haendler", w => w["name"] = "A\u200BB");
            Nein("Farbe im Namen", "haendler", w => w["name"] = "\\cFFFF0000Rot");
            Nein("Bild im Namen", "boss", w => w["name"] = "\\gFFFFFFFF00001234");
            Nein("Umbruch des Spiels im Titel", "quest", w => w["titel"] = "A<n>B");
            Nein("Leerer Pflichtname", "haendler", w => w["name"] = "");
            Nein("Zu viel Gold", "gespraech", w => w["gold"] = "1000001");
            Nein("Zu starker Boss", "boss", w => w["leben"] = "101");
            Nein("Stufe 0", "boss", w => w["stufe"] = "0");
            Nein("Halbe Stufe", "boss", w => w["stufe"] = "10.5");
            Nein("Ort neben der Karte", "haendler", w => w["ort"] = "399999, 399999, 0");
            Nein("Kein Ort", "haendler", w => w["ort"] = "1, 1, 0");
            Nein("Kreatur gibt es nicht", "haendler", w => w["aussehen"] = "99999");
            Nein("Gegenstand gibt es nicht", "boss", w => w["ding"] = "99999");
            Nein("Unbekannte Auswahl", "haendler", w => w["art"] = "boss");
            Nein("Wort nicht in der Liste", "haendler", w => w["art"] = "os.execute");
            Nein("Zu viele Waren", "gespraech", w =>
            {
                while (w.Liste("fragen").Count < 3)
                    w.Liste("fragen").Add(new Zeile { ["frage"] = "a", ["antwort"] = "b" });
                foreach (var q in w.Liste("fragen"))
                    q["frage"] = "wwwwwwwwwwwwwwwwwwww";
                w["gold"] = "5";
            });
            Nein("Doppelter Schritt", "quest", w => w.Liste("schritte")[1]["id"] = "s1");
            Nein("Kennung mit Code", "quest", w => w.Liste("schritte")[1]["id"] = "s'..x");
            Nein("Kennung wie ein Wort", "quest", w => w.Liste("schritte")[1]["id"] = "ende");
            Nein("Kein Schritt", "quest", w => w.Liste("schritte").Clear());
            Nein("Bonus zu gross", "gegenstand", w => w.Liste("teile")[0]["boni"] = "811=9999;805=5000");
            Nein("Schaden zu gross", "gegenstand", w =>
            {
                w.Liste("teile")[0]["bis0"] = "30001";
            });
            Nein("Von groesser als bis", "gegenstand", w =>
            {
                w.Liste("teile")[0]["von0"] = "50";
                w.Liste("teile")[0]["bis0"] = "10";
            });
            Nein("Platzhalter im Text", "text", w => w.Liste("texte")[0]["neu"] = "Mond %s %n");
            Nein("Platzhalter im Gespraech", "gespraech", w => w["begruessung"] = "%n%n%n");
            Nein("Name mit Steuerzeichen", "haendler", w => { }, s => s.Von = "A\u202EB");
            Nein("Gibt sich als wir aus", "haendler", w => { }, s => s.Von = "Ancaria-Werkstatt");
            Nein("Gibt sich als Gear aus", "haendler", w => { }, s => s.Von = "Sacred Gear");
            Nein("Fremde Nummer", "boss", w => w["ding"] = (6150).ToString().Replace("6150", "99998"));

            string Aus(string code)
            {
                var t = DateTime.UtcNow;
                try
                {
                    Teilcode.Auspacken(code, d);
                    return "angenommen";
                }
                catch (HinweisFehler)
                {
                    return (DateTime.UtcNow - t).TotalSeconds < 5 ? "" : "zu langsam";
                }
                catch (Exception e)
                {
                    return e.GetType().Name;
                }
            }
            var m = new MemoryStream();
            using (var f = new DeflateStream(m, CompressionLevel.Optimal, true))
                f.Write(new byte[50000000], 0, 50000000);
            Ist("Bombe mit Deflate", Aus(Packart(m.ToArray(), 1)) == "", Aus(Packart(m.ToArray(), 1)));
            Ist("Bombe mit Enger", Aus(Packart(new byte[] { 0xFF, 0xFF, 0xFF, 0x7F, 1, 2, 3 }, 2)) == "");
            Ist(
                "Hunderttausend Zeilen",
                Aus(Teilcode.Huelle(new byte[] { 0, 1, 1, 1, 2, 3, 4, 5, 6, 0, 0, 6, 0xA0, 0x8D, 6 }, true, true)) == ""
            );
            Ist("Riesiger Text", Aus(new string('A', 5000000) + Teilcode.Vorsatz) == "");
            Ist("Viele Vorsaetze", Aus(string.Concat(Enumerable.Repeat(Teilcode.Vorsatz, 60000))) == "");
            Ist("Leerer Mod laesst sich nicht verschicken", !Teilcode.Verschickbar("leer"));
            try
            {
                Teilcode.Packen(
                    new Teilstueck
                    {
                        V = Bauer.Vorlage("leer"),
                        W = Bauer.Vorgaben(Bauer.Vorlage("leer")),
                        Id = Teilcode.NeueId(),
                    },
                    d
                );
                Ist("Leerer Mod wird nicht gepackt", false);
            }
            catch (HinweisFehler)
            {
                gut++;
            }
        }

        void Verbiegen(int oft)
        {
            var rohe = Beispiel
                .Alle()
                .Select(b =>
                {
                    if (b.Vorlage == "gegenstand")
                        Nummern(b.Werte);
                    return RohVon(
                        Teilcode.Packen(
                            new Teilstueck
                            {
                                V = Bauer.Vorlage(b.Vorlage),
                                W = b.Werte,
                                Id = Teilcode.NeueId(),
                            },
                            d
                        )
                    );
                })
                .ToList();
            int durch = 0,
                ab = 0;
            for (int i = 0; i < oft; i++)
            {
                var r = (byte[])rohe[z.Next(rohe.Count)].Clone();
                for (int n = 1 + z.Next(4); n > 0; n--)
                    r[z.Next(r.Length)] = (byte)z.Next(256);
                Teilstueck s;
                try
                {
                    s = Teilcode.Lesen(r, d);
                }
                catch (HinweisFehler)
                {
                    ab++;
                    continue;
                }
                catch (Exception e)
                {
                    Ist("Verbogen " + i, false, e.GetType().Name + " " + e.Message + e.StackTrace);
                    continue;
                }
                durch++;
                if (s.V.Id == "gegenstand")
                    Nummern(s.W);
                foreach (var x in s.Dabei)
                    Nummern(x.W);
                Teilcode.Mit(d, s);
                string schlimm = Schlimm(s, d);
                try
                {
                    Bauer.Erzeuge(s.V, s.W, Teilcode.Mit(d, s), s.Deutsch, "probe");
                }
                catch (Exception e)
                {
                    schlimm = e.GetType().Name + " " + e.Message;
                }
                Ist("Verbogen " + i + " (" + s.V.Id + ")", schlimm == "", schlimm);
            }
            Teilcode.Mit(d, new Teilstueck());
            aus.WriteLine("Verbogene Codes: " + oft + ", abgelehnt " + ab + ", harmlos geaendert " + durch);
        }

        string Schlimm(Teilstueck s, Spieldaten d)
        {
            string E(Feld f, string x)
            {
                x = x ?? "";
                if (x == "")
                    return "";
                if (
                    x.Any(c =>
                        c < ' ' && !(c == '\n' && f.Art == Feldart.Mehrzeilig)
                        || c == 127
                        || c >= 0x200B && c <= 0x200F
                        || c >= 0x202A && c <= 0x202E
                    )
                )
                    return f.Id + ": Zeichen";
                if (f.Art == Feldart.Text && (x.Length > f.Laenge || x.Contains("\\c") && Regex.IsMatch(x, @"\\c[0-9A-Fa-f]{8}")))
                    return f.Id + ": Text";
                if (f.Art == Feldart.Mehrzeilig && x.Length > f.Laenge)
                    return f.Id + ": lang";
                if (f.Art == Feldart.Zahl)
                {
                    var n = double.Parse(x, CultureInfo.InvariantCulture);
                    if (n < f.Min || n > f.Max)
                        return f.Id + ": Zahl " + x;
                }
                if (f.Art == Feldart.Auswahl && !f.Auswahl.Any(a => a.Key == x))
                    return f.Id + ": Auswahl";
                if (f.Art == Feldart.Kreatur && d.Kreatur(int.Parse(x)) == null)
                    return f.Id + ": Kreatur";
                if (f.Art == Feldart.Gegenstand && d.Gegenstand(int.Parse(x)) == null)
                    return f.Id + ": Ding";
                if (f.Art == Feldart.Ort)
                {
                    var o = Regex.Match(x, @"\A(\d+), (\d+), (\d+)\z");
                    if (
                        !o.Success
                        || int.Parse(o.Groups[1].Value) > 343461
                        || int.Parse(o.Groups[2].Value) > 343461
                        || int.Parse(o.Groups[3].Value) > 64
                    )
                        return f.Id + ": Ort " + x;
                }
                return "";
            }
            foreach (var f in s.V.AlleFelder())
                if (f.Art != Feldart.Liste)
                {
                    var e = E(f, s.W[f.Id]);
                    if (e != "")
                        return e;
                }
                else
                {
                    if (s.W.Liste(f.Id).Count > f.MaxZeilen)
                        return f.Id + ": Zeilen";
                    foreach (var r in s.W.Liste(f.Id))
                    foreach (var u in f.Unterfelder)
                    {
                        var e = u.Id == "weg" || u.Id == "boni" ? "" : E(u, r[u.Id]);
                        if (e != "")
                            return e;
                    }
                }
            return "";
        }

        void Namen()
        {
            var b = Beispiel.Alle().First(x => x.Id == "krams");
            var v = Bauer.Vorlage(b.Vorlage);
            Teilstueck Neu(Werte w) =>
                new Teilstueck
                {
                    V = v,
                    W = w,
                    Id = w[Herkunft.Id],
                };
            Teilstueck Schicken(Teilstueck s, string ich)
            {
                Herkunft.Vorbereiten(s, ich, d);
                var r = Teilcode.Auspacken(Teilcode.Packen(s, d), d);
                Herkunft.Eintragen(r, d);
                return r;
            }
            var a = Neu(b.Werte);
            var beiB = Schicken(a, "Anton");
            Ist("Anton steht drin", beiB.Von == "Anton" && beiB.Ideen.Count == 0 && beiB.W["autor"] == "Anton");
            var gleich = Schicken(Neu(beiB.W.Kopie()), "Berta");
            Ist("Unveraendert weitergegeben bleibt Anton", gleich.Von == "Anton" && gleich.Id == beiB.Id && gleich.Ideen.Count == 0);
            var taste = beiB.W.Kopie();
            Ist("Nicht geaendert, kein Name noetig", !Herkunft.BrauchtNamen(Neu(taste), d));
            var w2 = beiB.W.Kopie();
            w2["name"] = "Bertas Laden";
            Ist("Geaendert braucht einen Namen", Herkunft.BrauchtNamen(Neu(w2), d));
            var beiC = Schicken(Neu(w2), "Berta");
            Ist("Von Berta nach Antons Idee", beiC.Von == "Berta" && beiC.Id != beiB.Id && beiC.Ideen.SequenceEqual(new[] { "Anton" }));
            Ist(
                "Steht so im Mod",
                Bauer.Erzeuge(v, beiC.W, d, true, "probe").Dateien["mod.lua"].Contains("author = 'Berta, nach einer Idee von Anton'")
            );
            var w3 = beiC.W.Kopie();
            w3["name"] = "Carls Laden";
            var beiD = Schicken(Neu(w3), "Carl");
            Ist("Drei Stationen", beiD.Von == "Carl" && beiD.Ideen.SequenceEqual(new[] { "Anton", "Berta" }));
            var w4 = beiD.W.Kopie();
            w4["name"] = "Doras Laden";
            var beiE = Schicken(Neu(w4), "Dora");
            var w5 = beiE.W.Kopie();
            w5["name"] = "Emils Laden";
            var beiF = Schicken(Neu(w5), "Emil");
            Ist(
                "Hoechstens drei Namen, der erste bleibt",
                beiF.Ideen.SequenceEqual(new[] { "Anton", "Carl", "Dora" }),
                string.Join(",", beiF.Ideen)
            );
            var w6 = beiD.W.Kopie();
            w6["name"] = "Wieder Anton";
            var beiA = Schicken(Neu(w6), "Anton");
            Ist(
                "Zurueck beim Ersten: er steht nicht zweimal",
                beiA.Von == "Anton" && beiA.Ideen.SequenceEqual(new[] { "Berta", "Carl" }),
                string.Join(",", beiA.Ideen)
            );
            var w7 = beiC.W.Kopie();
            w7["name"] = "Ohne Namen";
            var beiG = Schicken(Neu(w7), "");
            Ist("Leerer Name ist erlaubt", beiG.Von == "" && beiG.Ideen.SequenceEqual(new[] { "Anton", "Berta" }));
            var eigen = Neu(a.W);
            Herkunft.Vorbereiten(eigen, "Anton", d);
            var nr = eigen.Id;
            a.W["name"] = "Neue Fassung";
            Herkunft.Vorbereiten(eigen, "Anton", d);
            Ist("Eigene neue Fassung behaelt ihre Kennung", eigen.Id == nr);

            var gv = Bauer.Vorlage("gegenstand");
            var gw = Beispiel.Alle().FirstOrDefault(x => x.Vorlage == "gegenstand")?.Werte;
            if (gw == null)
                do
                {
                    gw = Irgendwas(gv);
                    Nummern(gw);
                } while (Bauer.Pruefe(gv, gw, d).Count > 0);
            Nummern(gw);
            var h = Beispiel.Alle().First(x => x.Id == "krams").Werte;
            h.Liste("ware")[1]["ding"] = "6151";
            var s = new Teilstueck
            {
                V = v,
                W = h,
                Id = Teilcode.NeueId(),
                Dabei =
                {
                    new Teilstueck
                    {
                        V = gv,
                        W = gw,
                        Id = Teilcode.NeueId(),
                        Von = "Anton",
                    },
                },
            };
            var q = Teilcode.Auspacken(Teilcode.Packen(s, d), d);
            Ist(
                "Der eigene Gegenstand reist mit",
                q.Dabei.Count == 1
                    && q.W.Liste("ware")[1]["ding"] == Teilcode.Leih.ToString()
                    && q.Dabei[0].V.Id == "gegenstand"
                    && q.Dabei[0].Von == "Anton"
            );
            Ist(
                "Ein Code mit Beigabe laesst sich unveraendert weitergeben",
                Teilcode.Packen(q, d) == Teilcode.Packen(s, d) && Teilcode.Abdruck(q, d) == Teilcode.Abdruck(s, d)
            );
            Ist("Und hat in der Vorschau einen Namen", d.Gegenstand(Teilcode.Leih)?.Name == Eigenstueck.Name(gw.Liste("teile")[0], true));
            h.Liste("ware")[1]["ding"] = "6150";
            try
            {
                Teilcode.Packen(s, d);
                Ist("Fremde Nummer wird nicht verschickt", false);
            }
            catch (HinweisFehler)
            {
                gut++;
            }
            Teilcode.Mit(d, new Teilstueck());
        }

        void Echte(string liste)
        {
            var schon = new HashSet<string>();
            var l = new SortedDictionary<string, List<int>>();
            var plump = new SortedDictionary<string, List<int>>();
            foreach (var pfad in File.ReadAllLines(liste))
            {
                var o = Path.GetDirectoryName(Regex.Replace(pfad.Trim(), "^/([a-z])/", m => m.Groups[1].Value + ":/"));
                if (o == null || !Directory.Exists(o))
                    continue;
                var p = Bauer.Lies(o);
                if (p == null || !Teilcode.Verschickbar(p.Vorlage))
                    continue;
                T.Deutsch = p.Deutsch;
                Teilstueck s;
                try
                {
                    s = Herkunft.Stueck(p, Path.GetDirectoryName(o));
                }
                catch (InvalidOperationException)
                {
                    continue;
                }
                var h = Bauer.Pruefe(s.V, s.W, d).Where(x => !x.Feld.EndsWith("ding")).ToList();
                if (h.Count > 0)
                    continue;
                s.Id = "010203040506";
                foreach (var x in s.Dabei)
                    x.Id = "010203040507";
                string code;
                try
                {
                    code = Teilcode.Packen(s, d);
                }
                catch (HinweisFehler e)
                {
                    if (!schon.Contains(p.Name + e.Message))
                        aus.WriteLine("Nicht verschickbar: " + p.Name + " (" + p.Vorlage + "): " + e.Message);
                    schon.Add(p.Name + e.Message);
                    continue;
                }
                if (!schon.Add(code))
                    continue;
                if (!l.ContainsKey(p.Vorlage))
                {
                    l[p.Vorlage] = new List<int>();
                    plump[p.Vorlage] = new List<int>();
                }
                l[p.Vorlage].Add(code.Length);
                plump[p.Vorlage].Add(Teilcode.Huelle(RohVon(code), p.Deutsch, false).Length);
                try
                {
                    if (Bauer.Pruefe(s.V, s.W, d).Count == 0)
                    {
                        var r = Teilcode.Auspacken(Chat(code), d);
                        if (p.Vorlage == "gegenstand")
                            for (int i = 0; i < r.W.Liste("teile").Count; i++)
                                r.W.Liste("teile")[i]["nr"] = s.W.Liste("teile")[i].TryGetValue("nr", out var n) ? n : "";
                        var x = Sauber(s.V, s.W);
                        x["autor"] = r.Von;
                        foreach (var k in x.Einzeln.Keys.Where(k => k.StartsWith(Herkunft.Vorsilbe)).ToList())
                            x.Einzeln.Remove(k);
                        if (s.Dabei.Count == 0)
                        {
                            var a = Dateien(Bauer.Erzeuge(s.V, x, d, p.Deutsch, "probe"));
                            var b = Dateien(Bauer.Erzeuge(r.V, r.W, d, p.Deutsch, "probe"));
                            Ist("Echt: " + p.Name, a == b, a == b ? "" : Anders(a, b));
                        }
                    }
                }
                catch (Exception e)
                {
                    Ist("Echt: " + p.Name, false, e.GetType().Name + " " + e.Message);
                }
            }
            T.Deutsch = true;
            foreach (var x in l)
                aus.WriteLine(
                    x.Key.PadRight(13)
                        + x.Value.Count.ToString().PadLeft(3)
                        + " Mods, Laenge "
                        + x.Value.Min()
                        + " bis "
                        + x.Value.Max()
                        + ", Mitte "
                        + x.Value.OrderBy(n => n).ElementAt(x.Value.Count / 2)
                        + "   (mit Deflate "
                        + plump[x.Key].Min()
                        + " bis "
                        + plump[x.Key].Max()
                        + ")"
                );
            aus.WriteLine("Laenger als 1650: " + l.Sum(x => x.Value.Count(n => n > 1650)) + " von " + l.Sum(x => x.Value.Count));
        }
    }
}
