using System;
using System.Collections.Generic;
using System.Linq;

namespace Ancaria.Kern.Baukasten
{
    using Zeile = Dictionary<string, string>;

    public static class Einstieg
    {
        public sealed class Text
        {
            public string De,
                En;
            public string Hier => T.X(De, En);

            public Text(string de, string en)
            {
                De = de;
                En = en;
            }
        }

        static Text X(string de, string en) => new Text(de, en);

        public sealed class Mensch
        {
            public string Id;
            public int Bild;
            public Text Name,
                Sonst,
                Danach;
        }

        public sealed class Platz
        {
            public string Id;
            public int X,
                Y;
            public Text Name;
            public bool Ziel;
            public string Ort =>
                new Ort { X = (int)((X + 0.5) * Baukasten.Ort.Feld), Y = (int)((Y + 0.5) * Baukasten.Ort.Feld) }.ToString();
        }

        public sealed class Tat
        {
            public string Id,
                Art,
                Platz;
            public int Bild,
                Anzahl = 1;
            public Text Name,
                Boss,
                Buch,
                Schluss;
            public Rede[] Reden;
        }

        public sealed class Rede
        {
            public Text Bitte,
                Dank,
                Antwort,
                Titel;
        }

        public sealed class Lohn
        {
            public string Id;
            public int Bild,
                Gold,
                Erfahrung,
                Ding;
            public Text Name;
        }

        public static readonly Mensch[] Leute =
        {
            new Mensch
            {
                Id = "enno",
                Bild = 640,
                Name = X("Bauer Enno", "Farmer Enno"),
                Sonst = X("Na, schon fertig?", "Well, are you done?"),
                Danach = X("Schön, dich zu sehen.", "Good to see you."),
            },
            new Mensch
            {
                Id = "mathilda",
                Bild = 672,
                Name = X("Edelfrau Mathilda", "Lady Mathilda"),
                Sonst = X("Ich warte. Aber nicht gern.", "I am waiting. I do not enjoy it."),
                Danach = X("Du bist hier immer willkommen.", "You are always welcome here."),
            },
            new Mensch
            {
                Id = "hubert",
                Bild = 696,
                Name = X("Schmied Hubert", "Hubert the Smith"),
                Sonst = X("Beeil dich, das Eisen wird kalt.", "Hurry up, the iron is getting cold."),
                Danach = X("Für dich brennt mein Feuer immer.", "My fire always burns for you."),
            },
            new Mensch
            {
                Id = "agnes",
                Bild = 677,
                Name = X("Schwester Agnes", "Sister Agnes"),
                Sonst = X("Ich bete für dich.", "I am praying for you."),
                Danach = X("Gib auf dich acht.", "Take care of yourself."),
            },
            new Mensch
            {
                Id = "fabulon",
                Bild = 317,
                Name = X("Magier Fabulon", "Fabulon the Wizard"),
                Sonst = X("Ich sehe die Zukunft. Du schaffst es. Vermutlich.", "I see the future. You will make it. Probably."),
                Danach = X("Ich wusste, dass du noch einmal kommst.", "I knew you would come back."),
            },
            new Mensch
            {
                Id = "kunibert",
                Bild = 297,
                Name = X("Ritter Kunibert", "Sir Kunibert"),
                Sonst = X("Ich würde ja selbst gehen, aber die Rüstung drückt.", "I would go myself, but my armor pinches."),
                Danach = X("Die Rüstung drückt immer noch.", "The armor still pinches."),
            },
        };

        public static readonly Platz[] Plaetze =
        {
            new Platz
            {
                Id = "burghof",
                X = 3354,
                Y = 2539,
                Name = X("Im Burghof", "In the castle yard"),
            },
            new Platz
            {
                Id = "dorf",
                X = 3423,
                Y = 2580,
                Name = X("Auf dem Dorfplatz", "On the village square"),
            },
            new Platz
            {
                Id = "bruecke",
                X = 3384,
                Y = 2531,
                Name = X("An der Burgbrücke", "By the castle bridge"),
            },
            new Platz
            {
                Id = "kapelle",
                X = 3243,
                Y = 2550,
                Name = X("Vor der Kapelle", "In front of the chapel"),
            },
            new Platz
            {
                Id = "ostwiese",
                X = 3482,
                Y = 2548,
                Ziel = true,
                Name = X("Auf der Wiese im Osten", "On the meadow in the east"),
            },
            new Platz
            {
                Id = "hain",
                X = 3306,
                Y = 2612,
                Ziel = true,
                Name = X("Im Hain westlich vom Dorf", "In the grove west of the village"),
            },
            new Platz
            {
                Id = "friedhof",
                X = 3218,
                Y = 2591,
                Ziel = true,
                Name = X("Auf dem alten Friedhof", "In the old graveyard"),
            },
            new Platz
            {
                Id = "feld",
                X = 3375,
                Y = 2616,
                Ziel = true,
                Name = X("Auf dem Feld südlich der Burg", "In the field south of the castle"),
            },
        };

