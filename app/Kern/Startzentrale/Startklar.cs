using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Rettung;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class Startzettel
    {
        public List<string> So { get; set; } = new List<string>();

        public List<string> Gut { get; set; } = new List<string>();
        public List<string> Schlecht { get; set; } = new List<string>();

        public string Kompat { get; set; }
        public string Farben { get; set; }
        public string Sprache { get; set; }
        public List<string> Bild { get; set; } = new List<string>();
        public string Womit { get; set; }

        public string Weiter { get; set; }
        public string Wohin { get; set; }
        public bool Geholt { get; set; }
        public bool Vorspann { get; set; }
        public Rebornzettel Reborn { get; set; }

        sealed class Blatt
        {
            public Dictionary<string, Startzettel> Ordner { get; set; } = new Dictionary<string, Startzettel>();
        }

        static readonly object Schloss = new object();
        static string Pfad => Path.Combine(Ablage.Einstellungen, "startklar.json");

        static Blatt Alles(bool streng = false)
        {
            for (int i = 0; ; i++)
                try
                {
                    var b = File.Exists(Pfad) ? Js.Als<Blatt>(Dateien.TextLesen(Pfad)) : null;
                    return b?.Ordner != null ? b : new Blatt();
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    if (i < 4)
                    {
                        System.Threading.Thread.Sleep(120);
                        continue;
                    }
                    if (streng)
                        throw;
                    return new Blatt();
                }
                catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
                {
                    return new Blatt();
                }
        }

        public static Startzettel Lesen(string spiel)
        {
            lock (Schloss)
            {
                var z = Alles().Ordner.TryGetValue(Gemerkt.Schluessel(spiel), out var x) && x != null ? x : new Startzettel();
                z.So = z.So ?? new List<string>();
                z.Gut = z.Gut ?? new List<string>();
                z.Schlecht = z.Schlecht ?? new List<string>();
                z.Bild = z.Bild ?? new List<string>();
                return z;
            }
        }

        public static void Aendern(string spiel, Action<Startzettel> tu)
        {
            try
            {
                Notieren(spiel, tu);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        public static void Notieren(string spiel, Action<Startzettel> tu)
        {
            lock (Schloss)
            {
                Alles(true);
                var z = Lesen(spiel);
                tu(z);
                var b = Alles(true);
                b.Ordner[Gemerkt.Schluessel(spiel)] = z;
                Dateien.Schreiben(Pfad, Js.Schreiben(b));
            }
        }

        public bool SollWeiter =>
            DateTime.TryParse(Weiter, null, System.Globalization.DateTimeStyles.RoundtripKind, out var t)
            && Math.Abs((DateTime.UtcNow - t.ToUniversalTime()).TotalMinutes) < 3;
    }

    public sealed class Startpunkt
    {
        public string Id,
            Lage = "gut",
            Titel,
            Text,
            Mehr;
        public string Seite;
        public bool Kann;
        public bool Fragen;
        public string Tut;
        public bool Neu;
        public string Hin;
    }

    public static class Startklar
    {
        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int n);

        public static int? SchirmeFuerTest;
        public static int Schirme => SchirmeFuerTest ?? GetSystemMetrics(80);

        public static Bildart? Einschaltbar(Bildlage g) =>
            !g.Sacra.Eingebaut || g.Aktiv != Bildart.Original && g.Fremd == null ? (Bildart?)null
            : !g.SacraFehlt ? Bildart.SacraAncaria
            : g.SacredBildDa ? Bildart.SacredBild
            : (Bildart?)null;

        public static List<Startpunkt> Pruefen(string o, bool schutz = false)
        {
            var l = new List<Startpunkt>();
            var art = Spielexe.Art(o);
            var g = Umschalter.Lesen(o);
            var z = Startzettel.Lesen(o);
            var alt = Beiseite.Finden(o);
            bool hilfe = g.Aktiv == Bildart.SacredBild || g.Aktiv == Bildart.SacraAncaria,
                cd = art == Exeart.Cdschutz;
            void P(
                string id,
                string lage,
                string titel,
                string text,
                string mehr = null,
                bool kann = false,
                bool fragen = false,
                string tut = null
            ) =>
                l.Add(
                    new Startpunkt
                    {
                        Id = id,
                        Lage = lage,
                        Titel = titel,
                        Text = text,
                        Mehr = mehr,
                        Kann = kann,
                        Fragen = fragen,
                        Tut = tut,
                    }
                );

            if (art == Exeart.Deutsch || art == Exeart.Englisch)
                P(
                    "spiel",
                    "gut",
                    T.X("Dein Sacred kenne ich", "I know your Sacred"),
                    art == Exeart.Deutsch
                        ? T.X("Es ist die deutsche Fassung.", "It is the German version.")
                        : T.X("Es ist die englische Fassung.", "It is the English version."),
                    T.X("Erkannt am Zeitstempel der sacred.exe, Fassung 2.28.", "Recognized by the time stamp of sacred.exe, version 2.28.")
                );
            else if (art == Exeart.Steam)
                P(
                    "spiel",
                    "gut",
                    T.X("Dein Sacred kommt von Steam", "Your Sacred is from Steam"),
                    T.X("Ich starte es, ändere aber nichts an seiner Programmdatei.", "I start it, but I do not change its program file."),
                    T.X(
                        "Die sacred.exe steckt in der Schutzhülle von Steam. Ob sie Änderungen verträgt, ist nicht geprüft. Deshalb lasse ich auch die Umstellung auf 4 GB und den unsichtbaren Test aus.",
                        "sacred.exe is wrapped in Steam's protection. Whether it tolerates changes has not been tested. That is why I also skip the switch to 4 GB and the invisible test."
                    )
                );
            else if (cd)
                P(
                    "spiel",
                    "stopp",
                    T.X("Das ist wohl die alte CD-Fassung", "This is probably the old CD version"),
                    T.X(
                        "Ihr Kopierschutz läuft auf heutigem Windows meist nicht mehr. Daran kann und werde ich nichts ändern. Die Fassung von GOG hat keinen.",
                        "Its copy protection usually no longer works on today's Windows. I cannot and will not change that. The version from GOG has none."
                    ),
                    T.X(
                        "In der sacred.exe steckt ein Kopierschutz, der einen eigenen Treiber braucht. Windows 10 und 11 laden solche Treiber nicht mehr.",
                        "sacred.exe contains a copy protection that needs its own driver. Windows 10 and 11 no longer load such drivers."
                    ),
                    false,
                    true
                );
            else
                P(
                    "spiel",
                    "achtung",
                    T.X("Diese Fassung kenne ich nicht", "I do not know this version"),
                    T.X(
                        "Ich ändere nichts an ihrer Programmdatei. Vielleicht läuft sie trotzdem.",
                        "I do not change its program file. It may still run."
                    ),
                    T.X(
                        "Bekannt sind mir die deutsche und die englische sacred.exe 2.28 von GOG. Diese hier hat einen anderen Zeitstempel.",
                        "I know the German and English sacred.exe 2.28 from GOG. This one has a different time stamp."
                    )
                );

            var fehlt = art == Exeart.Unbekannt ? new List<string>() : Spielexe.Fehlend(o);
            if (fehlt.Count > 0)
                P(
                    "dateien",
                    "stopp",
                    T.X("Von Sacred fehlen Dateien", "Files of Sacred are missing"),
                    T.X(
                        "Hol sie bei GOG mit „Überprüfen/Reparieren“ zurück, bei Steam mit „Dateien auf Fehler überprüfen“. Manchmal war es der Virenschutz.",
                        "Bring them back with “Verify / Repair” in GOG or “Verify integrity of game files” in Steam. Sometimes the virus scanner took them."
                    ),
                    T.X("Es fehlen: ", "Missing: ") + string.Join(", ", fehlt) + ".",
                    false,
                    true
                );

            const string Von = "github.com/kirides/sacred-bild";
            bool verschwunden =
                g.Aktiv == Bildart.Original
                && !g.SacredBildDa
                && !g.Sacra.Da
                && Installer.Bestand.Lesen(o).Eintraege.ContainsKey(Installer.Bestand.Bild);
            bool eigen = g.Aktiv == Bildart.Original && g.SacredBildDa;
            if (g.Aktiv == Bildart.SacredBild)
                P(
                    "bild",
                    "gut",
                    T.X("SacredBild ist eingebaut", "SacredBild is installed"),
                    T.X(
                        "Damit läuft Sacred auf heutigen PCs. Es ist von kirides.",
                        "It makes Sacred run on today's PCs. It is by kirides."
                    ),
                    T.X("Fassung ", "Version ") + g.SacredBildVersion + ", " + Von + "."
                );
            else if (g.Aktiv == Bildart.SacraAncaria && g.SacraFehlt)
                P(
                    "bild",
                    "stopp",
                    T.X("Von Sacra Ancaria fehlt eine Datei", "A file of Sacra Ancaria is missing"),
                    T.X("Vielleicht hat sie der Virenschutz weggenommen. ", "Maybe the virus scanner took it. ")
                        + (
                            Spielart.EigeneStaende(o)
                                ? T.X(
                                    "Du siehst gerade andere Spielstände, deine sind noch da. ",
                                    "You see other saves right now, yours are still there. "
                                )
                                : ""
                        )
                        + T.X("Unter Grafik holt „Reparieren“ die Datei zurück.", "Under Graphics, “Repair” brings the file back."),
                    T.X(
                        "Es fehlt die version.dll im Spielordner. Kommt sie wieder weg, nimm den Spielordner in deinem Virenschutz aus.",
                        "The file version.dll is missing in the game folder. If it disappears again, exclude the game folder in your virus scanner."
                    ),
                    false,
                    true
                );
            else if (g.Aktiv == Bildart.SacraAncaria)
                P(
                    "bild",
                    "gut",
                    T.X("Sacra Ancaria ist eingebaut", "Sacra Ancaria is installed"),
                    T.X("Damit läuft Sacred auf heutigen PCs. Es ist von Bardur.", "It makes Sacred run on today's PCs. It is by Bardur."),
                    T.X("Fassung ", "Version ") + g.Sacra.Version + "."
                );
            else if (g.Sacra.Da)
            {
                var zu = Einschaltbar(g);
                var wer = g.Fremd == null ? null : Beiseite.Wer(Path.Combine(o, "ddraw.dll")) ?? g.Fremd;
                var rep = T.X(
                    " Sacra Ancaria holst du unter Grafik mit „Reparieren“ zurück.",
                    " You get Sacra Ancaria back under Graphics with “Repair”."
                );
                if (wer != null)
                    P(
                        "bild",
                        "stopp",
                        T.X(
                            "Eine fremde Grafik hat den Platz von Sacra Ancaria",
                            "Another graphics program took the place of Sacra Ancaria"
                        ),
                        T.X("Eingebaut ist „" + wer + "“. ", "“" + wer + "” is installed. ")
                            + (
                                zu == null
                                    ? T.X("Damit laufen deine Mods nicht.", "Your mods do not run with it.") + rep
                                    : T.X(
                                        "Ich lege es beiseite und schalte "
                                            + (zu == Bildart.SacraAncaria ? "Sacra Ancaria" : "SacredBild")
                                            + " ein. Gelöscht wird nichts.",
                                        "I set it aside and switch on "
                                            + (zu == Bildart.SacraAncaria ? "Sacra Ancaria" : "SacredBild")
                                            + ". Nothing is deleted."
                                    ) + (g.SacraFehlt ? rep : "")
                            ),
                        T.X("Dateien: ", "Files: ")
                            + string.Join(", ", Beiseite.Fremde(o, wer).Select(x => x.Datei))
                            + T.X(". Sie kommen in den Ordner ", ". They go to the folder ")
                            + Beiseite.Ordner
                            + ".",
                        zu != null
                    );
                else if (g.Sacra.Eingebaut && g.SacraFehlt)
                    P(
                        "bild",
                        "achtung",
                        T.X("Von Sacra Ancaria fehlen Dateien", "Files of Sacra Ancaria are missing"),
                        T.X("Gerade läuft Sacred ohne Hilfe. ", "Sacred is running without help right now. ")
                            + (zu != null ? T.X("Ich kann SacredBild einschalten.", "I can switch on SacredBild.") : "")
                            + rep,
                        null,
                        zu != null
                    );
                else if (g.Sacra.Eingebaut)
                    P(
                        "bild",
                        "achtung",
                        T.X("Sacra Ancaria ist gerade aus", "Sacra Ancaria is off right now"),
                        T.X(
                            "Das Original bleibt auf heutigen PCs oft beim Laden stehen. Mit Sacra Ancaria läuft Sacred.",
                            "The original often gets stuck while loading on today's PCs. With Sacra Ancaria, Sacred runs."
                        ),
                        null,
                        true
                    );
                else
                    P(
                        "bild",
                        "achtung",
                        T.X("Sacra Ancaria ist nicht fertig eingebaut", "Sacra Ancaria is not fully installed"),
                        T.X(
                            "Bis dahin läuft Sacred ohne diese Hilfe. Unter Grafik machst du den Einbau fertig.",
                            "Until then, Sacred runs without this help. Finish the installation under Graphics."
                        )
                    );
            }
            else if (verschwunden && !cd)
                P(
                    "bild",
                    "stopp",
                    T.X("SacredBild ist verschwunden", "SacredBild has disappeared"),
                    T.X(
                        "Es war eingebaut, aber seine Datei ist weg. Meist war es der Virenschutz. Ohne SacredBild bleibt Sacred oft beim Laden stehen.",
                        "It was installed, but its file is gone. Usually the virus scanner took it. Without SacredBild, Sacred often gets stuck while loading."
                    ),
                    T.X(
                        "Es fehlt die ddraw.dll im Spielordner. Kommt sie wieder weg, nimm den Spielordner in deinem Virenschutz aus. SacredBild ist von kirides: ",
                        "The file ddraw.dll is missing in the game folder. If it disappears again, exclude the game folder in your virus scanner. SacredBild is by kirides: "
                    )
                        + Von
                        + ".",
                    true,
                    true,
                    T.X(
                        "SacredBild noch einmal holen. Es ist von kirides (" + Von + ").",
                        "Get SacredBild once more. It is by kirides (" + Von + ")."
                    )
                );
            else if (!cd)
            {
                var fremd =
                    g.Fremd == null
                        ? null
                        : alt.FirstOrDefault(x => x.Datei.Equals("ddraw.dll", StringComparison.OrdinalIgnoreCase))?.Wer ?? g.Fremd;
                var tut = g.SacredBildDa
                    ? T.X(
                        "SacredBild einschalten. Es zeigt Sacred richtig an und liegt schon bereit.",
                        "Switch on SacredBild. It shows Sacred correctly and is already there."
                    )
                    : T.X(
                        "SacredBild holen, ein kostenloses Zusatzprogramm von kirides (" + Von + ").",
                        "Get SacredBild, a free add-on by kirides (" + Von + ")."
                    );
                P(
                    "bild",
                    eigen ? "achtung" : "stopp",
                    T.X("Sacred läuft ohne Hilfe", "Sacred runs without help"),
                    fremd != null
                        ? T.X(
                            "Eingebaut ist „"
                                + fremd
                                + "“. Mit SacredBild läuft Sacred auf heutigen PCs zuverlässiger, und deine Mods laufen.",
                            "“" + fremd + "” is installed. With SacredBild, Sacred runs more reliably on today's PCs, and your mods work."
                        )
                        : T.X(
                            "Das Original bleibt auf heutigen PCs oft beim Laden stehen. SacredBild behebt das.",
                            "The original often gets stuck while loading on today's PCs. SacredBild fixes that."
                        ),
                    T.X(
                        "SacredBild ersetzt den alten Grafikweg (DirectDraw) durch einen eigenen. Es ist von kirides: ",
                        "SacredBild replaces the old graphics path (DirectDraw) with its own. It is by kirides: "
                    )
                        + Von
                        + ".",
                    true,
                    !eigen,
                    tut
                );
            }

            var hb = l.FirstOrDefault(p => p.Id == "bild");
            if (hb != null)
            {
                hb.Seite = g.Sacra.Da ? "sacra" : "bild";
                hb.Neu = verschwunden || hb.Fragen && g.Sacra.Da;
                if (g.Sacra.Da && !hb.Kann && hb.Lage != "gut")
                    hb.Hin = "zusacra";
            }

            if (alt.Count > 0)
            {
                var wer = string.Join(T.X(" und ", " and "), alt.Select(x => x.Wer).Distinct());
                P(
                    "reste",
                    "achtung",
                    T.X("Reste einer alten Anleitung", "Leftovers of an old guide"),
                    T.X(
                        "Im Spielordner liegt das Grafikprogramm "
                            + wer
                            + ". Es stört SacredBild. Ich lege es beiseite, gelöscht wird nichts.",
                        "The graphics program "
                            + wer
                            + " is in the game folder. It gets in the way of SacredBild. I set it aside, nothing is deleted."
                    ),
                    T.X("Dateien: ", "Files: ")
                        + string.Join(", ", alt.Select(x => x.Datei))
                        + T.X(". Sie kommen in den Ordner ", ". They go to the folder ")
                        + Beiseite.Ordner
                        + ".",
                    true,
                    true,
                    T.X(
                        "Ein altes Grafikprogramm (" + wer + ") beiseitelegen, in den Ordner „" + Beiseite.Ordner + "“.",
                        "Set an old graphics program (" + wer + ") aside, in the folder “" + Beiseite.Ordner + "”."
                    )
                );
            }

            var bunt = Spielcfg.Wert(o, "GFX32");
            if (!hilfe && !cd && bunt == "0")
                P(
                    "farben",
                    "stopp",
                    T.X("Sacred startet mit zu wenig Farben", "Sacred starts with too few colors"),
                    T.X(
                        "So bleibt es oft beim Laden stehen. Ein Klick stellt es richtig ein.",
                        "It often gets stuck while loading this way. One click sets it right."
                    ),
                    T.X(
                        "In der settings.cfg steht GFX32 : 0, also 16-Bit-Farben. Ich ändere nur diese Zeile auf 1. Steam stellt sie beim Überprüfen der Dateien wieder zurück.",
                        "settings.cfg says GFX32 : 0, which means 16-bit colors. I change only this line to 1. Steam sets it back when it verifies the files."
                    ),
                    true
                );

            var k = Kompat.Stoert(o);
            if (k.Length > 0)
                P(
                    "kompat",
                    "achtung",
                    T.X("In Windows ist für Sacred etwas verstellt", "Windows has special settings for Sacred"),
                    T.X("Eingeschaltet ist: ", "Switched on: ")
                        + Kompat.Worte(k)
                        + T.X(
                            ". Das raten alte Anleitungen. Mit SacredBild braucht es das nicht.",
                            ". Old guides suggest this. With SacredBild it is not needed."
                        ),
                    T.X(
                        "Eigenschaften der sacred.exe, Reiter „Kompatibilität“. Läuft Sacred als Administrator, kann das Buch es beim Start nicht unterstützen.",
                        "Properties of sacred.exe, tab “Compatibility”. If Sacred runs as administrator, the book cannot help it while it starts."
                    ),
                    true,
                    true,
                    T.X("Alte Windows-Einstellungen für Sacred ausschalten: ", "Switch off old Windows settings for Sacred: ")
                        + Kompat.Worte(k)
                        + "."
                );
            else
            {
                var ka = Kompat.StoertAlle(o);
                if (ka.Length > 0)
                    P(
                        "kompat",
                        "info",
                        T.X("In Windows ist für Sacred etwas verstellt", "Windows has special settings for Sacred"),
                        T.X("Eingeschaltet ist: ", "Switched on: ")
                            + Kompat.Worte(ka)
                            + T.X(
                                ". Es gilt für alle Benutzer dieses PCs, deshalb lasse ich es stehen.",
                                ". It applies to all users of this PC, so I leave it."
                            ),
                        T.X(
                            "Ausschalten kannst du es in den Eigenschaften der sacred.exe, Reiter „Kompatibilität“, „Einstellungen für alle Benutzer ändern“.",
                            "You can switch it off in the properties of sacred.exe, tab “Compatibility”, “Change settings for all users”."
                        )
                    );
            }

            var spr = Spielcfg.Wert(o, "LANGUAGE");
            if (
                !string.IsNullOrEmpty(spr)
                && Regex.IsMatch(spr, @"^\w{2}$")
                && !File.Exists(Path.Combine(o, "scripts", spr, "global.res"))
                && File.Exists(Path.Combine(o, "scripts", "us", "global.res"))
            )
                P(
                    "sprache",
                    "stopp",
                    T.X("Sacred sucht eine Sprache, die fehlt", "Sacred looks for a language that is missing"),
                    T.X(
                        "Dann hat das Menü keine Schrift. Ich stelle auf die Sprache um, die da ist.",
                        "The menu then has no text. I switch to the language that is there."
                    ),
                    "settings.cfg: LANGUAGE : " + spr + T.X(". Vorhanden ist der Ordner scripts\\us.", ". The folder scripts\\us exists."),
                    true,
                    true,
                    T.X("Die Sprache auf die vorhandene umstellen.", "Switch to the language that is there.")
                );

            var letzt =
                hilfe && Merkzettel.Lesen().Laeufe.TryGetValue(Gemerkt.Schluessel(o), out var laeufe) ? laeufe.LastOrDefault() : null;
            if (
                letzt?.Gut == false
                && letzt.Mods.Count == 0
                && letzt.Ende is DateTime ende
                && (ende - letzt.Start).TotalSeconds < 25
                && z.Gut.Contains(Abdruck(o))
                && !Gemerkt.Lesen().Ja("film", false)
            )
                P(
                    "vorspann",
                    "achtung",
                    T.X("Vielleicht liegt es am Vorspann", "It may be the intro video"),
                    T.X(
                        "Im Test ohne Vorspann lief Sacred. Ich lasse ihn beim Start weg.",
                        "In the test without the intro video, Sacred ran. I skip it at the start."
                    ),
                    T.X(
                        "Sacred startet dann mit dem Schalter -nomovie. Unter Einstellungen heißt das „Vorspann überspringen“.",
                        "Sacred then starts with the switch -nomovie. Under Settings this is called “Skip intro”."
                    ),
                    true
                );

            var gb = Vorsorge.VierGb(o);
            if (gb == true)
                P(
                    "speicher",
                    "gut",
                    T.X("Sacred darf genug Speicher nutzen", "Sacred may use enough memory"),
                    T.X("4 GB statt 2 GB.", "4 GB instead of 2 GB.")
                );
            else if (gb == false)
                P(
                    "speicher",
                    "info",
                    T.X("Sacred nutzt nur 2 GB Speicher", "Sacred uses only 2 GB of memory"),
                    T.X("Mit 4 GB läuft es länger ohne Absturz.", "With 4 GB it runs longer without a crash."),
                    T.X(
                        "Ich setze in der sacred.exe ein Merkmal (LARGE_ADDRESS_AWARE). Unter Einstellungen nimmst du es wieder weg.",
                        "I set a flag in sacred.exe (LARGE_ADDRESS_AWARE). You can remove it again under Settings."
                    ),
                    true
                );

            var um = Umleitung.Finden(o);
            if (um.Count > 0)
            {
                int n = um.Count(x => x.Contains("save\\"));
                P(
                    "umleitung",
                    "achtung",
                    n > 0
                        ? T.X("Spielstände liegen im falschen Ordner", "Saves are in the wrong folder")
                        : T.X("Einstellungen liegen im falschen Ordner", "Settings are in the wrong folder"),
                    T.X(
                        "Windows hat sie in einem versteckten Ordner abgelegt, weil es deinen Spielordner schützt. Ich hole sie zurück.",
                        "Windows put them into a hidden folder because it protects your game folder. I bring them back."
                    ),
                    T.X("Gefunden: ", "Found: ")
                        + string.Join(", ", um.Take(8))
                        + (um.Count > 8 ? " …" : "")
                        + T.X(". Ort: ", ". Place: ")
                        + Umleitung.Ordner(o)
                        + T.X(
                            ". Gibt es eine Datei zweimal, gilt die neuere. Die andere hebe ich dort im Ordner Ancaria-geholt auf.",
                            ". If a file exists twice, the newer one counts. I keep the other one there in the folder Ancaria-geholt."
                        ),
                    true,
                    true,
                    T.X(
                        "Spielstände und Einstellungen aus einem versteckten Windows-Ordner holen.",
                        "Get saves and settings from a hidden Windows folder."
                    )
                );
                l[l.Count - 1].Neu = !schutz;
            }

            if (schutz)
                P(
                    "rechte",
                    "stopp",
                    T.X("Windows schützt deinen Spielordner", "Windows protects your game folder"),
                    T.X(
                        "Mit deiner Erlaubnis starte ich neu und darf dort etwas ändern.",
                        "With your permission I restart and may change things there."
                    ),
                    T.X(
                        "Der Ordner liegt meist unter „Programme“. Dort dürfen nur Administratoren schreiben.",
                        "The folder is usually under “Program Files”. Only administrators may write there."
                    ),
                    true
                );
            if (!hilfe && Schirme > 1)
                P(
                    "schirme",
                    "info",
                    T.X("Du hast mehrere Bildschirme", "You have several screens"),
                    T.X(
                        "Das alte Sacred geht damit manchmal gleich wieder zu. Mit SacredBild sollte das nicht passieren. Sonst schalte die anderen zum Start kurz aus.",
                        "The old Sacred sometimes closes right away with them. With SacredBild this should not happen. Otherwise switch the others off for the start."
                    )
                );
            if (hilfe)
            {
                var ab = Abdruck(o);
                if (z.Bild.Count > 0)
                    P(
                        "einstellung",
                        "gut",
                        T.X("Sacred läuft mit einer anderen Einstellung", "Sacred runs with a different setting"),
                        T.X(
                            "Mit der üblichen ging es im Test nicht, mit dieser schon: ",
                            "The usual one failed in the test, this one worked: "
                        )
                            + z.Womit
                            + "."
                    );
                if (z.Schlecht.Contains(ab))
                    P(
                        "probe",
                        "stopp",
                        T.X("Im Test kam Sacred nicht ins Menü", "In the test Sacred did not reach the menu"),
                        T.X("„Alles richten und testen“ versucht es noch einmal.", "“Fix everything and test” tries again.")
                    );
            }
            return l;
        }

        public static string Abdruck(string o)
        {
            var g = Umschalter.Lesen(o);
            var p = Path.Combine(o, "ddraw.dll");
            var f = new FileInfo(p);
            var i = File.Exists(BildEinstellungen.Pfad(o)) ? IniDatei.Lesen(BildEinstellungen.Pfad(o)) : null;
            return (g.Aktiv?.ToString() ?? "?")
                + "|"
                + (
                    g.Aktiv == Bildart.SacredBild ? g.SacredBildVersion
                    : g.Aktiv == Bildart.SacraAncaria ? g.Sacra.Version
                    : ""
                )
                + "|"
                + (f.Exists && !g.Lader ? f.Length : 0)
                + "|"
                + (i?.Wert("DDraw", "Backend") ?? "d3d9")
                + "|"
                + (i?.Wert("Render", "Api") ?? "");
        }

        public static bool LiefSchon(string o)
        {
            if (
                Merkzettel.Lesen().Laeufe.TryGetValue(Gemerkt.Schluessel(o), out var l)
                && l.Any(x => x.Gut == true && (x.Ende == null || (x.Ende.Value - x.Start).TotalSeconds >= 45))
            )
                return true;
            foreach (var n in new[] { "SacredBild.log", "SacredBild.prev.log" })
            {
                var p = Path.Combine(o, n);
                if (!File.Exists(p))
                    continue;
                var t = Protokoll.Lesen(p);
                if (ImMenue(t) && Protokoll.Absturz(t) == null && t.IndexOf("presenting failed", StringComparison.Ordinal) < 0)
                    return true;
            }
            return false;
        }

        public static bool ImMenue(string log) =>
            log != null
            && Regex
                .Matches(log, @"State: .*?ui flags ([0-9a-fA-F]+)")
                .Cast<Match>()
                .Any(m => (Convert.ToInt32(m.Groups[1].Value, 16) & 5) != 0);
    }
}
