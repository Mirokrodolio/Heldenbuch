using System;
using System.Collections.Generic;
using System.Linq;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        static readonly HashSet<string> haeuser = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "github.com",
            "www.nexusmods.com",
            "www.moddb.com",
            "www.reddit.com",
            "thedustedarchives.com",
            "www.sacred-tribute.com",
            "threejs.org",
        };

        static Uri Adresse(string s) => Holer.Gut(s) ? new Uri(s) : null;

        static string Haus(Uri u) => u.IdnHost + (u.IsDefaultPort ? "" : ":" + u.Port);

        static bool Bekannt(Uri u) => u.IsDefaultPort && haeuser.Contains(u.IdnHost);

        static object Schild(string s)
        {
            var u = Adresse(s);
            if (u == null)
                return null;
            var h = u.IdnHost.ToLowerInvariant();
            var w =
                !Bekannt(u) ? T.X("Webseite ansehen", "View the website")
                : h == "github.com" ? T.X("Auf GitHub ansehen", "View on GitHub")
                : h == "www.nexusmods.com" ? T.X("Auf Nexus Mods ansehen", "View on Nexus Mods")
                : h == "www.moddb.com" ? T.X("Auf ModDB ansehen", "View on ModDB")
                : h == "www.reddit.com" ? T.X("Auf Reddit ansehen", "View on Reddit")
                : h == "thedustedarchives.com" ? T.X("Im Blog lesen", "Read the blog")
                : T.X("Webseite ansehen", "View the website");
            return T1("w", w, "a", Haus(u) + (u.AbsolutePath == "/" ? "" : Uri.UnescapeDataString(u.AbsolutePath)));
        }

        object Hinaus(string s, bool ja)
        {
            var u = Adresse(s) ?? throw new HinweisFehler(T.X("Dazu kenne ich keine Webseite.", "I know no web page for this."));
            if (!ja && !Bekannt(u))
                return T1("frage", Haus(u));
            Oeffnen(u.AbsoluteUri);
            return null;
        }

        void Hinaus(string s, Arbeitsgang g)
        {
            if (
                Hinaus(s, false) != null
                && g.Frage(
                    T.X("Diese Seite öffnen?", "Open this page?"),
                    T.X("Dein Browser öffnet dann: ", "Your browser will then open: ") + Haus(Adresse(s)),
                    T.X("Öffnen", "Open")
                )
            )
                Hinaus(s, true);
        }

        static readonly HashSet<string> gearSeiten = new HashSet<string>(
                "achievements art-bars balance-editor beastmaster bounty buildsharer companions custom-classes damagemeter enhanced-chat improved-shops item-compare item-effects key-bindings layout lootfilter lootlog minimap name-editor no-global-cooldown npc-example questhelper realms region-counter serverfeed sessiontracker spawn-rate spell-tuning sprite-browser town-portal twi_sacred twitch_integration weapon-veils".Split(
                    ' '
                )
            ),
            gearOrdner = new HashSet<string>(
                "auction-house autosave better-saveload buffwatch drop-tuning sacred-theme sector-tools shared-stash world-events".Split(
                    ' '
                )
            );

        static bool Gearmod(string id) => gearSeiten.Contains(id) || gearOrdner.Contains(id);

        static bool Eigenbau(string id) => id.StartsWith("ancaria-", StringComparison.OrdinalIgnoreCase);

        string Modseite(string id, GemerkteQuelle eigen)
        {
            if (eigen != null)
                return Adresse(eigen.Seite) != null ? eigen.Seite : null;
            if (id == Bestand.Bild || id == Bestand.Gear)
                return ModTexte.Bild;
            if (Eigenbau(id))
                return null;
            if (id == Reborn.Id)
                return ModTexte.Rebornseite;
            if (gearSeiten.Contains(id))
                return ModTexte.Mods + "/blob/main/docs/mods/" + id + ".md";
            if (gearOrdner.Contains(id))
                return ModTexte.Mods + "/tree/main/src/" + id;
            var s = Kat.Suche(id)?.Angebot.Seite;
            return Adresse(s) != null ? s : null;
        }

        static string Wer(string id, string autor)
        {
            autor = (autor ?? "").Trim();
            if (autor == "Unbekannt" || autor == "Unknown")
                autor = "";
            if (autor == "Ancaria-Werkstatt" || autor == "" && Eigenbau(id))
                return T.X("von uns", "by us");
            if (id == Reborn.Id)
                return T.X("von ReBorn und kirides", "by ReBorn and kirides");
            return autor == "" && Gearmod(id) || autor.Equals("Sacred Gear", StringComparison.OrdinalIgnoreCase)
                    ? T.X("von kirides und Helfern", "by kirides and helpers")
                : autor == "" ? null
                : T.X("von ", "by ") + autor;
        }

        static string Werzeile(string id, string autor)
        {
            var w = Wer(id, autor);
            return w == null ? T.X("Wer ihn gemacht hat, steht nicht dabei", "It does not say who made it")
                : w == T.X("von uns", "by us") ? T.X("Von uns, aus der Ancaria-Werkstatt", "By us, the Ancaria-Werkstatt")
                : char.ToUpper(w[0]) + w.Substring(1);
        }

        Func<string, GemerkteQuelle> Eigenquellen(string o)
        {
            var l = EigeneMods.Fuer(o);
            if (l.Count == 0)
                return i => null;
            var da = Eingebaut(o);
            return i => da.TryGetValue(i, out var s) ? EigeneMods.Zu(l, s) : null;
        }

        sealed class Verweis
        {
            public string Id,
                Name,
                Von,
                Text,
                Seite;
        }

        static string Blog(string s) => "https://thedustedarchives.com/" + (T.Deutsch ? "de/" : "") + s;

        static Verweis[] Geschichte() =>
            new[]
            {
                new Verweis
                {
                    Id = "arma1",
                    Name = T.X("Ikarions letzte Ambitionen", "Ikarions Last Ambition"),
                    Von = "The Dusted Archive",
                    Text = T.X(
                        "Wie Armalion 1999 angekündigt wurde und warum Ende 2001 Schluss war.",
                        "How Armalion was announced in 1999 and why it ended in late 2001."
                    ),
                    Seite = Blog("saving-armalion-ikarions-last-ambition/"),
                },
                new Verweis
                {
                    Id = "arma2",
                    Name = T.X("Armalion wiederentdeckt", "Armalion Unearthed"),
                    Von = "The Dusted Archive",
                    Text = T.X(
                        "Wie zwei alte Fassungen gefunden wurden und wieder zum Laufen kamen.",
                        "How two old versions were found and made to run again."
                    ),
                    Seite = Blog("saving-armalion-armalion-unearthed/"),
                },
                new Verweis
                {
                    Id = "arma3",
                    Name = T.X("Tiefenanalyse der Spieldaten", "Deep Dive into the Game Files"),
                    Von = "The Dusted Archive",
                    Text = T.X(
                        "Was noch in den Dateien steckt und im Spiel nie zu sehen ist.",
                        "What is still in the files and never shows up in the game."
                    ),
                    Seite = Blog("saving-armalion-file-deepdive/"),
                },
                new Verweis
                {
                    Id = "archiv",
                    Name = T.X("Das Archiv", "The archive"),
                    Von = "Sacred Tribute",
                    Text = T.X(
                        "Die beiden Fassungen, das Reparaturpaket ArmaFIX, Musik und alte Unterlagen.",
                        "Both versions, the repair package ArmaFIX, music and old documents."
                    ),
                    Seite = ArmalionQuelle,
                },
            };

        static KeyValuePair<string, Verweis[]>[] Danksagung() =>
            new[]
            {
                new KeyValuePair<string, Verweis[]>(
                    T.X("Mods und Grafik", "Mods and graphics"),
                    new[]
                    {
                        new Verweis
                        {
                            Id = "bild",
                            Name = "SacredBild",
                            Von = "kirides",
                            Text = T.X(
                                "Bringt Sacred scharf und flüssig auf heutige Bildschirme.",
                                "Brings Sacred to today's screens, sharp and smooth."
                            ),
                            Seite = ModTexte.Bild,
                        },
                        new Verweis
                        {
                            Id = "gear",
                            Name = T.X("Sacred Gear und seine Mods", "Sacred Gear and its mods"),
                            Von = T.X("kirides, mit DominikBuchner und PyGuy2", "kirides, with DominikBuchner and PyGuy2"),
                            Text = T.X(
                                "Lädt Mods ins Spiel. Ohne Gear gäbe es auch unsere Mods nicht.",
                                "Loads mods into the game. Without Gear our own mods would not exist."
                            ),
                            Seite = ModTexte.Mods,
                        },
                        new Verweis
                        {
                            Id = "reborn",
                            Name = "Sacred ReBorn HD",
                            Von = T.X(
                                "der Sacred ReBorn Overlookers Group, für Gear umgesetzt von kirides",
                                "the Sacred ReBorn Overlookers Group, made for Gear by kirides"
                            ),
                            Text = T.X(
                                "Der große Umbau von Sacred, mit neuen Werten für fast alles.",
                                "The big rework of Sacred, with new numbers for almost everything."
                            ),
                            Seite = ModTexte.Rebornseite,
                        },
                        new Verweis
                        {
                            Id = "verwalter",
                            Name = "Sacred Mod Manager",
                            Von = "kirides",
                            Text = T.X(
                                "Ein eigenes Programm für Mods. Dieses Buch liest dieselben Listen.",
                                "A separate program for mods. This book reads the same lists."
                            ),
                            Seite = ModTexte.Verwalter,
                        },
                        new Verweis
                        {
                            Id = "sacra",
                            Name = "Sacra Ancaria",
                            Von = "Bardur",
                            Text = T.X(
                                "Die ganze Welt neu gemalt, mit Licht und Schatten.",
                                "The whole world painted anew, with light and shadow."
                            ),
                            Seite = SacraQuelle.Seite,
                        },
                    }
                ),
                new KeyValuePair<string, Verweis[]>(
                    "Armalion",
                    new[]
                    {
                        new Verweis
                        {
                            Id = "tribute",
                            Name = "Sacred Tribute",
                            Von = T.X("Nex und Zerisius", "Nex and Zerisius"),
                            Text = T.X(
                                "Das große Fan-Archiv zu Sacred. Auch Armalion und ArmaFIX liegen dort.",
                                "The big fan archive for Sacred. Armalion and ArmaFIX are there too."
                            ),
                            Seite = ArmalionQuelle,
                        },
                        new Verweis
                        {
                            Id = "dusted",
                            Name = "The Dusted Archive",
                            Von = T.X("den Leuten hinter Sacred Tribute", "the people behind Sacred Tribute"),
                            Text = T.X(
                                "Haben Armalion wiedergefunden, spielbar gemacht und darüber geschrieben.",
                                "Found Armalion again, made it playable and wrote about it."
                            ),
                            Seite = Blog(""),
                        },
                        new Verweis
                        {
                            Id = "voodoo",
                            Name = "dgVoodoo2",
                            Von = "Dege",
                            Text = T.X(
                                "Damit zeigt Windows das alte Bild von Armalion an.",
                                "Lets Windows show the old graphics of Armalion."
                            ),
                            Seite = "https://github.com/dege-diosg/dgVoodoo2",
                        },
                    }
                ),
                new KeyValuePair<string, Verweis[]>(
                    T.X("Für Modder", "For modders"),
                    new[]
                    {
                        new Verweis
                        {
                            Id = "w77",
                            Name = T.X("Karteneditor W77", "Map editor W77"),
                            Von = "nickname",
                            Text = T.X(
                                "Karten und Nebenquests bauen. Seine Dateien macht dieses Buch zu einem Mod.",
                                "Builds maps and side quests. This book turns its files into a mod."
                            ),
                            Seite = "https://www.reddit.com/comments/1ym9th5",
                        },
                        new Verweis
                        {
                            Id = "grn",
                            Name = "open-grn-converter",
                            Von = "karolak6612",
                            Text = T.X(
                                "Bringt Figuren aus Sacred nach Blender und zurück.",
                                "Takes models from Sacred to Blender and back."
                            ),
                            Seite = "https://github.com/karolak6612/open-grn-converter",
                        },
                    }
                ),
                new KeyValuePair<string, Verweis[]>(
                    T.X("Dieses Buch", "This book"),
                    new[]
                    {
                        new Verweis
                        {
                            Id = "three",
                            Name = "three.js",
                            Von = T.X("mrdoob und vielen anderen", "mrdoob and many others"),
                            Text = T.X("Zeichnet die Helden zum Drehen.", "Draws the heroes you can turn."),
                            Seite = "https://threejs.org/",
                        },
                        new Verweis
                        {
                            Id = "texturina",
                            Name = "Texturina",
                            Von = "Guillermo Torres, Omnibus-Type",
                            Text = T.X("Die Schrift der Überschriften.", "The typeface of the headings."),
                            Seite = "https://github.com/Omnibus-Type/Texturina",
                        },
                        new Verweis
                        {
                            Id = "alegreya",
                            Name = "Alegreya",
                            Von = "Juan Pablo del Peral, Huerta Tipográfica",
                            Text = T.X("Die Schrift, die du gerade liest.", "The typeface you are reading."),
                            Seite = "https://github.com/huertatipografica/Alegreya",
                        },
                    }
                ),
            };

        static object Linkzeile(Verweis v) =>
            T1("id", v.Id, "n", v.Name, "von", T.X("von ", "by ") + v.Von, "t", v.Text, "s", Schild(v.Seite));

        void Linkwerkzeuge()
        {
            werkzeuge["links"] = d =>
                T1(
                    "geschichte",
                    Geschichte().Select(Linkzeile).ToArray(),
                    "danke",
                    Danksagung().Select(g => T1("n", g.Key, "l", g.Value.Select(Linkzeile).ToArray())).ToArray()
                );
            werkzeuge["link"] = d =>
            {
                var id = S(d, "id");
                return Hinaus(Geschichte().Concat(Danksagung().SelectMany(g => g.Value)).FirstOrDefault(v => v.Id == id)?.Seite, false);
            };
            werkzeuge["holenseite"] = d =>
            {
                var id = S(d, "id") ?? "";
                return Hinaus(Modseite(id, Eigenquellen(O)(id) ?? neues.FirstOrDefault(n => n.Id == id)?.Eigen), B(d, "ja"));
            };
            werkzeuge["eigenseite"] = d =>
            {
                var f = fund ?? throw new HinweisFehler("?");
                return Hinaus(Adresse(f.Angebot?.Seite) != null ? f.Angebot.Seite : f.Eingabe, B(d, "ja"));
            };
        }
    }
}