        static Rede R(string b, string be, string d, string de, string t, string te, string a = null, string ae = null) =>
            new Rede
            {
                Bitte = X(b, be),
                Dank = X(d, de),
                Titel = X(t, te),
                Antwort = a == null ? null : X(a, ae),
            };

        public static readonly Tat[] Taten =
        {
            new Tat
            {
                Id = "woelfe",
                Art = "besiegen",
                Bild = 512,
                Anzahl = 3,
                Platz = "ostwiese",
                Name = X("Wölfe vertreiben", "Chase off wolves"),
                Schluss = X("Auf der Wiese ist wieder Ruhe.", "The meadow is quiet again."),
                Buch = X(
                    "Auf der Wiese östlich vom Dorf streifen Wölfe umher. Sie müssen weg.",
                    "Wolves roam the meadow east of the village. They have to go."
                ),
                Reden = new[]
                {
                    R(
                        "Auf der Wiese streifen Wölfe umher. Niemand traut sich mehr hinaus. Hilfst du uns?",
                        "Wolves roam the meadow. Nobody dares to go out any more. Will you help us?",
                        "Endlich ist Ruhe auf der Wiese! Das hast du dir verdient.",
                        "Peace on the meadow at last! You have earned this.",
                        "Wolfsplage",
                        "Wolf trouble"
                    ),
                    R(
                        "Die Wölfe auf der Wiese müssen weg. Erledige das, dann bekommst du deinen Lohn.",
                        "The wolves on the meadow have to go. Get it done and you will be paid.",
                        "Gute Arbeit. Hier ist dein Lohn.",
                        "Good work. Here is your pay.",
                        "Ruhe auf der Wiese",
                        "Peace on the meadow"
                    ),
                    R(
                        "Gestern hat ein Wolf meinen Hut gefressen. Meinen Hut! Das schreit nach Rache.",
                        "Yesterday a wolf ate my hat. My hat! This calls for revenge.",
                        "Den Hut bringt das nicht zurück. Aber mir geht es schon viel besser.",
                        "It will not bring back the hat. But I feel much better.",
                        "Der Wolf und der Hut",
                        "The wolf and the hat"
                    ),
                },
            },
            new Tat
            {
                Id = "raeuber",
                Art = "besiegen",
                Bild = 273,
                Anzahl = 3,
                Platz = "hain",
                Name = X("Räuber besiegen", "Beat robbers"),
                Schluss = X("Im Hain lagert niemand mehr.", "Nobody camps in the grove any more."),
                Buch = X(
                    "Im Hain westlich vom Dorf lagern Räuber. Sie müssen weg.",
                    "Robbers camp in the grove west of the village. They have to go."
                ),
                Reden = new[]
                {
                    R(
                        "Im Hain lagern Räuber und überfallen jeden, der vorbeikommt. Kannst du sie vertreiben?",
                        "Robbers camp in the grove and attack everyone who passes. Can you drive them out?",
                        "Der Weg ist wieder sicher. Hab vielen Dank!",
                        "The road is safe again. Thank you so much!",
                        "Räuber im Hain",
                        "Robbers in the grove"
                    ),
                    R(
                        "Räuber im Hain. Du siehst stark aus. Muss ich noch mehr sagen?",
                        "Robbers in the grove. You look strong. Need I say more?",
                        "Ich wusste, du kannst das. Hier, für dich.",
                        "I knew you could do it. Here, for you.",
                        "Freie Wege",
                        "Safe roads"
                    ),
                    R(
                        "Räuber haben mir die Stiefel geklaut. Während ich drinstand! Zeigst du es ihnen?",
                        "Robbers stole my boots. While I was wearing them! Will you teach them a lesson?",
                        "Barfuß, aber glücklich. Danke!",
                        "Barefoot, but happy. Thank you!",
                        "Meine schönen Stiefel",
                        "My lovely boots"
                    ),
                },
            },
            new Tat
            {
                Id = "goblins",
                Art = "besiegen",
                Bild = 76,
                Anzahl = 2,
                Platz = "feld",
                Name = X("Goblins verjagen", "Chase off goblins"),
                Schluss = X("Auf dem Feld ist wieder Ruhe.", "The field is quiet again."),
                Buch = X(
                    "Auf dem Feld südlich der Burg jagen Goblins die Hühner. Das muss aufhören.",
                    "Goblins are chasing the chickens in the field south of the castle. It has to stop."
                ),
                Reden = new[]
                {
                    R(
                        "Goblins sind auf dem Feld südlich der Burg und jagen unsere Hühner. Bitte jag sie fort.",
                        "Goblins are in the field south of the castle, chasing our chickens. Please chase them off.",
                        "Die Hühner legen wieder. Ich danke dir.",
                        "The hens are laying again. Thank you.",
                        "Goblins auf dem Feld",
                        "Goblins in the field"
                    ),
                    R(
                        "Auf dem Feld südlich der Burg sind Goblins. Wirf sie raus, es soll sich lohnen.",
                        "There are goblins in the field south of the castle. Throw them out, it will be worth your while.",
                        "Das Feld ist frei. Sehr gut.",
                        "The field is clear. Very good.",
                        "Runter vom Feld",
                        "Off the field"
                    ),
                    R(
                        "Ein Goblin hat meine Henne Berta gestohlen. Sie war die klügste von allen.",
                        "A goblin stole my hen Berta. She was the cleverest of them all.",
                        "Berta ist zurück? Dann gibt es heute keine Suppe.",
                        "Berta is back? Then there will be no soup today.",
                        "Die klügste Henne",
                        "The cleverest hen"
                    ),
                },
            },
            new Tat
            {
                Id = "brosche",
                Art = "bringen",
                Bild = 4758,
                Platz = "friedhof",
                Name = X("Verlorenes suchen", "Find something"),
                Schluss = X("Die Brosche ist wieder da.", "The brooch is back."),
                Buch = X("Die Brosche muss irgendwo auf dem alten Friedhof liegen.", "The brooch must lie somewhere in the old graveyard."),
                Reden = new[]
                {
                    R(
                        "Auf dem alten Friedhof habe ich meine Brosche verloren. Bringst du sie mir zurück?",
                        "I lost my brooch in the old graveyard. Will you bring it back?",
                        "Meine Brosche! Ich habe nicht mehr daran geglaubt.",
                        "My brooch! I had given up hope.",
                        "Die verlorene Brosche",
                        "The lost brooch"
                    ),
                    R(
                        "Meine Brosche liegt irgendwo auf dem alten Friedhof. Hol sie, es soll sich lohnen.",
                        "My brooch lies somewhere in the old graveyard. Fetch it, it will be worth your while.",
                        "Das ist sie. Danke.",
                        "That is the one. Thank you.",
                        "Verloren zwischen Gräbern",
                        "Lost among the graves"
                    ),
                    R(
                        "Ich habe auf dem alten Friedhof getanzt. Frag nicht. Jetzt ist meine Brosche weg.",
                        "I danced in the old graveyard. Do not ask. Now my brooch is gone.",
                        "Da ist sie ja! Und zum Tanzen sagst du niemandem ein Wort.",
                        "There it is! And not a word about the dancing.",
                        "Tanz auf dem Friedhof",
                        "Dance in the graveyard"
                    ),
                },
            },
            new Tat
            {
                Id = "nachricht",
                Art = "reden",
                Platz = "kapelle",
                Name = X("Nachricht bringen", "Deliver a message"),
                Schluss = X("Die Nachricht ist angekommen.", "The message has arrived."),
                Reden = new[]
                {
                    R(
                        "Ich habe eine Nachricht, die nicht warten kann. Bringst du sie für mich hin?",
                        "I have a message that cannot wait. Will you deliver it for me?",
                        "Noch heute? Das ist ja wunderbar! Danke dir.",
                        "Today? How wonderful! Thank you.",
                        "Eine Nachricht",
                        "A message",
                        "Eine Nachricht für mich? Sag, ich komme noch heute vorbei.",
                        "A message for me? Say I will come by today."
                    ),
                    R(
                        "Bring diese Nachricht hin und komm wieder. Mehr musst du nicht wissen.",
                        "Take this message there and come back. You need not know more.",
                        "Ein Ja? Gut. Sehr gut. Hier, für deine Mühe.",
                        "A yes? Good. Very good. Here, for your trouble.",
                        "Hin und zurück",
                        "There and back",
                        "Verstanden. Die Antwort ist Ja.",
                        "Understood. The answer is yes."
                    ),
                    R(
                        "Jemand schuldet mir noch einen Kuchen. Fragst du mal nach? Ich traue mich nicht.",
                        "Somebody still owes me a cake. Will you ask? I do not dare.",
                        "Gegessen? Na wunderbar. Dann backe ich eben einen neuen.",
                        "Eaten? Oh, splendid. Then I will just bake a new one.",
                        "Der Kuchen",
                        "The cake",
                        "Der Kuchen? Den habe ich gegessen. Er war sehr gut.",
                        "The cake? I ate it. It was very good."
                    ),
                },
            },
            new Tat
            {
                Id = "grumbar",
                Art = "boss",
                Bild = 38,
                Platz = "hain",
                Boss = X("Grumbar", "Grumbar"),
                Name = X("Boss besiegen", "Beat a boss"),
                Schluss = X("Grumbar ist besiegt.", "Grumbar is beaten."),
                Buch = X(
                    "Grumbar haust im Hain westlich vom Dorf. Er ist groß und schlecht gelaunt.",
                    "Grumbar dwells in the grove west of the village. He is big and in a bad mood."
                ),
                Reden = new[]
                {
                    R(
                        "Im Hain westlich vom Dorf haust Grumbar, und alle haben Angst. Nur du kannst ihn besiegen.",
                        "Grumbar dwells in the grove west of the village and everyone is afraid. Only you can beat him.",
                        "Grumbar ist besiegt! Heute Abend wird gefeiert.",
                        "Grumbar is beaten! Tonight we celebrate.",
                        "Grumbar",
                        "Grumbar"
                    ),
                    R(
                        "Grumbar sitzt im Hain westlich vom Dorf. Er ist groß, er ist stark, und er muss weg.",
                        "Grumbar sits in the grove west of the village. He is big, he is strong, and he has to go.",
                        "Er war groß. Du warst größer.",
                        "He was big. You were bigger.",
                        "Der Schrecken im Hain",
                        "Terror of the grove"
                    ),
                    R(
                        "Grumbar hat mich einen Zwerg genannt. Mich! Bring ihm Manieren bei.",
                        "Grumbar called me a dwarf. Me! Teach him some manners.",
                        "Hat er sich entschuldigt? Nein? Dann eben so.",
                        "Did he apologise? No? Well, this will do.",
                        "Manieren für Grumbar",
                        "Manners for Grumbar"
                    ),
                },
            },
            new Tat
            {
                Id = "besiegen",
                Art = "besiegen",
                Schluss = X("Die Gegend ist wieder sicher.", "The area is safe again."),
                Reden = new[]
                {
                    R(
                        "Da draußen treibt sich Gesindel herum, und keiner traut sich mehr vor die Tür. Hilfst du uns?",
                        "Vermin roam out there and nobody dares to leave the house. Will you help us?",
                        "Endlich können wir wieder ruhig schlafen. Danke!",
                        "At last we can sleep soundly again. Thank you!",
                        "Hilfe gesucht",
                        "Help wanted"
                    ),
                    R(
                        "Ich habe Arbeit für dich. Gefährlich, aber gut bezahlt. Machst du es?",
                        "I have work for you. Dangerous, but well paid. Will you do it?",
                        "Gute Arbeit. Hier ist dein Lohn.",
                        "Good work. Here is your pay.",
                        "Gefährliche Arbeit",
                        "Dangerous work"
                    ),
                    R(
                        "Ich würde ja selbst gehen. Aber mein Rücken! Machst du das für mich?",
                        "I would go myself. But my back! Will you do it for me?",
                        "Mein Rücken ist dir sehr dankbar. Und ich auch.",
                        "My back is very grateful. And so am I.",
                        "Mein armer Rücken",
                        "My poor back"
                    ),
                },
            },
            new Tat
            {
                Id = "bringen",
                Art = "bringen",
                Schluss = X("Alles ist wieder, wo es hingehört.", "Everything is back where it belongs."),
                Reden = new[]
                {
                    R(
                        "Ich habe etwas verloren, das mir sehr wichtig ist. Hilfst du mir suchen?",
                        "I have lost something very dear to me. Will you help me find it?",
                        "Du hast es gefunden! Vielen Dank.",
                        "You found it! Thank you so much.",
                        "Verloren und gesucht",
                        "Lost and wanted"
                    ),
                    R(
                        "Mir fehlt etwas. Hol es mir, es soll sich lohnen.",
                        "I am missing something. Fetch it and I will make it worth your while.",
                        "Genau das. Danke.",
                        "Just the thing. Thank you.",
                        "Ein kleiner Gefallen",
                        "A small favour"
                    ),
                    R(
                        "Eben hatte ich es noch. Dann kam eine Ziege. Den Rest kannst du dir denken.",
                        "I had it a moment ago. Then came a goat. You can guess the rest.",
                        "Da ist es ja! Die Ziege streitet alles ab.",
                        "There it is! The goat denies everything.",
                        "Die Ziege war es",
                        "The goat did it"
                    ),
                },
            },
            new Tat
            {
                Id = "boss",
                Art = "boss",
                Schluss = X("Der Schrecken hat ein Ende.", "The terror is over."),
                Reden = new[]
                {
                    R(
                        "Ein Ungeheuer macht die Gegend unsicher. Nur du kannst es besiegen.",
                        "A monster haunts the area. Only you can beat it.",
                        "Du hast es geschafft! Heute Abend wird gefeiert.",
                        "You did it! Tonight we celebrate.",
                        "Das Ungeheuer",
                        "The monster"
                    ),
                    R(
                        "Er ist groß, er ist stark, und er muss weg. Traust du dir das zu?",
                        "He is big, he is strong, and he has to go. Are you up to it?",
                        "Er war groß. Du warst größer.",
                        "He was big. You were bigger.",
                        "Groß und gemein",
                        "Big and mean"
                    ),
                    R(
                        "Er hat mich einen Zwerg genannt. Mich! Bring ihm Manieren bei.",
                        "He called me a dwarf. Me! Teach him some manners.",
                        "Hat er sich entschuldigt? Nein? Dann eben so.",
                        "Did he apologise? No? Well, this will do.",
                        "Eine Frage der Ehre",
                        "A matter of honour"
                    ),
                },
            },
        };
        public static readonly Lohn[] Loehne =
        {
            new Lohn
            {
                Id = "gold",
                Bild = 6051,
                Gold = 500,
                Erfahrung = 500,
                Name = X("Ein Beutel Gold", "A bag of gold"),
            },
            new Lohn
            {
                Id = "schatz",
                Bild = 5200,
                Gold = 2000,
                Erfahrung = 500,
                Name = X("Ein kleiner Schatz", "A small treasure"),
            },
            new Lohn
            {
                Id = "trank",
                Bild = 5145,
                Ding = 5145,
                Gold = 100,
                Erfahrung = 500,
                Name = X("Ein Heiltrank", "A healing potion"),
            },
            new Lohn
            {
                Id = "schwert",
                Bild = 7906,
                Ding = 7906,
                Gold = 100,
                Erfahrung = 500,
                Name = X("Ein Schwert", "A sword"),
            },
            new Lohn
            {
                Id = "schild",
                Bild = 2770,
                Ding = 2770,
                Gold = 100,
                Erfahrung = 500,
                Name = X("Ein Schild", "A shield"),
            },
            new Lohn
            {
                Id = "ring",
                Bild = 7297,
                Ding = 7297,
                Gold = 100,
                Erfahrung = 500,
                Name = X("Ein Ring, der schnell macht", "A ring that makes you fast"),
            },
        };
        static readonly Text Ja = X("Ich mache das", "I will do it"),
            Spaeter = X("Später vielleicht", "Maybe later"),
            Gern = X("Gern geschehen", "You are welcome"),
            Hier = X("Hier, bitte", "Here you are"),
            Frage = X("Und, hast du es gefunden?", "Well, did you find it?"),
            Bote = X("Ich bringe eine Nachricht", "I bring a message");

