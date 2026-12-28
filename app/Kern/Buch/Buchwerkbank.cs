using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;
using Ancaria.Kern.Werkbank;
using Stufe = Ancaria.Kern.Werkbank.Stufe;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        Beobachter live;
        string liveordner;
        readonly object livesperre = new object();
        ModPaket teilpaket;
        Ausgabe teilfertig;
        string teilordner,
            teilziel;
        bool teilersetzen;

        static string[][] Fremde() =>
            new[]
            {
                new[]
                {
                    "Gear Mod Manager",
                    T.X(
                        "Baut Mods ein, aktualisiert und sortiert sie. Liest dieselben Mod-Listen wie dieses Buch. Englisch.",
                        "Installs, updates and sorts mods. Reads the same mod lists as this book."
                    ),
                    ModTexte.Verwalter,
                    T.X("von kirides, auf GitHub", "by kirides, on GitHub"),
                },
                new[]
                {
                    T.X("Karteneditor W77", "Map editor W77"),
                    T.X(
                        "Gelände, Nebenquests, Gegenstände und Personen in einem Fenster. Englisch. Vorsicht: Beim Einbauen ersetzt er Spieldateien und ändert die sacred.exe. Nur mit einer Kopie des Spiels benutzen.",
                        "Terrain, side quests, items and people in one window. Careful: installing replaces game files and changes sacred.exe. Only use it with a copy of the game."
                    ),
                    "https://www.reddit.com/comments/1ym9th5",
                    T.X("vorgestellt von InquisitorOverhauls, auf Reddit", "shown by InquisitorOverhauls, on Reddit"),
                },
                new[]
                {
                    "Name Editor",
                    T.X(
                        "Heldennamen mit Farben und kleinen Bildern. Ein Mod mit Fenster im Spiel. Englisch.",
                        "Hero names with colors and little pictures. A mod with a window in the game."
                    ),
                    ModTexte.Mods + "/blob/main/docs/mods/name-editor.md",
                    T.X("von kirides, auf GitHub", "by kirides, on GitHub"),
                },
                new[]
                {
                    T.X("Eigene Klassen", "Custom classes"),
                    T.X(
                        "Klassen sind kleine Textdateien. Die Seite erklärt den Aufbau. Den dort erwähnten Klassen-Editor haben wir nirgends zum Herunterladen gefunden (Dezember 2026).",
                        "Classes are small text files. The page explains how they are built. We could not find the class editor it mentions anywhere for download (December 2026)."
                    ),
                    ModTexte.Mods + "/blob/main/docs/mods/custom-classes.md",
                    T.X("von kirides, auf GitHub", "by kirides, on GitHub"),
                },
                new[]
                {
                    "open-grn-converter",
                    T.X(
                        "Macht aus Sacred-Modellen (GRN) Dateien für Blender und zurück. Laut Autor ein Versuch. Ob das Spiel veränderte Modelle lädt, haben wir nicht geprüft. Englisch.",
                        "Turns Sacred models (GRN) into files for Blender and back. An experiment, says its author. We have not checked whether the game loads changed models."
                    ),
                    "https://github.com/karolak6612/open-grn-converter",
                    T.X("von karolak6612, auf GitHub", "by karolak6612, on GitHub"),
                },
            };

        static string Webseite(string name)
        {
            var o = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 7 && o != null; i++)
            {
                var d = Path.Combine(o, "web", name, "index.html");
                if (File.Exists(d))
                    return d;
                o = Path.GetDirectoryName(o.TrimEnd('\\'));
            }
            return null;
        }

        static ModInfo Beigelegt(string id)
        {
            var q = ModEinbau.Quelle();
            return q == null ? null : ModListe.Lesen(q).FirstOrDefault(m => m.Id == id && !m.Kaputt);
        }

        void Beilegen(string id)
        {
            var o = O;
            var m = Beigelegt(id)
                ?? throw new HinweisFehler(
                    T.X(
                        "Dieser Mod liegt dem Programm nicht bei. Entpack die ZIP-Datei des Programms noch einmal.",
                        "This mod does not come with the program. Unzip the program's ZIP file again."
                    )
                );
            Spiel.MussAusSein(o);
            var an = GearZustand.Lesen(o).Angeschaltet(ModListe.VomSpiel(o));
            ModEinbau.Einbauen(o, m);
            an.Add(id);
            var d = ModListe.VomSpiel(o);
            var z = GearZustand.Lesen(o);
            z.Setzen(d, ModListe.MitBedarf(an, d.Where(x => !x.Kaputt)));
            z.Schreiben(o);
        }

        void Werkbankwerkzeuge()
        {
            var netz = new[] { "kochbuch", "baustelle", "nachschlagewerk", "karte" };
            aufraeumen.Add(() => live = null);
            werkzeuge["werkbank"] = d =>
            {
                var hier = Spiel.Ordner(Spielordner) ? Mods().FirstOrDefault(m => m.Id == "ancaria-lupe" && !m.Kaputt) : null;
                return T1(
                    "netz",
                    netz.Where(n => Webseite(n) != null).ToArray(),
                    "lupe",
                    hier != null
                        ? AnIst("ancaria-lupe")
                            ? "an"
                            : "aus"
                        : Beigelegt("ancaria-lupe") != null
                            ? "bei"
                            : "",
                    "fremde",
                    Fremde().Select(x => T1("n", x[0], "t", x[1], "w", x[2], "von", x[3])).ToArray()
                );
            };
            werkzeuge["webseite"] = d =>
            {
                var n = S(d, "name");
                var p = netz.Contains(n) ? Webseite(n) : null;
                if (p == null)
                    throw new HinweisFehler(T.X("Diese Seite liegt dem Programm nicht bei.", "This page does not come with the program."));
                Oeffnen(p);
                return null;
            };
            werkzeuge["fremdseite"] = d =>
            {
                var l = Fremde();
                int i = Z(d, "nr", -1);
                return i >= 0 && i < l.Length ? Hinaus(l[i][2], false) : null;
            };
            werkzeuge["beilegen"] = d =>
            {
                var id = S(d, "id");
                if (id != "ancaria-lupe" && id != Beobachter.HelferId)
                    throw new HinweisFehler("?");
                return Gang(T.X("Wird eingebaut …", "Installing …"), g =>
                {
                    Beilegen(id);
                    return ModListe1();
                });
            };
            werkzeuge["bastelmods"] = d =>
            {
                var l = new List<string>();
                void Dazu(string p)
                {
                    if (p != null && File.Exists(Path.Combine(p, "mod.lua")) && !l.Any(x => Dateien.Gleich(x, p)))
                        l.Add(p);
                }
                foreach (var x in WerkbankMerkzettel.Lesen().Mods)
                    Dazu(x.Ordner);
                foreach (var m in Mods())
                    if (!m.Kaputt && !m.Id.StartsWith("ancaria-") && ModTexte.Name(m.Id) == null && !m.Test)
                        Dazu(m.Pfad);
                return l.Take(12)
                    .Select(p =>
                    {
                        var m = ModListe.Einer(p);
                        return T1("ordner", p, "n", m.Name, "v", m.Kaputt ? "" : m.Version);
                    })
                    .ToArray();
            };
            werkzeuge["bastelordner"] = d =>
            {
                var p = S(d, "pfad");
                if (p == null)
                    p = DateiFragen(T.X("Zeig mir die mod.lua deines Mods", "Show me the mod.lua of your mod"), "mod.lua|mod.lua", null);
                if (p == null)
                    return null;
                p = Directory.Exists(p) ? p : Path.GetDirectoryName(p);
                if (!File.Exists(Path.Combine(p, "mod.lua")))
                    throw new HinweisFehler(T.X("In diesem Ordner liegt keine mod.lua.", "There is no mod.lua in this folder."));
                return p;
            };
            werkzeuge["live"] = d =>
            {
                var p = Bastel(d);
                var o = O;
                lock (livesperre)
                {
                    live = new Beobachter(p, o);
                    liveordner = p;
                }
                WerkbankMerkzettel.Lesen().Benutzt(p);
                return Livestand();
            };
            werkzeuge["livetakt"] = d => Livestand();
            werkzeuge["liveende"] = d =>
            {
                lock (livesperre)
                    live = null;
                return null;
            };
            werkzeuge["liveschalter"] = d =>
            {
                var b = live ?? throw new HinweisFehler("?");
                bool an = B(d, "an");
                switch (S(d, "was"))
                {
                    case "kopieren":
                        b.Einspielen = an;
                        break;
                    case "laden":
                        if (an && !b.HelferDa)
                            return T1(
                                "helfer",
                                Beigelegt(Beobachter.HelferId) == null ? "fehlt"
                                    : Spiel.Laeuft(b.Spielordner) ? "laeuft"
                                    : "bei"
                            );
                        b.NeuLaden = an;
                        if (an && b.Laeuft && !b.HelferLaeuft)
                            return T1("helfer", "aus");
                        break;
                    case "fenster":
                        Beobachter.FensterSofortSetzen(b.Spielordner, an);
                        break;
                }
                return Livestand();
            };
            werkzeuge["livean"] = d =>
            {
                var b = live ?? throw new HinweisFehler("?");
                var o = O;
                Spiel.MussAusSein(o);
                var l = ModListe.VomSpiel(o);
                var z = GearZustand.Lesen(o);
                var an = z.Angeschaltet(l);
                if (an.Add(b.Id))
                {
                    z.Setzen(l, ModListe.MitBedarf(an, l.Where(x => !x.Kaputt)));
                    z.Schreiben(o);
                }
                return null;
            };
            werkzeuge["liveauf"] = d =>
            {
                var o = liveordner;
                if (o == null)
                    return null;
                var datei = S(d, "datei");
                var p = o;
                if (!string.IsNullOrEmpty(datei))
                    try
                    {
                        var q = Path.GetDirectoryName(Path.GetFullPath(Path.Combine(o, datei.Replace('/', '\\'))));
                        if (Directory.Exists(q) && (q + "\\").StartsWith(o.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                            p = q;
                    }
                    catch (Exception e) when (e is ArgumentException || e is NotSupportedException) { }
                Oeffnen(p);
                return null;
            };

            werkzeuge["teilen"] = d =>
            {
                var p = S(d, "ordner") != null ? Bastel(d) : teilordner ?? throw new HinweisFehler("?");
                if (p != teilordner)
                {
                    teilordner = p;
                    teilersetzen = false;
                    teilziel = WerkbankMerkzettel.Lesen().ZielFuer(p);
                }
                teilfertig = null;
                if (d.ContainsKey("ersetzen"))
                    teilersetzen = B(d, "ersetzen");
                return Gang(T.X("Dein Mod wird geprüft …", "Checking your mod …"), g => Teilstand());
            };
            werkzeuge["teilversion"] = d =>
            {
                var p = teilpaket ?? throw new HinweisFehler("?");
                ModPruefung.VersionSetzen(teilordner, p.Vorschlag);
                return Gang(T.X("Dein Mod wird geprüft …", "Checking your mod …"), g =>
                {
                    g.Meldung(T.X("In mod.lua steht jetzt Version ", "mod.lua now says version ") + p.Vorschlag + ".");
                    return Teilstand();
                });
            };
            werkzeuge["teilziel"] = d =>
            {
                var z = OrdnerSuchen(T.X("Ordner für die fertigen Dateien", "Folder for the finished files"));
                if (z == null)
                    return null;
                var alt = teilziel;
                teilziel = z;
                try
                {
                    return Teilstand();
                }
                catch
                {
                    teilziel = alt;
                    throw;
                }
            };
            werkzeuge["teillink"] = d => Veroeffentlicher.ListenAdresse(S(d, "netz") ?? "");
            werkzeuge["teilbauen"] = d =>
            {
                var a = new Auftrag
                {
                    Ordner = teilordner,
                    Ziel = teilziel,
                    Netz = S(d, "netz"),
                    NeuDe = S(d, "de"),
                    NeuEn = S(d, "en"),
                    Spiel = Spiel.Ordner(Spielordner) ? Spielordner : null,
                    Ersetzen = teilersetzen,
                };
                return Gang(T.X("Das Paket wird gebaut …", "Building the package …"), g =>
                {
                    var r = Veroeffentlicher.Bauen(a);
                    WerkbankMerkzettel.Lesen().Benutzt(a.Ordner, a.Ziel);
                    teilfertig = r;
                    teilersetzen = true;
                    g.Meldung(T.X("Fertig gepackt. Hochgeladen wurde nichts.", "Packed. Nothing was uploaded."));
                    return Teilfertig();
                });
            };
            werkzeuge["teilauf"] = d =>
            {
                var r = teilfertig;
                switch (S(d, "was"))
                {
                    case "mod":
                        if (teilordner != null)
                            Oeffnen(teilordner);
                        break;
                    case "dateien":
                        if (r != null)
                            Oeffnen(r.Hochladen);
                        break;
                    case "netz":
                        Oeffnen(Repo(r) ?? "https://github.com/new");
                        break;
                }
                return null;
            };
            werkzeuge["teiltext"] = d =>
            {
                var r = teilfertig ?? throw new HinweisFehler("?");
                return File.ReadAllText(S(d, "s") == "en" ? r.TextEn : r.TextDe);
            };
        }

        string Bastel(Dictionary<string, object> d)
        {
            var p = S(d, "ordner");
            if (string.IsNullOrEmpty(p) || !File.Exists(Path.Combine(p, "mod.lua")))
                throw new HinweisFehler(T.X("In diesem Ordner liegt keine mod.lua.", "There is no mod.lua in this folder."));
            return Dateien.Normal(p);
        }

        object Livestand()
        {
            lock (livesperre)
            {
                var b = live;
                if (b == null)
                    return null;
                var neu = b.Takt();

                if (neu.Any(z => z.Frueher))
                {
                    int i = neu.FindLastIndex(z => z.Art == LogArt.Entladen || z.Art == LogArt.Geladen);
                    int f = i < 0 ? 0 : neu.FindLastIndex(i, z => z.Art == LogArt.Entladen || z.Art == LogArt.NeuerStart) + 1;
                    neu = neu.Skip(Math.Max(f, neu.Count - 60)).ToList();
                }
                bool gut = b.Laeuft && b.Geladen != null && !b.Veraltet && !b.Neustart && b.Offen == 0 && b.Problem == null;
                var m = ModListe.Einer(b.Quelle);
                return T1(
                    "n",
                    m.Name,
                    "ordner",
                    b.Quelle,
                    "ziel",
                    b.Ziel,
                    "satz",
                    b.WasJetzt(),
                    "lampe",
                    b.Problem != null || b.Laeuft && b.FehlerSeitLaden > 0 && !b.Veraltet ? "stopp"
                        : gut ? "gut"
                        : b.Laeuft ? "achtung"
                        : "aus",
                    "starten",
                    !b.Laeuft && b.ImSpiel && b.Offen == 0 && Spiel.Info(b.Spielordner).ModsMoeglich,
                    "direkt",
                    b.Direkt,
                    "kopieren",
                    b.Einspielen,
                    "laden",
                    b.NeuLaden,
                    "fenster",
                    Directory.EnumerateFiles(b.Quelle, "*.rml", SearchOption.AllDirectories).Any()
                        ? (object)Beobachter.FensterSofort(b.Spielordner)
                        : null,
                    "neu",
                    neu.Select(z =>
                            T1(
                                "z",
                                z.Zeit,
                                "t",
                                z.Text,
                                "k",
                                z.Klartext,
                                "d",
                                z.Datei,
                                "nr",
                                z.Nummer,
                                "q",
                                z.Quelltext,
                                "a",
                                z.Kopie ? "kopie"
                                    : z.Art == LogArt.Fehler ? "fehler"
                                    : z.Art == LogArt.Geladen ? "gut"
                                    : z.Art == LogArt.Ausgabe ? ""
                                    : "leise"
                            )
                        )
                        .ToArray()
                );
            }
        }

        object Teilstand()
        {
            var s = Spiel.Ordner(Spielordner) ? Spielordner : null;
            var p = teilpaket = Veroeffentlicher.Pruefen(teilordner, teilziel, s, teilersetzen);
            return T1(
                "n",
                p.Mod.Name,
                "v",
                p.Mod.Kaputt ? "" : p.Mod.Version,
                "ordner",
                teilordner,
                "ziel",
                teilziel,
                "heimat",
                Veroeffentlicher.Heimat(teilziel) ?? "",
                "geht",
                p.Geht,
                "erste",
                p.LetzteVersion == null,
                "vorschlag",
                p.Vorschlag,
                "gleich",
                p.Mod.Version == p.LetzteVersion,
                "rot",
                p.Befunde.Count(b => b.Stufe == Stufe.Fehler),
                "gelb",
                p.Befunde.Count(b => b.Stufe == Stufe.Achtung),
                "befunde",
                p.Befunde.Select(b =>
                        T1(
                            "s",
                            b.Stufe == Stufe.Fehler ? "stopp"
                                : b.Stufe == Stufe.Achtung ? "achtung"
                                : b.Stufe == Stufe.Gut ? "gut"
                                : "aus",
                            "art",
                            b.Art,
                            "n",
                            b.Titel,
                            "t",
                            b.Rat,
                            "stellen",
                            b.Stellen
                        )
                    )
                    .ToArray()
            );
        }

        static string Repo(Ausgabe r) =>
            r?.Link != null && r.Link.StartsWith("https://raw.githubusercontent.com/")
                ? Regex.Replace(r.Link, @"^https://raw\.githubusercontent\.com/([^/]+/[^/]+)/.*$", "https://github.com/$1")
                : null;

        object Teilfertig()
        {
            var r = teilfertig;
            return T1(
                "n",
                r.Paket.Mod.Name + " " + r.Paket.Mod.Version,
                "gross",
                Dateien.Groesse(r.Groesse),
                "fassungen",
                r.Versionen,
                "link",
                r.Link,
                "schritte",
                Veroeffentlicher.Schritte(r),
                "repo",
                Repo(r) != null,
                "sha",
                r.Sha256
            );
        }
    }
}
