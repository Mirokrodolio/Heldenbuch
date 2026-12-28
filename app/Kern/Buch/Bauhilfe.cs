using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Baukasten;
using Ancaria.Kern.Karte;
using Ancaria.Kern.Startzentrale;
using Ancaria.Kern.Werkbank;
using Bkspiel = Ancaria.Kern.Baukasten.Spiel;
using Ort = Ancaria.Kern.Baukasten.Ort;
using Spiel = Ancaria.Kern.Startzentrale.Spiel;
using Spieldaten = Ancaria.Kern.Baukasten.Spieldaten;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        static readonly (string Schluessel, int X, int Y)[] Gegenden =
        {
            ("CITY_SCHOENBLICK_1", 3376, 2670),
            ("CITY_SILBERBACH_2", 3120, 2774),
            ("CITY_VALLUM_3", 2650, 3170),
            ("CITY_ZWINGFESTE_3", 3007, 3386),
            ("CITY_FLORENTINA_4", 2199, 3249),
            ("CITY_DRACO_5", 2004, 3492),
            ("CITY_MASCARELL_6", 1636, 3557),
            ("CITY_FEENBACH_7", 1879, 3142),
            ("CITY_BIBERINGEN_8", 1390, 2801),
            ("CITY_SCHIEFERSAL_9", 1425, 2428),
            ("CITY_KLOSTERFESTE_9", 1450, 1729),
            ("CITY_FROSTGARD_9", 994, 1762),
            ("CITY_KRAEHENFELS_10", 1847, 2522),
            ("CITY_AUENHOFEN_110", 2222, 2427),
            ("CITY_WOLVENTAL_111", 1670, 2088),
            ("CITY_HOHENMUT_12_13_14", 2423, 1999),
            ("CITY_RECKENDORF_15", 2747, 2511),
            ("CITY_HECKENHEIM_16", 3038, 2214),
            ("CITY_HOHENWALL_18", 2829, 1829),
            ("CITY_TORFFINGEN_19", 3393, 1566),
            ("CITY_ZHURAG_19", 2976, 1215),
            ("CITY_VERAGNAR", 3607, 1347),
            ("CITY_FINSTERWINKEL_20", 3913, 1601),
            ("CITY_DRAKENSCHANZE_21", 3766, 2027),
            ("CITY_MOORBRUCH_22", 4330, 1946),
            ("CITY_STERNENTAL_23", 4114, 2592),
            ("CITY_SHADDAR", 4762, 2549),
            ("CITY_OASE_24", 3443, 3373),
            ("CITY_NORMADNUR_24", 3145, 4101),
            ("CITY_KHORADNUR_24", 3649, 3629),
            ("CITY_JADAR_24", 3761, 3544),
            ("CITY_KAHARI_24", 3864, 3047),
            ("CITY_NOCDRACO_25", 1784, 4258),
            ("CITY_URKUK01", 2582, 4438),
            ("CITY_TYRFASUL", 1299, 3378),
            ("CITY_TYR_HADDAR", 731, 3175),
            ("LOC_DRYAD", 2429, 597),
            ("CITY_DRY", 2046, 684),
            ("LOC_ZWERGENRUINE", 2000, 1256),
            ("LOC_PILZWALD", 1190, 1150),
            ("CITY_GER", 523, 823),
            ("LOC_NUKNUK", 485, 1195),
            ("LOC_VULKAN", 2607, 4923),
            ("LOC_KRABBE", 3028, 5101),
            ("LOC_PIRAT", 3149, 4591),
            ("LOC_GRAD", 650, 500),
            ("LOC_SHADDAR", 1251, 364),
            ("LOC_TAL", 600, 2264),
            ("CITY_PUR", 1101, 800),
            ("CITY_END", 314, 1864),
            ("LOC_SPUK", 314, 2426),
        };

        static readonly string[] Grossorte =
        {
            "CITY_SCHOENBLICK_1",
            "CITY_VALLUM_3",
            "CITY_HOHENMUT_12_13_14",
            "CITY_STERNENTAL_23",
            "CITY_MASCARELL_6",
            "CITY_KLOSTERFESTE_9",
            "CITY_KHORADNUR_24",
            "CITY_SHADDAR",
            "CITY_BIBERINGEN_8",
            "CITY_ZHURAG_19",
            "CITY_URKUK01",
            "CITY_NOCDRACO_25",
            "CITY_TYR_HADDAR",
            "LOC_DRYAD",
            "CITY_PUR",
            "CITY_END",
            "LOC_PIRAT",
            "CITY_DRAKENSCHANZE_21",
            "CITY_ZWINGFESTE_3",
            "CITY_FROSTGARD_9",
            "CITY_NORMADNUR_24",
            "CITY_HECKENHEIM_16",
        };
        Boden bauboden;
        string baubodenOrt;

        Boden Bauboden()
        {
            lock (bausperre)
            {
                if (!Spieldaten.IstSpielordner(Spielordner))
                    return null;
                var o = O;
                if (baubodenOrt != o)
                {
                    bauboden = new Boden(o);
                    baubodenOrt = o;
                }
                return bauboden;
            }
        }

        object Bauentwurf(Dictionary<string, object> d)
        {
            var p = Path.Combine(Path.GetDirectoryName(Bauer.Ziel.TrimEnd('\\')), "baukasten-entwurf.json");
            try
            {
                if (B(d, "weg"))
                {
                    if (File.Exists(p))
                        File.Delete(p);
                    return null;
                }
                if (d.TryGetValue("entwurf", out var e) && e is Dictionary<string, object> n)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(p));
                    Dateien.Schreiben(p, Js.Schreiben(n));
                    return null;
                }
                if (!File.Exists(p))
                    return null;
                var r = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 40000000 }.Deserialize<
                    Dictionary<string, object>
                >(File.ReadAllText(p));
                return Vorlagen.Alle().Any(v => v.Id == S(r, "vorlage"))
                    ? T1(
                        "vorlage",
                        S(r, "vorlage"),
                        "werte",
                        Werte1(Werte2(r, out _)),
                        "ordner",
                        S(r, "ordner") is string o && o != "" && Directory.Exists(o) ? o : null,
                        "deutsch",
                        B(r, "deutsch")
                    )
                    : null;
            }
            catch (Exception x)
                when (x is IOException || x is UnauthorizedAccessException || x is ArgumentException || x is InvalidOperationException)
            {
                return null;
            }
        }

        Weltkarte baukarte;
        string baukarteOrt;
        List<(string Name, int X, int Y)> bauorte;
        string bauorteOrt;
        long baunummer;

        Weltkarte Baukarte()
        {
            lock (bausperre)
            {
                var o = O;
                if (baukarteOrt != o)
                {
                    baukarte?.Dispose();
                    baukarte = null;
                    baukarte = new Weltkarte(o);
                    baukarteOrt = o;
                }
                return baukarte;
            }
        }

        List<(string Name, int X, int Y)> Bauorte()
        {
            var d = Baudaten();
            if (d == null)
                return new List<(string, int, int)>();
            var k = Spielordner + "|" + T.Deutsch;
            if (bauorteOrt == k)
                return bauorte;
            var texte = new Dictionary<uint, string>();
            foreach (var t in d.Texte)
                texte[t.Schluessel] = t.Text;
            bauorte = Gegenden
                .Select(g => (Name: texte.TryGetValue(Spieldaten.Schluessel(g.Schluessel), out var n) ? n.Trim() : "", g.X, g.Y))
                .Where(g => g.Name != "")
                .OrderBy(g => g.Name, StringComparer.CurrentCulture)
                .ToList();
            bauorteOrt = k;
            return bauorte;
        }

        string Ortsname(Ort o)
        {
            if (o.Ebene != 0)
                return T.X("Unter der Erde oder im Haus, Ebene ", "Underground or indoors, layer ") + o.Ebene;
            int x = (int)(o.X / Ort.Feld),
                y = (int)(o.Y / Ort.Feld);
            double Weit((string Name, int X, int Y) g) => Math.Sqrt(Math.Pow(g.X - x, 2) + Math.Pow(g.Y - y, 2));
            var l = Bauorte();
            if (l.Count == 0)
                return T.X("Kartenfeld ", "Map tile ") + x + ", " + y;
            var n = l.OrderBy(Weit).First();
            if (Weit(n) < 180)
                return T.X("Bei ", "Near ") + n.Name;
            double r = (x - n.X) - (y - n.Y),
                u = (x - n.X) + (y - n.Y);
            var w = (int)Math.Round(Math.Atan2(u, r) / (Math.PI / 4));
            w = (w + 8) % 8;
            return new[]
                {
                    T.X("Östlich", "East"),
                    T.X("Südöstlich", "South-east"),
                    T.X("Südlich", "South"),
                    T.X("Südwestlich", "South-west"),
                    T.X("Westlich", "West"),
                    T.X("Nordwestlich", "North-west"),
                    T.X("Nördlich", "North"),
                    T.X("Nordöstlich", "North-east"),
                }[w]
                + T.X(" von ", " of ")
                + n.Name;
        }

        void Bauhilfen()
        {
            werkzeuge["baukarte"] = d =>
            {
                byte[] b;
                try
                {
                    b = Baukarte().Hole("spiel", Z(d, "s", 0), Z(d, "x", 0), Z(d, "y", 0));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                {
                    throw new HinweisFehler(
                        T.X("Die Karte ließ sich nicht aus deinem Spiel lesen: ", "The map could not be read from your game: ") + e.Message,
                        e
                    );
                }
                return b == null ? null : "data:image/jpeg;base64," + Convert.ToBase64String(b);
            };
            werkzeuge["bauorte"] = d =>
            {
                var gross = Grossorte
                    .Select(k => Array.FindIndex(Gegenden, g => g.Schluessel == k))
                    .Select(i => (Gegenden[i].X, Gegenden[i].Y))
                    .ToList();
                return Bauorte()
                    .Select(g =>
                    {
                        int r = gross.IndexOf((g.X, g.Y));
                        return T1("n", g.Name, "x", g.X, "y", g.Y, "r", r < 0 ? 99 : r);
                    })
                    .ToArray();
            };

            werkzeuge["bauboden"] = d =>
            {
                try
                {
                    var z = Bauboden()?.Sektor(Z(d, "x", -1), Z(d, "y", -1));
                    return z == null ? null : new string(z.Select(b => (char)('0' + b)).ToArray());
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                {
                    return null;
                }
            };
            werkzeuge["bauplatz"] = d =>
            {
                int x = Z(d, "x", 0),
                    y = Z(d, "y", 0),
                    nx = x,
                    ny = y;
                try
                {
                    var b = Bauboden();
                    if (b == null)
                        return T1("x", x, "y", y, "was", 0, "frei", true);
                    int was = b.Was(x, y);
                    bool frei = b.Naechstes(x, y, Math.Max(1, Math.Min(160, Z(d, "weit", 12))), out nx, out ny);
                    return T1("x", nx, "y", ny, "was", was, "frei", frei);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                {
                    return T1("x", x, "y", y, "was", 0, "frei", true);
                }
            };

            werkzeuge["bauuntauglich"] = d =>
            {
                var s = Baudaten();
                return s == null
                    ? new int[0]
                    : L(d, "ids")
                        .Select(Convert.ToInt32)
                        .Where(i => s.Gegenstand(i) == null || s.Setteil(i) || s.Satz(i) == null || !Eigenstueck.Tragbar(s.Satz(i)[5]))
                        .ToArray();
            };
            werkzeuge["bauplatzname"] = d =>
            {
                var o = Ort.Lies(S(d, "ort") ?? "");
                if (o == null)
                    return "";
                var n = Ortsname(o);
                return n.Length > 30 ? n.Substring(0, 30) : n;
            };
            werkzeuge["bauentwurf"] = Bauentwurf;
            werkzeuge["baubeispiel"] = d => Gang(T.X("Die Spieldaten werden gelesen …", "Reading the game's data …"), g =>
                {
                    Baudaten();
                    var b = Beispiel.Alle().First(x => x.Id == S(d, "id"));
                    var f = Bauer.Vorlage(b.Vorlage).Felder;
                    if (f.Any(x => x.Id == "taste"))
                        b.Werte["taste"] = Bauer.FreieTaste(b.Werte["taste"], Bauer.Ziel, Spielordner);
                    return Werte1(b.Werte);
                });
            werkzeuge["bauprobe"] = Bauprobe;
        }

        static readonly string[] Neuanfang = { "haendler", "gespraech", "boss", "quest", Platzvorlage.Id };

        object Bauprobe(Dictionary<string, object> d)
        {
            var o = O;
            var b = Bauordner(d) ?? throw new HinweisFehler("?");
            var id = Path.GetFileName(b);
            var pr = Bauer.Lies(b) ?? throw new HinweisFehler("?");
            bool laeuft = Spiel.Laeuft(o);
            var ziel = Path.Combine(o, "mods", id);
            bool Bin() => Directory.Exists(Path.Combine(ziel, "bin"));
            bool neu = !Directory.Exists(ziel);
            string Abdruck() =>
                !Bin()
                    ? ""
                    : string.Join(
                        "|",
                        Directory
                            .GetFiles(Path.Combine(ziel, "bin"), "*", SearchOption.AllDirectories)
                            .Concat(Directory.GetFiles(Path.Combine(ziel, "scripts"), "*", SearchOption.AllDirectories))
                            .OrderBy(x => x, StringComparer.Ordinal)
                            .Select(x => Spieldaten.Crc32(File.ReadAllBytes(x)))
                    );
            var vorher = Abdruck();
            Bauweg(() => Bkspiel.Kopiere(b, o));
            bool buch = vorher != Abdruck();
            long nr = Math.Max(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), baunummer + 1);
            baunummer = nr;
            long zeit = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var schritt = S(d, "schritt");
            Ort ort = null;
            if (pr.Vorlage == "quest")
            {
                var probe = Path.Combine(ziel, "probe.json");
                if (!string.IsNullOrEmpty(schritt))
                    Dateien.Schreiben(probe, Js.Schreiben(T1("step", schritt, "number", nr, "time", zeit)));
                else if (File.Exists(probe))
                    File.Delete(probe);
            }
            else if (pr.Vorlage == "gegenstand")
                Dateien.Schreiben(Path.Combine(ziel, "probe.json"), Js.Schreiben(T1("number", nr, "time", zeit)));
            else
                ort = Ort.Lies(pr.Werte["ort"])
                    ?? (
                        pr.Werte.Listen.TryGetValue("orte", out var l) && l.Count > 0 && l[0].TryGetValue("ort", out var s)
                            ? Ort.Lies(s)
                            : null
                    )
                    ?? Platzvorlage.Anfang(pr.Werte);

            if (Neuanfang.Contains(pr.Vorlage))
                Dateien.Schreiben(Path.Combine(ziel, "frisch.json"), Js.Schreiben(T1("time", zeit)));
            var helfer = Path.Combine(o, "mods", Beobachter.HelferId);
            if (
                !laeuft
                && (
                    !File.Exists(Path.Combine(helfer, "mod.lua"))
                    || !AnIst(Beobachter.HelferId)
                    || ModListe.Vergleiche(Beigelegt(Beobachter.HelferId)?.Version ?? "0", ModListe.Einer(helfer).Version) > 0
                )
                && Beigelegt(Beobachter.HelferId) != null
            )
                Beilegen(Beobachter.HelferId);
            bool hilft = File.Exists(Path.Combine(helfer, "mod.lua")) && AnIst(Beobachter.HelferId);
            if (hilft)
                Dateien.Schreiben(
                    Path.Combine(helfer, "auftrag.json"),
                    Js.Schreiben(
                        T1(
                            "nr",
                            nr.ToString(),
                            "id",
                            id,
                            "ort",
                            ort == null ? new int[0] : new[] { ort.X, ort.Y, ort.Ebene },
                            "zeit",
                            zeit,
                            "start",
                            !laeuft
                        )
                    )
                );
            if (laeuft)
                return T1(
                    "laeuft",
                    true,
                    "stand",
                    Baustand(b),
                    "t",
                    neu
                            ? T.X(
                                "Dieser Mod ist neu. Das Spiel sieht ihn erst nach einem Neustart.",
                                "This mod is new. The game sees it after a restart."
                            )
                        : !hilft
                            ? T.X(
                                "Drück im Spiel F11 und schalte den Mod aus und wieder an.",
                                "Press F11 in the game and switch the mod off and on."
                            )
                        : File.Exists(Path.Combine(ziel, "overlay.txt")) && pr.Vorlage == "text"
                            ? T.X(
                                "Neu geladen. Lange Texte gelten erst nach einem Neustart des Spiels.",
                                "Reloaded. Long texts apply after a restart of the game."
                            )
                        : buch
                            ? T.X(
                                "Neu geladen. Neue Texte im Questbuch gelten erst nach einem Neustart des Spiels.",
                                "Reloaded. New texts in the quest book apply after a restart of the game."
                            )
                        : T.X("Neu geladen. Schau ins Spiel.", "Reloaded. Look at the game.")
                );
            var z = GearZustand.Lesen(o);
            var alle = ModListe.VomSpiel(o);
            var an = z.Angeschaltet(alle);
            if (an.Add(id))
            {
                z.Setzen(alle, ModListe.MitBedarf(an, alle.Where(x => !x.Kaputt)));
                z.Schreiben(o);
            }
            if (Environment.GetEnvironmentVariable("ANCARIA_OHNE_START") == "1")
                return T1("laeuft", false, "stand", Baustand(b), "t", "Nur geprüft, nicht gestartet.");

            void Zettelweg()
            {
                foreach (
                    var x in new[]
                    {
                        Path.Combine(ziel, "probe.json"),
                        Path.Combine(ziel, "frisch.json"),
                        Path.Combine(helfer, "auftrag.json"),
                    }
                )
                    try
                    {
                        File.Delete(x);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
            object w;
            try
            {
                w = Start(
                    T1(
                        "weise",
                        "jetzt",
                        "stand",
                        Z(d, "stand", -1),
                        "quests",
                        new object[0],
                        "gerichtet",
                        true,
                        "ohnesichern",
                        B(d, "ohnesichern")
                    )
                );
            }
            catch
            {
                Zettelweg();
                throw;
            }
            if (w is IDictionary<string, object> f && f.ContainsKey("frage"))
            {
                Zettelweg();
                return w;
            }
            return T1("laeuft", false, "mods", w, "stand", Baustand(b));
        }
    }
}