        public static string G(Zeile z, string f) => z != null && z.TryGetValue(f, out var s) ? (s ?? "").Trim() : "";

        public static Zeile Geber(Werte w) => w.Liste("leute").FirstOrDefault(p => G(p, "id") == "p1");

        static Zeile Schritt(Werte w, string id) => w.Liste("schritte").FirstOrDefault(s => G(s, "id") == id);

        public static bool Passt(Werte w)
        {
            var l = w.Liste("schritte");
            if (
                Geber(w) == null
                || l.Count < 2
                || l.Count > 3
                || G(l[0], "id") != "s1"
                || G(l[0], "art") != "reden"
                || G(l[1], "id") != "s2"
            )
                return false;
            string a = G(l[1], "art");
            return a == "bringen"
                ? l.Count == 2
                : l.Count == 3
                    && G(l[2], "id") == "s3"
                    && G(l[2], "art") == "reden"
                    && (a == "boss" || a == "besiegen" && G(l[1], "wo") != "ueberall" || a == "reden" && Zweiter(w) != null);
        }

        public static Platz WelcherPlatz(string ort) => Plaetze.FirstOrDefault(p => p.Ort == ort);

        public static Zeile Zweiter(Werte w) => w.Liste("leute").FirstOrDefault(p => G(p, "id") == "p2");

