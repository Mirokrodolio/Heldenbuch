using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ancaria.Kern.Baukasten
{
    public sealed class Beispiel
    {
        public string Id,
            Vorlage,
            Name,
            Satz;
        public Werte Werte;

        static string O(double x, double y) =>
            new Ort { X = (int)((x + 0.5) * Kern.Baukasten.Ort.Feld), Y = (int)((y + 0.5) * Kern.Baukasten.Ort.Feld) }.ToString();

        static Dictionary<string, string> Z(params string[] p)
        {
            var z = new Dictionary<string, string>();
            for (int i = 0; i + 1 < p.Length; i += 2)
                z[p[i]] = p[i + 1];
            return z;
        }

        static Beispiel B(
            string id,
            string vorlage,
            string name,
            string satz,
            string[] einzeln,
            params KeyValuePair<string, Dictionary<string, string>[]>[] listen
        )
        {
            var v = Bauer.Vorlage(vorlage);
            var w = Bauer.Vorgaben(v);
            foreach (var p in Z(einzeln))
                w[p.Key] = p.Value;
            foreach (var l in listen)
            {
                var f = v.Felder.First(x => x.Id == l.Key);
                foreach (var r in l.Value)
                {
                    var z = Bauer.NeueZeile(f);
                    foreach (var p in r)
                        z[p.Key] = p.Value;
                    w.Liste(l.Key).Add(z);
                }
            }
            return new Beispiel
            {
                Id = id,
                Vorlage = vorlage,
                Name = name,
                Satz = satz,
                Werte = w,
            };
        }

        static KeyValuePair<string, Dictionary<string, string>[]> L(string n, params Dictionary<string, string>[] z) =>
            new KeyValuePair<string, Dictionary<string, string>[]>(n, z);

        public static List<Beispiel> Alle()
        {
            string markt = O(3354, 2539),
                schmiede = O(3352, 2528),
                friedhof = O(3216, 2591),
                weide = O(3328, 2599),
                hain = O(3306, 2612),
                huegel = O(3292, 2502);
            return new List<Beispiel>
            {
                B(
                    "woelfe",
                    "quest",
                    T.X("Die Wölfe von Schönblick", "The wolves of Bellevue"),
                    T.X("Drei Schritte: Auftrag, Kampf, Belohnung.", "Three steps: task, fight, reward."),
                    new[]
                    {
                        "titel",
                        "Wolfsplage",
                        "titel_en",
                        "Wolf trouble",
                        "gold",
                        "500",
                        "erfahrung",
                        "1000",
                        "schluss",
                        "Die Schafe schlafen wieder ruhig.",
                        "schluss_en",
                        "The sheep sleep soundly again.",
                    },
                    L(
                        "leute",
                        Z(
                            "id",
                            "p1",
                            "name",
                            "Bauer Enno",
                            "name_en",
                            "Farmer Enno",
                            "aussehen",
                            "640",
                            "ort",
                            markt,
                            "sonst",
                            "Hörst du sie heulen? Sie sind auf der Weide im Westen.",
                            "sonst_en",
                            "Can you hear them howl? They are on the pasture in the west.",
                            "danach",
                            "Schön, dich zu sehen. Den Schafen geht es gut.",
                            "danach_en",
                            "Good to see you. The sheep are fine."
                        )
                    ),
                    L(
                        "schritte",
                        Z(
                            "id",
                            "s1",
                            "art",
                            "reden",
                            "wer",
                            "p1",
                            "text",
                            "Die Wölfe reißen meine Schafe. Hilfst du mir?",
                            "text_en",
                            "The wolves take my sheep. Will you help me?",
                            "a1",
                            "Ich mache das",
                            "a1_en",
                            "I will do it",
                            "a2",
                            "Später vielleicht",
                            "a2_en",
                            "Maybe later",
                            "a2_dann",
                            "bleib"
                        ),
                        Z(
                            "id",
                            "s2",
                            "art",
                            "besiegen",
                            "kreatur",
                            "512",
                            "anzahl",
                            "4",
                            "ort",
                            weide,
                            "aufgabe",
                            "Bauer Enno verliert jede Nacht ein Schaf. Auf der Weide westlich vom Dorf treiben sich vier Wölfe herum.",
                            "aufgabe_en",
                            "Farmer Enno loses a sheep every night. Four wolves roam the pasture west of the village."
                        ),
                        Z(
                            "id",
                            "s3",
                            "art",
                            "reden",
                            "wer",
                            "p1",
                            "text",
                            "Endlich Ruhe auf der Weide! Das hast du dir verdient.",
                            "text_en",
                            "Peace on the pasture at last! You have earned this.",
                            "a1",
                            "Gern geschehen",
                            "a1_en",
                            "You are welcome"
                        )
                    )
                ),
                B(
                    "brosche",
                    "quest",
                    T.X("Die gestohlene Brosche", "The stolen brooch"),
                    T.X(
                        "Sechs Schritte mit einer Entscheidung: Spur, Diebe, Verhör, Boss, Fundstück.",
                        "Six steps with a decision: trail, thieves, questioning, boss, find."
                    ),
                    new[]
                    {
                        "titel",
                        "Die gestohlene Brosche",
                        "titel_en",
                        "The stolen brooch",
                        "gold",
                        "1500",
                        "erfahrung",
                        "3000",
                        "schluss",
                        "Mathilda trägt ihre Brosche wieder. Jost sucht sich ein anderes Dorf.",
                        "schluss_en",
                        "Mathilda wears her brooch again. Jost is looking for another village.",
                    },
                    L(
                        "leute",
                        Z(
                            "id",
                            "p1",
                            "name",
                            "Edelfrau Mathilda",
                            "name_en",
                            "Lady Mathilda",
                            "aussehen",
                            "672",
                            "ort",
                            schmiede,
                            "sonst",
                            "Wer klaut denn am hellen Tag?",
                            "sonst_en",
                            "Who steals in broad daylight?",
                            "danach",
                            "Seht nur, wie sie funkelt!",
                            "danach_en",
                            "Just look how it sparkles!"
                        ),
                        Z(
                            "id",
                            "p2",
                            "name",
                            "Der krumme Jost",
                            "name_en",
                            "Crooked Jost",
                            "aussehen",
                            "260",
                            "ort",
                            hain,
                            "sonst",
                            "Ich war es nicht.",
                            "sonst_en",
                            "It was not me.",
                            "danach",
                            "Ich bin schon weg.",
                            "danach_en",
                            "I am already gone."
                        )
                    ),
                    L(
                        "schritte",
                        Z(
                            "id",
                            "s1",
                            "art",
                            "reden",
                            "wer",
                            "p1",
                            "text",
                            "Ein Dieb hat meine Brosche gestohlen! Er lief hinüber zum alten Friedhof. Holt Ihr sie mir zurück?",
                            "text_en",
                            "A thief has stolen my brooch! He ran off to the old graveyard. Will you bring it back?",
                            "a1",
                            "Ich hole sie",
                            "a1_en",
                            "I will get it",
                            "a2",
                            "Was bekomme ich?",
                            "a2_en",
                            "What do I get?",
                            "a2_sagt",
                            "Gold natürlich. Und meinen Dank, der ist mehr wert.",
                            "a2_sagt_en",
                            "Gold, of course. And my thanks, which are worth more.",
                            "a2_dann",
                            "bleib"
                        ),
                        Z(
                            "id",
                            "s2",
                            "art",
                            "gehen",
                            "ort",
                            friedhof,
                            "weite",
                            "10",
                            "ankunft",
                            "Frische Stiefelspuren. Hier waren mehrere Leute.",
                            "ankunft_en",
                            "Fresh boot prints. Several people were here.",
                            "aufgabe",
                            "Mathildas Brosche ist weg. Der Dieb lief zum alten Friedhof. Dort fange ich an.",
                            "aufgabe_en",
                            "Mathilda's brooch is gone. The thief ran to the old graveyard. I will start there."
                        ),
                        Z(
                            "id",
                            "s3",
                            "art",
                            "besiegen",
                            "kreatur",
                            "273",
                            "anzahl",
                            "3",
                            "ort",
                            O(3225, 2599),
                            "aufgabe",
                            "Räuber lagern beim Friedhof. Erst einmal müssen sie weg.",
                            "aufgabe_en",
                            "Robbers camp by the graveyard. They have to go first."
                        ),
                        Z(
                            "id",
                            "s4",
                            "art",
                            "reden",
                            "wer",
                            "p2",
                            "text",
                            "Schon gut, schon gut! Die Brosche hat jetzt der alte Knochen oben am Hügel. Lasst mich laufen, dann gebe ich Euch meinen Anteil.",
                            "text_en",
                            "All right, all right! The old bones up on the hill have the brooch now. Let me go and you can have my share.",
                            "a1",
                            "Lauf, Jost",
                            "a1_en",
                            "Run, Jost",
                            "a1_sagt",
                            "Danke! Passt auf, er schlägt hart zu.",
                            "a1_sagt_en",
                            "Thank you! Watch out, he hits hard.",
                            "a1_gold",
                            "200",
                            "a2",
                            "Kein Handel mit Dieben",
                            "a2_en",
                            "No deals with thieves",
                            "a2_sagt",
                            "Wie Ihr wollt. Dann eben ohne Gold.",
                            "a2_sagt_en",
                            "As you wish. No gold, then.",
                            "a3",
                            "Behalt sie, mir egal",
                            "a3_en",
                            "Keep it, I am done",
                            "a3_dann",
                            "ende",
                            "aufgabe",
                            "Einer ist entwischt: der krumme Jost. Er versteckt sich im Hain und weiß, wo die Brosche ist.",
                            "aufgabe_en",
                            "One got away: Crooked Jost. He hides in the grove and knows where the brooch is."
                        ),
                        Z(
                            "id",
                            "s5",
                            "art",
                            "boss",
                            "kreatur",
                            "32",
                            "name",
                            "Der alte Knochen",
                            "name_en",
                            "Old Bones",
                            "ort",
                            huegel,
                            "leben",
                            "4",
                            "schaden",
                            "1.5",
                            "groesse",
                            "1.4",
                            "ruf",
                            "Glitzerkram gehört MIR!",
                            "ruf_en",
                            "Shiny things are MINE!",
                            "gefolge",
                            "2",
                            "gefolge_art",
                            "32",
                            "aufgabe",
                            "Der alte Knochen hat die Brosche. Er haust oben am Hügel, mit zwei Dienern.",
                            "aufgabe_en",
                            "Old Bones has the brooch. He dwells up on the hill with two servants."
                        ),
                        Z(
                            "id",
                            "s6",
                            "art",
                            "bringen",
                            "ding",
                            "4758",
                            "anzahl",
                            "1",
                            "liegt",
                            "1",
                            "ort",
                            huegel,
                            "wer",
                            "p1",
                            "text",
                            "Habt Ihr meine Brosche gefunden?",
                            "text_en",
                            "Have you found my brooch?",
                            "knopf",
                            "Hier ist sie",
                            "knopf_en",
                            "Here it is",
                            "dank",
                            "Meine Brosche! Ihr habt etwas gut bei mir.",
                            "dank_en",
                            "My brooch! I owe you one.",
                            "aufgabe",
                            "Irgendwo am Hügel muss die Brosche liegen. Danach zurück zu Mathilda.",
                            "aufgabe_en",
                            "The brooch must lie somewhere on the hill. Then back to Mathilda."
                        )
                    )
                ),
                B(
                    "krams",
                    "haendler",
                    T.X("Grimbart am Marktplatz", "Grim at the market"),
                    T.X("Ein Händler mit Heiltrank, Brosche und Schwert.", "A merchant with a potion, a brooch and a sword."),
                    new[] { "ort", markt },
                    L("ware", Z("ding", "5145", "guete", "0"), Z("ding", "4758", "guete", "8"), Z("ding", "2300", "guete", "13"))
                ),
                B(
                    "tessa",
                    "gespraech",
                    T.X("Tessa die Kräuterfrau", "Tessa the Herbalist"),
                    T.X("Zwei Fragen und ein kleines Geschenk.", "Two questions and a small present."),
                    new[] { "ort", markt, "gold", "100" },
                    L(
                        "fragen",
                        Z(
                            "frage",
                            T.X("Wer bist du?", "Who are you?"),
                            "antwort",
                            T.X(
                                "Ich heiße Tessa und sammle Kräuter am Waldrand.",
                                "My name is Tessa. I pick herbs at the edge of the forest."
                            )
                        ),
                        Z(
                            "frage",
                            T.X("Droht Gefahr?", "Any danger?"),
                            "antwort",
                            T.X("Wölfe, Diebe und schlechtes Wetter.", "Wolves, thieves and bad weather.")
                        )
                    )
                ),
                B(
                    "schlaechter",
                    "boss",
                    T.X("Ein Oger auf der Weide", "An ogre on the pasture"),
                    T.X("Mit zwei Begleitern. Kommt nach einer Stunde wieder.", "With two companions. Comes back after an hour."),
                    new[] { "kreatur", "39", "ort", weide, "gefolge", "2", "wiederkehr", "60" }
                ),
                B(
                    "wolfsbeute",
                    "beute",
                    T.X("Wölfe mit Heiltrank", "Wolves with potions"),
                    T.X("Jeder vierte Silberwolf lässt einen Trank fallen.", "One silver wolf in four drops a potion."),
                    new[] { "ding", "5145", "chance", "25", "wer", "bestimmte" },
                    L("gegner", Z("kreatur", "512"))
                ),
                B(
                    "zaeh",
                    "gegnerwerte",
                    T.X("Zähere Skelette", "Tougher skeletons"),
                    T.X("Skelette halten doppelt so viel aus.", "Skeletons take twice as much."),
                    new string[0],
                    L("gegner", Z("kreatur", "32", "leben", "2", "schaden", "1.5"))
                ),
                B(
                    "mondwolf",
                    "text",
                    T.X("Mondwölfe", "Moon wolves"),
                    T.X("Aus dem Silberwolf wird der Mondwolf.", "The silver wolf becomes the moon wolf."),
                    new string[0],
                    L("texte", Z("text", "n:568", "neu", T.X("Mondwolf", "Moon wolf")))
                ),
                B(
                    "helfer",
                    "fenster",
                    T.X("Kleiner Helfer", "Little helper"),
                    T.X("Ein Fenster mit Heilen, Gold und schnellen Füßen.", "A window with healing, gold and quick feet."),
                    new[] { "titel", T.X("Kleiner Helfer", "Little helper") },
                    L(
                        "knoepfe",
                        Z("name", T.X("Heile mich", "Heal me"), "was", "heilen", "wert", ""),
                        Z("name", T.X("Etwas Gold, bitte", "Some gold, please"), "was", "gold", "wert", "250"),
                        Z("name", T.X("Schnelle Füße", "Quick feet"), "was", "tempo", "wert", "30")
                    )
                ),
                B(
                    "reise",
                    "reisepunkt",
                    T.X("Drei Orte zum Reisen", "Three places to travel"),
                    T.X("Schönblick, Friedhof und Hügel.", "Bellevue, graveyard and hill."),
                    new string[0],
                    L(
                        "orte",
                        Z("name", T.X("Marktplatz Schönblick", "Bellevue market"), "ort", markt),
                        Z("name", T.X("Alter Friedhof", "Old graveyard"), "ort", friedhof),
                        Z("name", T.X("Hügel", "The hill"), "ort", huegel)
                    )
                ),
                B(
                    "funkenklinge",
                    "gegenstand",
                    T.X("Funkenklinge", "Sparkblade"),
                    T.X("Ein Schwert mit Feuerschaden und drei Boni.", "A sword with fire damage and three bonuses."),
                    new string[0],
                    L(
                        "teile",
                        Z(
                            "ding",
                            "7900",
                            "name",
                            "Funkenklinge",
                            "name_en",
                            "Sparkblade",
                            "klassen",
                            "255",
                            "guete",
                            "15",
                            "fassungen",
                            "2",
                            "von0",
                            "20",
                            "bis0",
                            "40",
                            "von1",
                            "30",
                            "bis1",
                            "60",
                            "boni",
                            "811=12;841=5;859=6"
                        )
                    )
                ),
                B(
                    "baerenkleid",
                    "gegenstand",
                    T.X("Kleid des Bären", "Garb of the Bear"),
                    T.X("Ein Set aus zwei Teilen für den Gladiator.", "A set of two pieces for the gladiator."),
                    new[] { "set", "1", "setname", "Kleid des Bären", "setname_en", "Garb of the Bear" },
                    L(
                        "teile",
                        Z(
                            "ding",
                            "2976",
                            "name",
                            "Bärenfell",
                            "name_en",
                            "Bear Hide",
                            "klassen",
                            "2",
                            "guete",
                            "15",
                            "schutz0",
                            "60",
                            "schutz1",
                            "10",
                            "schutz2",
                            "10",
                            "schutz3",
                            "10",
                            "boni",
                            "815=5"
                        ),
                        Z(
                            "ding",
                            "3845",
                            "name",
                            "Bärenhaupt",
                            "name_en",
                            "Bear Head",
                            "klassen",
                            "2",
                            "guete",
                            "15",
                            "schutz0",
                            "30",
                            "schutz3",
                            "20",
                            "boni",
                            "847=8"
                        )
                    ),
                    L("setboni", Z("ab", "2", "was", "schaden1", "wert", "150"), Z("ab", "2", "was", "lauf", "wert", "20"))
                ),
            };
        }
    }
}
