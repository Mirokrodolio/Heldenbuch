using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Chronik;
using Ancaria.Kern.Karte;
using Ancaria.Kern.Packer;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        Konfliktbericht konflikte;
        string konflikteVon;
        KartenServer karte;
        string kartenfehler;
        IPAddress kartennetz;

        void Kleine()
        {
            Modwerkzeuge();
            Artwerkzeuge();
            Rettungswerkzeuge();
            Partiewerkzeuge();
            Schatzwerkzeuge();
            Packwerkzeuge();
            Werkbankwerkzeuge();
            Bauwerkzeuge();
            Modwertwerkzeuge();
            Ersterm();
            Programmwerkzeuge();
            Laufwerkzeuge();
            Armalionwerkzeuge();
            Linkwerkzeuge();
            Startklarwerkzeuge();
            werkzeuge["konflikte"] = d => Gang(T.X("Deine Mods werden verglichen …", "Comparing your mods …"), KonflikteSuchen);
            werkzeuge["ausgleich"] = d => Gang(T.X("Der Ausgleich-Mod wird gebaut …", "Building the balance mod …"), AusgleichBauen);
            werkzeuge["chronik"] = d => Chroniken();
            werkzeuge["chroniksichern"] = ChronikSichern;
            werkzeuge["bericht"] = d => Gang(T.X("Der Bericht wird gepackt …", "Packing the report …"), g =>
                {
                    var p = Bericht.Packen(O);
                    return T1("name", Path.GetFileName(p), "pfad", p);
                });
            werkzeuge["berichtauf"] = d =>
            {
                var p = S(d, "pfad");
                if (
                    p == null
                    || !File.Exists(p)
                    || !Path.GetFileName(p).EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(
                        Path.GetDirectoryName(p),
                        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                    throw new HinweisFehler(
                        T.X("Der Bericht liegt nicht mehr auf dem Desktop.", "The report is no longer on the desktop.")
                    );
                Oeffnen(p);
                return null;
            };
            werkzeuge["zumachen"] = d =>
            {
                Zumachen();
                return null;
            };
            werkzeuge["dochnicht"] = d =>
            {
                Dochnicht();
                return null;
            };
            werkzeuge["protokolle"] = d => Protokolle();
            werkzeuge["karte"] = d => Karte1();
            werkzeuge["kartestart"] = KarteStarten;
            werkzeuge["kartestop"] = d =>
            {
                KarteAus();
                return Karte1();
            };
            werkzeuge["karteansehen"] = d =>
            {
                if (karte != null)
                    Oeffnen(karte.Adresse);
                return null;
            };
            aufraeumen.Add(KarteAus);
            werkzeuge["kopieren"] = d =>
            {
                if (!AblageSetzen(S(d, "text") ?? ""))
                    throw new HinweisFehler(
                        T.X("Die Zwischenablage ist gerade belegt. Versuch es noch einmal.", "The clipboard is busy. Try again.")
                    );
                return null;
            };
            werkzeuge["einfuegen"] = d => AblageLesen() ?? "";
        }

        object KonflikteSuchen(Arbeitsgang g)
        {
            var o = O;
            var mods = Path.Combine(o, "mods");
            if (!Directory.Exists(mods))
                throw new HinweisFehler(
                    T.X("In diesem Spiel gibt es noch keinen Ordner für Mods.", "This game has no folder for mods yet.")
                );

            bool vormStart = Spiel.Laeuft(o);
            if (!vormStart)
                try
                {
                    var da = ModListe.VomSpiel(o);
                    var an = GearZustand.Lesen(o).Angeschaltet(da);
                    Questsatz.Bauen(o, da.Where(m => an.Contains(m.Id)));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler) { }
            using (var q = Quelle.Oeffnen(true, o))
                konflikte = Packer.Konflikte.Pruefe(
                    Modbestand.Lies(mods, t => g.Text = T.X("Ich lese ", "Reading ") + t + " …"),
                    new Spieldaten(q),
                    vormStart
                );
            konflikteVon = o;
            return KonfliktStand();
        }

        object KonfliktStand()
        {
            var b = konflikte;
            return T1(
                "an",
                b.Mods.Count(m => m.An && m.Kennung != Bote && m.Kennung != "hello" && !Quellen.PaketPruefung.IstTest(m.Kennung)),
                "schwer",
                b.Konflikte.Count(x => x.Gewicht == Gewicht.Schwer),
                "mittel",
                b.Konflikte.Count(x => x.Gewicht == Gewicht.Mittel),
                "leicht",
                b.Konflikte.Count(x => x.Gewicht == Gewicht.Harmlos),
                "veraltet",
                b.AusgleichVeraltet,
                "vereinen",
                b.AusgleichVeraltet || b.Vereinbar > 0 && !b.Mods.Any(m => m.An && Ausgleich.Ist(m)),
                "rat",
                b.Rat.ToArray(),
                "hinweise",
                b.Hinweise.Take(20).ToArray(),
                "liste",
                b.Konflikte.OrderBy(x => x.Gewicht)
                    .ThenBy(x => x.Bereich, StringComparer.CurrentCulture)
                    .Take(400)
                    .Select(x =>
                        T1(
                            "g",
                            (int)x.Gewicht,
                            "kurz",
                            x.Kurz,
                            "bereich",
                            x.Bereich,
                            "was",
                            x.Was,
                            "folge",
                            x.Folge,
                            "mods",
                            x.Mods.Select(m =>
                                    T1(
                                        "n",
                                        m.Mod.Name,
                                        "aus",
                                        x.EinerAus && m.Mod.An && m.Mod.Kennung != Bote ? m.Mod.Kennung : null,
                                        "w",
                                        m.Was,
                                        "gilt",
                                        m.Mod == x.Sieger
                                    )
                                )
                                .ToArray()
                        )
                    )
                    .ToArray()
            );
        }

        object AusgleichBauen(Arbeitsgang g)
        {
            var o = O;
            if (konflikte == null || konflikteVon != o)
                KonflikteSuchen(g);
            Spiel.MussAusSein(o);
            int n;
            using (var q = Quelle.Oeffnen(true, o))
                n = Ausgleich.Baue(Path.Combine(o, "mods"), konflikte.Mods, new Spieldaten(q));
            g.Meldung(
                n == 0
                    ? T.X(
                        "Es gibt nichts mehr zu vereinen. Der Ausgleich-Mod ist entfernt.",
                        "There is nothing left to combine. The balance mod has been removed."
                    )
                    : T.X(
                        "Der Ausgleich-Mod liegt im Spiel und wirkt ab dem nächsten Start.",
                        "The balance mod is in the game and takes effect the next time you start it."
                    )
            );
            return KonflikteSuchen(g);
        }

        object Chroniken()
        {
            var o = O;
            bool da = Chronikbuch.Installiert(o);
            return T1(
                "da",
                da,
                "an",
                da && AnIst("ancaria-chronik"),
                "helden",
                !da
                    ? new object[0]
                    : Chronikbuch
                        .Lesen(o)
                        .Select(b =>
                        {
                            var j = Js.Lesen(b.Json);
                            return (object)T1(
                                "held",
                                b.Held,
                                "klasse",
                                b.Klasse,
                                "titel",
                                b.Titel,
                                "stand",
                                Ms(b.Stand),
                                "schluss",
                                b.Schluss,
                                "kapitel",
                                L(j, "kapitel")
                                    .OfType<Dictionary<string, object>>()
                                    .Select(k =>
                                        T1(
                                            "n",
                                            S(k, "name"),
                                            "nr",
                                            S(k, "nr"),
                                            "u",
                                            S(k, "unter"),
                                            "t",
                                            L(k, "absaetze").Select(x => x as string).Where(x => x != null).ToArray()
                                        )
                                    )
                                    .ToArray()
                            );
                        })
                        .ToArray()
            );
        }

        bool AnIst(string id)
        {
            try
            {
                return GearZustand.Lesen(O).Angeschaltet(Mods()).Contains(id);
            }
            catch (HinweisFehler)
            {
                return false;
            }
        }

        object ChronikSichern(Dictionary<string, object> d)
        {
            var o = O;
            var b = Chronikbuch.Lesen(o).FirstOrDefault(x => x.Held == S(d, "held") && x.Klasse == S(d, "klasse"))
                ?? throw new HinweisFehler(T.X("Diese Chronik gibt es nicht mehr.", "This chronicle no longer exists."));
            var z = DateiFragen(
                T.X("Chronik als Datei sichern", "Save the chronicle as a file"),
                T.X("Webseite", "Web page") + "|*.html",
                Chronikbuch.Dateiname(b)
            );
            if (z == null)
                return null;
            Chronikbuch.Schreiben(o, b, z);
            return Path.GetFileName(z);
        }

        object Protokolle()
        {
            var o = O;
            string Lies(string n)
            {
                var p = Path.Combine(o, n);
                if (!File.Exists(p))
                    return null;
                using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long max = 6L << 20;
                    if (f.Length > max)
                        f.Position = f.Length - max;
                    using (var s = new StreamReader(f, Encoding.UTF8))
                        return s.ReadToEnd();
                }
            }
            var l = new List<object>();
            foreach (var n in new[] { "SacredBild.log", "SacredGear.log", @"mods\gear_mods.json" })
            {
                var t = Lies(n);
                if (!string.IsNullOrWhiteSpace(t))
                    l.Add(T1("name", Path.GetFileName(n), "text", t));
            }
            return T1(
                "dateien",
                l.ToArray(),
                "zeit",
                File.Exists(Path.Combine(o, "SacredBild.log"))
                    ? (object)Ms(File.GetLastWriteTimeUtc(Path.Combine(o, "SacredBild.log")))
                    : null,
                "inhalt",
                Bericht.Vorschau(o).Select(x => x.Key).ToArray()
            );
        }

        void KarteAus()
        {
            var k = karte;
            karte = null;
            k?.Dispose();
        }

        object Karte1()
        {
            var l = Heimnetz.Adressen();
            if (kartennetz == null || l.All(x => !x.Ip.Equals(kartennetz)))
                kartennetz = l.FirstOrDefault()?.Ip;
            var k = karte;
            bool mod = Spiel.Ordner(Spielordner) && File.Exists(Path.Combine(Spielordner, "mods", "ancaria-handykarte", "mod.lua"));
            return T1(
                "an",
                k != null,
                "adresse",
                k?.Adresse,
                "qr",
                k == null ? null : Punkte(QrCode.Erzeuge(k.Adresse)),
                "held",
                k?.Held,
                "verbunden",
                k?.SpielVerbunden == true,
                "handys",
                k?.Handys ?? 0,
                "mod",
                mod,
                "modan",
                mod && AnIst("ancaria-handykarte"),
                "fehler",
                kartenfehler,
                "vpn",
                Heimnetz.VpnAktiv(),
                "netz",
                kartennetz?.ToString(),
                "netze",
                l.Select(x => T1("ip", x.Ip.ToString(), "n", x.Name)).ToArray()
            );
        }

        static object Punkte(bool[,] q)
        {
            int n = q.GetLength(0);
            var s = new StringBuilder();
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                if (!q[x, y])
                    continue;
                int von = x;
                while (x + 1 < n && q[x + 1, y])
                    x++;
                s.Append("M" + (von + 4) + " " + (y + 4) + "h" + (x - von + 1) + "v1h-" + (x - von + 1) + "z");
            }
            return T1("n", n + 8, "p", s.ToString());
        }

        object KarteStarten(Dictionary<string, object> d)
        {
            KarteAus();
            kartenfehler = null;
            var o = O;
            if (S(d, "ip") is string ip && IPAddress.TryParse(ip, out var w) && Heimnetz.Adressen().Any(x => x.Ip.Equals(w)))
                kartennetz = w;
            Karte1();
            var netz =
                Environment.GetEnvironmentVariable("ANCARIA_KARTE_NUR_HIER") == "1"
                    ? IPAddress.Loopback
                    : kartennetz
                        ?? throw new HinweisFehler(
                            T.X(
                                "Dieser PC ist gerade mit keinem Heimnetz verbunden.",
                                "This PC is not connected to a home network right now."
                            )
                        );
            var s = new KartenServer(o, netz);
            try
            {
                s.Starte();
                karte = s;
            }
            catch (Exception e)
            {
                s.Dispose();
                kartenfehler = T.X("Die Karte ließ sich nicht starten: ", "The map could not be started: ") + e.Message;
            }
            return Karte1();
        }
    }
}