        public static string Tatort(Werte w)
        {
            var s = Schritt(w, "s2");
            return G(s, "art") == "reden" ? G(Zweiter(w), "ort") : G(s, "ort");
        }

        static string Welches(Zeile s) => G(s, "art") == "bringen" ? G(s, "ding") : G(s, "kreatur");

        public static Tat Welche(Werte w)
        {
            var s = Schritt(w, "s2");
            string art = G(s, "art");
            if (art == "reden")
                return Taten.First(t => t.Id == "nachricht");
            return Taten.FirstOrDefault(t =>
                t.Art == art
                && t.Platz != null
                && t.Bild.ToString() == Welches(s)
                && Plaetze.First(p => p.Id == t.Platz).Ort == G(s, "ort")
                && (t.Boss == null || G(s, "name") == t.Boss.De)
            ) ?? Taten.First(t => t.Id == art);
        }

        public static Zeile Aufgabe(Werte w) => Schritt(w, "s2");

        static (Zeile z, string feld) Dank(Werte w)
        {
            var s = Schritt(w, "s2");
            return G(s, "art") == "bringen" ? (s, "dank") : (Schritt(w, "s3"), "text");
        }

        static (Zeile z, string feld) Platzfuer(Werte w, string was)
        {
            switch (was)
            {
                case "name":
                case "sonst":
                case "danach":
                    return (Geber(w), was);
                case "bitte":
                    return (Schritt(w, "s1"), "text");
                case "dank":
                    return Dank(w);
                case "antwort":
                    return G(Schritt(w, "s2"), "art") == "reden" ? (Schritt(w, "s2"), "text") : (null, null);
                case "boss":
                    return (Schritt(w, "s2"), "name");
                case "buch":
                    return (Schritt(w, "s2"), "aufgabe");
                case "titel":
                case "schluss":
                    return (w.Einzeln, was);
                default:
                    throw new ArgumentException(was);
            }
        }

