using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Rettung;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        public Action<string> Fenster = w => { };

        void Programmwerkzeuge()
        {
            werkzeuge["einst"] = d => Einst1();
            werkzeuge["buchneu"] = d => Gang(T.X("Einen Moment …", "One moment …"), Selbsterneuern, false);
            werkzeuge["sprache"] = Sprachwechsel;
            sprachwechsel.Add(() =>
            {
                NetzVergessen();
                netzwarum = null;
                gesucht = false;
            });
            werkzeuge["einstsetzen"] = d =>
            {
                var f = S(d, "feld");
                var w = d["wert"];
                if (f == "beimstart" || f == "gleichan")
                {
                    Einstellung.Aendern(y =>
                    {
                        if (f == "beimstart")
                            y.BeimStart = (bool)w;
                        else
                            y.GleichAn = (bool)w;
                    });
                    return Einst1();
                }
                if (f == "vierGb")
                {
                    Vorsorge.VierGbSetzen(O, (bool)w);
                    Merken("nicht_speicher", !(bool)w);
                    return Einst1();
                }
                if (f == "zeiger")
                {
                    Vorsorge.ZeigerSetzen(O, (bool)w);
                    Merken("nicht_zeiger", !(bool)w);
                    return Einst1();
                }
                if (!new[] { "vorsorge", "film", "sichern", "blaettern", "freibuch", "nachstart" }.Contains(f))
                    throw new HinweisFehler("?");
                Merken(f, w);
                return Einst1();
            };
            werkzeuge["beheben"] = d =>
            {
                var was = S(d, "was");
                var l = Vorsorge.Offen(O);
                foreach (var x in l.Where(x => was == null || x == was))
                {
                    Merken("seit_" + x, Ms(DateTime.UtcNow));
                    Vorsorge.Beheben(O, x);
                }
                return Vorsorge1();
            };
        }

        static void Merken(string feld, object wert)
        {
            var g = Gemerkt.Lesen();
            g.Programm[feld] = wert;
            g.Schreiben();
        }

        object Einst1()
        {
            var g = Gemerkt.Lesen();
            var e = Einstellung.Lesen();
            bool da = Spiel.Ordner(Spielordner);
            return T1(
                "beimstart",
                e.BeimStart,
                "gleichan",
                e.GleichAn,
                "vorsorge",
                g.Ja("vorsorge", true),
                "film",
                g.Ja("film", false),
                "sichern",
                g.Ja("sichern", true),
                "blaettern",
                g.Ja("blaettern", true),
                "freibuch",
                g.Ja("freibuch", true),
                "nachstart",
                g.Wort("nachstart", "offen"),
                "vierGb",
                da ? Vorsorge.VierGb(Spielordner) : null,
                "zeiger",
                da ? Vorsorge.ZeigerVomSpiel(Spielordner) : null,
                "laeuft",
                da && Spiel.Laeuft(Spielordner),
                "spiel",
                da ? Spielordner : null,
                "fassung",
                typeof(Buchdienst).Assembly.GetName().Version.ToString(3),
                "sicherungen",
                Sicherungen.Ordner
            );
        }

        object Vorsorge1()
        {
            var o = O;
            int? frei = null;
            var p = Path.Combine(o, "SacredBild.log");
            if (File.Exists(p))
                try
                {
                    using (
                        var s = new StreamReader(
                            new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete),
                            Encoding.UTF8
                        )
                    )
                        foreach (Match m in Regex.Matches(s.ReadToEnd(), @"largest free (\d+) MB"))
                        {
                            int n = int.Parse(m.Groups[1].Value);
                            if (frei == null || n < frei)
                                frei = n;
                        }
                }
                catch (IOException) { }
            Spiellauf x = null;
            try
            {
                if (Merkzettel.Lesen().Laeufe.TryGetValue(Gemerkt.Schluessel(o), out var l))
                    x = l.LastOrDefault();
            }
            catch (Exception e) when (e is IOException || e is HinweisFehler) { }
            object seit = null;
            Gemerkt.Lesen().Programm?.TryGetValue("seit_speicher", out seit);
            return T1(
                "seit",
                seit,
                "offen",
                Offenes(o, Gemerkt.Lesen()).ToArray(),
                "frei",
                frei,
                "selbst",
                Gemerkt.Lesen().Ja("vorsorge", true),
                "start",
                x == null ? null : (object)Ms(x.Start),
                "ende",
                x?.Ende == null ? null : (object)Ms(x.Ende.Value),
                "gut",
                x?.Gut
            );
        }

        static List<string> Offenes(string o, Gemerkt g)
        {
            var so = Startzettel.Lesen(o).So;
            return Vorsorge.Offen(o).Where(x => !g.Ja("nicht_" + x, false) && !so.Contains(x)).ToList();
        }

        void VorsorgeVorStart(string o, Gemerkt g)
        {
            if (Reborn.An(o) && Vorsorge.VierGb(o) == false && (!g.Ja("vorsorge", true) || !Offenes(o, g).Contains("speicher")))
                Nachricht(
                    T1(
                        "ereignis",
                        "hinweis",
                        "text",
                        T.X(
                            "Sacred ReBorn HD braucht 4 GB Speicher, sonst stürzt Sacred beim ersten Start ab. Du hast das unter Einstellungen ausgeschaltet.",
                            "Sacred ReBorn HD needs 4 GB of memory, or Sacred crashes on the first start. You switched that off under Settings."
                        )
                    )
                );
            if (!g.Ja("vorsorge", true))
                return;
            var fertig = new List<string>();
            foreach (var x in Offenes(o, g))
                try
                {
                    g.Programm["seit_" + x] = Ms(DateTime.UtcNow);
                    g.Schreiben();
                    Vorsorge.Beheben(o, x);
                    fertig.Add(
                        x == "speicher" ? T.X("Sacred darf jetzt 4 GB Speicher nutzen", "Sacred may now use 4 GB of memory")
                        : x == "farben" ? T.X("Sacred startet mit vollen Farben", "Sacred starts with full colors")
                        : T.X("der Mauszeiger kommt wieder vom Spiel", "the game draws its own mouse pointer again")
                    );
                }
                catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
                {
                    Nachricht(T1("ereignis", "hinweis", "text", e.Message));
                }
            if (fertig.Count > 0)
                Nachricht(
                    T1(
                        "ereignis",
                        "start",
                        "text",
                        T.X("Vorher behoben: ", "Fixed first: ") + string.Join(T.X(" und ", " and "), fertig) + "."
                    )
                );
        }
    }
}