        static IEnumerable<Text> Bekannt(string was)
        {
            var r = Taten.SelectMany(t => t.Reden);
            switch (was)
            {
                case "name":
                    return Leute.Select(l => l.Name);
                case "sonst":
                    return Leute.Select(l => l.Sonst);
                case "danach":
                    return Leute.Select(l => l.Danach);
                case "bitte":
                    return r.Select(x => x.Bitte);
                case "dank":
                    return r.Select(x => x.Dank);
                case "antwort":
                    return r.Select(x => x.Antwort).Where(x => x != null);
                case "titel":
                    return r.Select(x => x.Titel);
                case "boss":
                    return Taten.Select(t => t.Boss).Where(x => x != null);
                case "buch":
                    return Taten.Select(t => t.Buch).Where(x => x != null);
                default:
                    return Taten.Select(t => t.Schluss);
            }
        }

        public static string Lies(Werte w, string was)
        {
            var (z, f) = Platzfuer(w, was);
            if (z == null)
                return "";
            string a = G(z, T.Deutsch ? f : f + "_en");
            return a != "" ? a : G(z, T.Deutsch ? f + "_en" : f);
        }

        static void Setz(Werte w, string was, Text t)
        {
            var (z, f) = Platzfuer(w, was);
            if (z == null)
                return;
            z[f] = t?.De ?? "";
            z[f + "_en"] = t?.En ?? "";
        }

        static bool Eigen(Werte w, string was)
        {
            var (z, f) = Platzfuer(w, was);
            return z != null
                && (G(z, f) != "" || G(z, f + "_en") != "")
                && !Bekannt(was).Any(t => t.De == G(z, f) && t.En == G(z, f + "_en"));
        }

        static void Rat(Werte w, string was, Text t)
        {
            if (!Eigen(w, was))
                Setz(w, was, t);
        }

        public static int Ton(Werte w)
        {
            var r = Welche(w).Reden;
            string b = G(Schritt(w, "s1"), "text");
            var (z, f) = Dank(w);
            return Array.FindIndex(r, x => x.Bitte.De == b && x.Dank.De == G(z, f));
        }

        public static Mensch WelcherMensch(Zeile p) => Leute.FirstOrDefault(l => l.Bild.ToString() == G(p, "aussehen"));

        public static Lohn WelcherLohn(Werte w) =>
            Loehne.FirstOrDefault(l =>
                l.Gold.ToString() == w["gold"]
                && l.Erfahrung.ToString() == w["erfahrung"]
                && (l.Ding == 0 ? "" : l.Ding.ToString()) == w["ding"]
            );

        public static Werte Neu()
        {
            var v = Bauer.Vorlage("quest");
            var w = Bauer.Vorgaben(v);
            var p = Bauer.NeueZeile(v.Felder.First(f => f.Id == "leute"));
            p["id"] = "p1";
            w.Liste("leute").Add(p);
            w["titel"] = "";
            w.Liste("schritte")
                .Add(
                    Questvorlage.Schritt(
                        "s1",
                        "reden",
                        "wer",
                        "p1",
                        "a1",
                        Ja.De,
                        "a1_en",
                        Ja.En,
                        "a2",
                        Spaeter.De,
                        "a2_en",
                        Spaeter.En,
                        "a2_dann",
                        "bleib"
                    )
                );
            w.Liste("schritte").Add(Questvorlage.Schritt("s2", "besiegen"));
            Wer(w, "enno");
            Wo(w, "burghof");
            Was(w, "woelfe");
            Belohne(w, "gold");
            return w;
        }

        static void Spielname(Werte w, string bisher)
        {
            var p = Geber(w);
            if (!string.IsNullOrEmpty(bisher) && (G(p, "name") == bisher || G(p, "name_en") == bisher))
                Setz(w, "name", null);
        }

        public static void Wer(Werte w, string id, string bisher = null)
        {
            Spielname(w, bisher);
            var l = Leute.First(x => x.Id == id);
            Geber(w)["aussehen"] = l.Bild.ToString();
            Rat(w, "name", l.Name);
            Rat(w, "sonst", l.Sonst);
            Rat(w, "danach", l.Danach);
            Empfaenger(w);
        }

        public static void Aussehen(Werte w, int nummer, string name, string bisher = null)
        {
            var l = Leute.FirstOrDefault(x => x.Bild == nummer);
            if (l != null)
            {
                Wer(w, l.Id, bisher);
                return;
            }
            Spielname(w, bisher);
            Geber(w)["aussehen"] = nummer.ToString();
            if (!Eigen(w, "name"))
            {
                Setz(w, "name", null);
                Schreib(w, "name", name);
            }
            Empfaenger(w);
        }

        public static void Wo(Werte w, string id)
        {
            Geber(w)["ort"] = Plaetze.First(p => p.Id == id).Ort;
            Empfaenger(w);
        }

        public static void Stelle(Werte w, bool geber, Ort o)
        {
            if (geber)
                Geber(w)["ort"] = o.ToString();
            else if (G(Aufgabe(w), "art") == "reden")
                Zweiter(w)["ort"] = o.ToString();
            else
                Aufgabe(w)["ort"] = o.ToString();
            Empfaenger(w);
            if (!geber)
                Texte(w);
        }

        static void Empfaenger(Werte w)
        {
            var p = Zweiter(w);
            if (p == null)
                return;
            var g = Geber(w);
            if (G(p, "aussehen") == G(g, "aussehen") || G(p, "aussehen") == "")
                Empfang(
                    w,
                    new[] { "agnes", "mathilda" }.Select(i => Leute.First(l => l.Id == i)).First(l => l.Bild.ToString() != G(g, "aussehen"))
                );
            if (G(p, "ort") == "" || G(p, "ort") == G(g, "ort"))
                p["ort"] = Plaetze.First(x => (x.Id == "kapelle" || x.Id == "dorf") && x.Ort != G(g, "ort")).Ort;
        }

        static void Empfang(Werte w, Mensch l)
        {
            var p = Zweiter(w);
            p["aussehen"] = l.Bild.ToString();
            void S(string f, Text t)
            {
                p[f] = t.De;
                p[f + "_en"] = t.En;
            }
            S("name", l.Name);
            S("sonst", l.Danach);
            S("danach", l.Danach);
        }

        public static void Wen(Werte w, int nummer, string name)
        {
            var l = Leute.FirstOrDefault(x => x.Bild == nummer);
            if (l != null)
                Empfang(w, l);
            else
            {
                var p = Zweiter(w);
                p["aussehen"] = nummer.ToString();
                p["name"] = p["name_en"] = name;
                p["sonst"] = p["sonst_en"] = p["danach"] = p["danach_en"] = "";
            }
            Empfaenger(w);
        }

        public static void Was(Werte w, string id)
        {
            var t = Taten.First(x => x.Id == id && x.Platz != null);
            int ton = Math.Max(0, Ton1(w));
            string dank = null,
                danken = null;
            if (Eigen(w, "dank"))
            {
                var (z, f) = Dank(w);
                dank = G(z, f);
                danken = G(z, f + "_en");
            }
            string ort = Plaetze.First(p => p.Id == t.Platz).Ort;
            w.Listen["schritte"] = w.Liste("schritte").Take(1).ToList();
            w.Listen["leute"] = w.Liste("leute").Where(p => G(p, "id") == "p1").ToList();
            var l = w.Liste("schritte");
            if (t.Art == "besiegen")
                l.Add(Questvorlage.Schritt("s2", "besiegen", "kreatur", t.Bild.ToString(), "anzahl", t.Anzahl.ToString(), "ort", ort));
            else if (t.Art == "boss")
                l.Add(
                    Questvorlage.Schritt(
                        "s2",
                        "boss",
                        "kreatur",
                        t.Bild.ToString(),
                        "ort",
                        ort,
                        "name",
                        t.Boss.De,
                        "name_en",
                        t.Boss.En,
                        "leben",
                        BossLeben,
                        "schaden",
                        BossSchaden,
                        "gefolge",
                        "0"
                    )
                );
            else if (t.Art == "bringen")
                l.Add(
                    Questvorlage.Schritt(
                        "s2",
                        "bringen",
                        "ding",
                        t.Bild.ToString(),
                        "anzahl",
                        "1",
                        "liegt",
                        "1",
                        "ort",
                        ort,
                        "wer",
                        "p1",
                        "text",
                        Frage.De,
                        "text_en",
                        Frage.En,
                        "knopf",
                        Hier.De,
                        "knopf_en",
                        Hier.En
                    )
                );
            else
            {
                var p = Bauer.NeueZeile(Bauer.Vorlage("quest").Felder.First(f => f.Id == "leute"));
                p["id"] = "p2";
                p["aussehen"] = "";
                w.Liste("leute").Add(p);
                Empfaenger(w);
                l.Add(Questvorlage.Schritt("s2", "reden", "wer", "p2", "a1", Bote.De, "a1_en", Bote.En));
            }
            if (t.Art != "bringen")
                l.Add(Questvorlage.Schritt("s3", "reden", "wer", "p1", "a1", Gern.De, "a1_en", Gern.En));
            if (dank != null)
            {
                var (z, f) = Dank(w);
                z[f] = dank;
                z[f + "_en"] = danken;
            }
            Texte(w, ton);
        }

        static int Ton1(Werte w)
        {
            string b = G(Schritt(w, "s1"), "text");
            foreach (var t in Taten)
            {
                int i = Array.FindIndex(t.Reden, r => r.Bitte.De == b);
                if (i >= 0)
                    return i;
            }
            return 0;
        }

        static void Texte(Werte w, int ton = -1)
        {
            if (ton < 0)
                ton = Ton1(w);
            var t = Welche(w);
            var r = t.Reden[ton];
            Rat(w, "bitte", r.Bitte);
            Rat(w, "dank", r.Dank);
            if (r.Antwort != null)
                Rat(w, "antwort", r.Antwort);
            Rat(w, "titel", r.Titel);
            Rat(w, "buch", t.Buch);
            Rat(w, "schluss", t.Schluss);
        }

        public static void Kreatur(Werte w, int nummer)
        {
            var s = Aufgabe(w);
            s["kreatur"] = nummer.ToString();
            if (G(s, "art") == "besiegen" && Hoechstens.TryGetValue(nummer, out int n) && int.TryParse(G(s, "anzahl"), out int k) && k > n)
                s["anzahl"] = n.ToString();
            Texte(w);
        }

        public static void Ding(Werte w, int nummer)
        {
            Aufgabe(w)["ding"] = nummer.ToString();
            Texte(w);
        }

        public static void Anzahl(Werte w, int n) => Aufgabe(w)["anzahl"] = Math.Max(1, Math.Min(8, n)).ToString();

        public static void Sage(Werte w, int ton)
        {
            var t = Welche(w);
            var r = t.Reden[ton];
            Setz(w, "bitte", r.Bitte);
            Setz(w, "dank", r.Dank);
            if (r.Antwort != null)
                Setz(w, "antwort", r.Antwort);
            Rat(w, "titel", r.Titel);
        }

        public static void Belohne(Werte w, string id)
        {
            var l = Loehne.First(x => x.Id == id);
            w["gold"] = l.Gold.ToString();
            w["erfahrung"] = l.Erfahrung.ToString();
            w["ding"] = l.Ding == 0 ? "" : l.Ding.ToString();
        }

        public static void Titel(Werte w, int i) => Setz(w, "titel", Welche(w).Reden[i].Titel);

        public static void Schreib(Werte w, string was, string text)
        {
            text = (text ?? "").Replace("\r", "").Trim();
            var (z, f) = Platzfuer(w, was);
            if (z == null)
                return;
            var t = Bekannt(was).FirstOrDefault(x => x.Hier == text);
            if (t != null)
            {
                Setz(w, was, t);
                return;
            }
            z[T.Deutsch ? f : f + "_en"] = text;
            z[T.Deutsch ? f + "_en" : f] = "";
            if (was == "boss")
                Texte(w);
        }

        public static string Dazu(Werte w, string art)
        {
            var l = w.Liste("schritte");
            int n = 1;
            while (l.Any(s => G(s, "id") == "s" + n))
                n++;
            string id = "s" + n;
            var orte = new HashSet<string>(l.Select(s => G(s, "ort")));
            var arten = new HashSet<string>(l.Select(s => G(s, "kreatur")));
            var t = Taten.Where(x => x.Art == art && x.Platz != null).OrderBy(x => arten.Contains(x.Bild.ToString()) ? 1 : 0).First();
            var ort = Plaetze.Where(p => p.Ziel && !orte.Contains(p.Ort)).OrderBy(p => p.Id == t.Platz ? 0 : 1).First();
            bool passt = ort.Id == t.Platz;
            var neu =
                art == "boss"
                    ? Questvorlage.Schritt(
                        id,
                        "boss",
                        "kreatur",
                        t.Bild.ToString(),
                        "ort",
                        ort.Ort,
                        "name",
                        t.Boss.De,
                        "name_en",
                        t.Boss.En,
                        "leben",
                        BossLeben,
                        "schaden",
                        BossSchaden,
                        "gefolge",
                        "0"
                    )
                    : Questvorlage.Schritt(id, "besiegen", "kreatur", t.Bild.ToString(), "anzahl", t.Anzahl.ToString(), "ort", ort.Ort);
            if (passt)
            {
                neu["aufgabe"] = t.Buch.De;
                neu["aufgabe_en"] = t.Buch.En;
            }
            bool amEnde = l.Count > 1 && (G(l[l.Count - 1], "art") == "reden" || G(l[l.Count - 1], "art") == "bringen");
            l.Insert(amEnde ? l.Count - 1 : l.Count, neu);
            return id;
        }

        public static readonly int[] Leichte =  { 512, 570, 273, 260, 259, 76, 514 },
            Fundstuecke =  { 4758, 5166, 6031, 6028, 5200, 4998, 6034, 4303 },
            Bosse =  { 38, 536, 273, 76, 570, 571 };
        public static readonly Dictionary<int, int> Hoechstens = new Dictionary<int, int>
        {
            { 512, 3 },
            { 570, 3 },
            { 273, 3 },
            { 260, 3 },
            { 259, 2 },
            { 76, 2 },
            { 514, 2 },
        };
        public const string BossLeben = "1",
            BossSchaden = "0.5";

        public static bool Schwer(Werte w)
        {
            var s = Aufgabe(w);
            int.TryParse(G(s, "kreatur"), out int k);
            int.TryParse(G(s, "anzahl"), out int n);
            return G(s, "art") == "boss"
                ? !Bosse.Contains(k)
                : G(s, "art") == "besiegen" && (!Hoechstens.TryGetValue(k, out int h) || n > h);
        }
    }
}
