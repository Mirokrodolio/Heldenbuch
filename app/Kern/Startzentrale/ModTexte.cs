using System.Collections.Generic;

namespace Ancaria.Kern.Startzentrale
{
    public static class ModTexte
    {
        public const string Mods = "https://github.com/kirides/sacred-gear-mods",
            Bild = "https://github.com/kirides/sacred-bild",
            Verwalter = "https://github.com/kirides/sacred-mod-manager",
            Rebornseite = "https://github.com/kirides/sacred-gear-reborn-decomp";

        struct E
        {
            public string N1,
                N2,
                D,
                En;
            public string Gruppe;
        }

        static readonly Dictionary<string, E> Alle = new Dictionary<string, E>();

        static void X(string id, string gruppe, string n1, string n2, string d, string en) =>
            Alle[id] = new E
            {
                Gruppe = gruppe,
                N1 = n1,
                N2 = n2,
                D = d,
                En = en,
            };

        public static string Kurz(string id) => Alle.TryGetValue(id, out var e) ? T.X(e.D, e.En) : null;

        public static string ImOriginal(string id)
        {
            switch (id)
            {
                case "layout":
                    return T.X(
                        "Mit der Grafik „Original“ kannst du nur die Fenster von Mods verschieben. Die Fenster des Spiels bleiben, wo sie sind.",
                        "With the “Original” graphics you can only move the windows of mods. The game's own windows stay where they are."
                    );
                case "beastmaster":
                    return T.X(
                        "Mit der Grafik „Original“ sind deine Tiere so groß wie die wilden und wachsen nicht.",
                        "With the “Original” graphics your animals are as big as the wild ones and do not grow."
                    );
                case "companions":
                    return T.X(
                        "Mit der Grafik „Original“ sind alle Begleiter gleich groß, und manche Gestalten, zum Beispiel Oger, bleiben ganz weiß.",
                        "With the “Original” graphics all companions are the same size, and some bodies, such as ogres, stay plain white."
                    );
                case "town-portal":
                    return T.X(
                        "Mit der Grafik „Original“ sieht die Rolle aus wie eine gewöhnliche Schriftrolle.",
                        "With the “Original” graphics the scroll looks like an ordinary one."
                    );
                case "ancaria-arena":
                    return T.X(
                        "Mit der Grafik „Original“ sind Bosse nur so groß wie sonst im Spiel, und der Schatzgegner ist nicht golden.",
                        "With the “Original” graphics bosses are only as big as elsewhere in the game, and the treasure enemy is not golden."
                    );
                case "ancaria-platzieren":
                    return T.X(
                        "Mit der Grafik „Original“ leuchtet die gewählte Figur nicht golden.",
                        "With the “Original” graphics the chosen figure does not glow gold."
                    );
                case "ancaria-questreihe":
                    return T.X(
                        "Mit der Grafik „Original“ sehen die Geister des Chors aus wie lebende Menschen.",
                        "With the “Original” graphics the ghosts of the choir look like living people."
                    );
                case "ancaria-schatten":
                    return T.X(
                        "Mit der Grafik „Original“ ist der Schatten nicht dunkel gefärbt. Du erkennst ihn an seinem Namen.",
                        "With the “Original” graphics the shadow is not tinted dark. You can tell it by its name."
                    );
                default:
                    return null;
            }
        }

        public static string Name(string id) => Alle.TryGetValue(id, out var e) ? T.X(e.N1, e.N2) : null;

        public static string Gruppe(string id) =>
            Alle.TryGetValue(id, out var e) ? e.Gruppe
            : id.StartsWith("ancaria-") ? "werkstatt"
            : "sonst";

        public static string GruppenText(string g) =>
            g == "werkstatt" ? "Ancaria-Werkstatt"
            : g == "bequem" ? T.X("Bequemer spielen", "Comfort")
            : g == "spiel" ? T.X("Neues im Spiel", "New things to do")
            : g == "regeln" ? T.X("Regeln ändern", "Change the rules")
            : g == "netz" ? T.X("Für das Netzspiel", "For network games")
            : g == "modder" ? T.X("Für Modder", "For modders")
            : T.X("Sonstige", "Other");

        public static readonly string[] Gruppen = { "werkstatt", "bequem", "spiel", "regeln", "netz", "modder", "sonst" };

        static ModTexte()
        {
            const string B = "bequem",
                S = "spiel",
                R = "regeln",
                N = "netz",
                M = "modder",
                W = "werkstatt";
            X(
                "ancaria-menue",
                W,
                "Ancaria-Menü",
                "Ancaria menu",
                "Im Spiel Esc, dann „Mods“: ein Fenster für Mods, Cheats und alles andere von uns.",
                "In the game press Esc, then “Mods”: one window for mods, cheats and everything else of ours."
            );
            X(
                "ancaria-cheats",
                W,
                "Cheats",
                "Cheats",
                "Unverwundbar, Gold, Stufen, jeder Gegenstand, Künste und Reisen. Alles mit der Maus, nur allein.",
                "God mode, gold, levels, any item, arts and travel. All by mouse, single player only."
            );
            X(
                "ancaria-mods",
                W,
                "Mods im Spiel",
                "Mods in the game",
                "Alle Mods auf einen Blick, Updates und Mod-Auswahl, direkt im Spiel.",
                "All mods at a glance, updates and mod selections, right in the game."
            );
            X(
                "ancaria-bugfix",
                W,
                "Bugfix-Paket",
                "Bugfix package",
                "Behebt bekannte Fehler in Quests und Belohnungen.",
                "Fixes known bugs in quests and rewards."
            );
            X(
                "ancaria-arena",
                W,
                "Arena von Ancaria",
                "Arena of Ancaria",
                "Kämpfe gegen immer stärkere Wellen, mit Bossen und Beute.",
                "Fight ever stronger waves, with bosses and loot."
            );
            X(
                "ancaria-platzieren",
                W,
                "Figuren aufstellen",
                "Place figures",
                "Stell Figuren, Gegner und Händler mit der Maus in die Welt. Im Buch wird daraus dein Mod.",
                "Put figures, enemies and merchants into the world with the mouse. The book turns them into your mod."
            );
            X(
                "ancaria-armalion",
                W,
                "Armalion in Ancaria",
                "Armalion in Ancaria",
                "Der Anfang von Armalion, spielbar in Sacred: das alte Dorf, dunkel und nah wie 2001. Nur allein, nicht weitergeben.",
                "The beginning of Armalion, playable in Sacred: the old village, dark and close as in 2001. Single player only, do not pass it on."
            );
            X(
                "ancaria-lupe",
                W,
                "Modder-Lupe",
                "Modder's magnifier",
                "Zeigt Nummer, Name und Ort von allem unter der Maus.",
                "Shows number, name and place of whatever is under the mouse."
            );
            X(
                "ancaria-nachschub",
                W,
                "Gegner-Nachschub",
                "Enemy respawn",
                "Stell ein, wie schnell Gegner wiederkommen.",
                "Choose how fast enemies come back."
            );
            X(
                "ancaria-schatten",
                W,
                "Schattenhelden",
                "Shadow heroes",
                "Der Held eines Freundes lauert dir als Boss auf.",
                "A friend's hero waits for you as a boss."
            );
            X(
                "ancaria-album",
                W,
                "Sammelalbum",
                "Collector's album",
                "Alle Sets als Album. Was du findest, wird eingeklebt.",
                "All sets as an album. What you find is added."
            );
            X(
                "ancaria-chronik",
                W,
                "Heldenchronik",
                "Hero's Chronicle",
                "Schreibt mit, was dein Held erlebt, und erzählt es als Buch.",
                "Records what your hero lives through and tells it as a book."
            );
            X(
                "ancaria-handykarte",
                W,
                "Handykarte",
                "Phone map",
                "Zeigt deinen Helden live auf einer Karte im Handy, über die Seite Handykarte.",
                "Shows your hero live on a map on your phone, through the Phone map page."
            );
            X(
                "ancaria-heckenstadt",
                W,
                "Heckenstadt",
                "Heckenstadt",
                "Die Stadt aus Armalion als Reiseziel. Der Fuhrmann in Heckenheim am Portal bringt dich hin. Nur allein.",
                "The town from Armalion as a place to visit. The carter in Heckenheim by the portal takes you there. Single player only."
            );
            X(
                "ancaria-questreihe",
                W,
                "Die stumme Glocke",
                "The Silent Bell",
                "Sechs neue Aufgaben rund um Schönblick. Magda wartet dort am Brunnen.",
                "Six new quests around Bellevue. Magda waits there by the well."
            );
            X(
                "ancaria-zufall",
                W,
                "Zufalls-Ancaria",
                "Random Ancaria",
                "Ein Startwort mischt Gegner, Händler und Beute neu. Nur allein.",
                "One word reshuffles enemies, merchants and loot. Single player only."
            );
            X(
                "ancaria-werkbank",
                W,
                "Live-Helfer",
                "Live helper",
                "Für Modder: lädt deinen Mod im laufenden Spiel neu, sobald du ihn änderst.",
                "For modders: reloads your mod in the running game when you change it."
            );
            X(
                "ancaria-start",
                W,
                "Verbindung zum Launcher",
                "Link to the launcher",
                "Damit der Launcher deine laufende Partie holen und ändern kann.",
                "Lets the launcher fetch and change your running game."
            );
            X(
                "sacred-theme",
                B,
                "Sacred-Look",
                "Sacred look",
                "Gibt den Fenstern der anderen Mods das Aussehen des Spiels.",
                "Makes the windows of other mods look like the game."
            );
            X(
                "better-saveload",
                B,
                "Besseres Speichern",
                "Better save screen",
                "Neuer Bildschirm zum Speichern und Laden mit Bild, Held und Suche.",
                "A new save and load screen with picture, hero and search."
            );
            X(
                "key-bindings",
                B,
                "Tasten belegen",
                "Key bindings",
                "Jede Taste des Spiels lässt sich ändern.",
                "Change every key of the game."
            );
            X(
                "autosave",
                B,
                "Automatisch speichern",
                "Autosave",
                "Speichert alle paar Minuten auf eigenen Plätzen.",
                "Saves every few minutes into its own slots."
            );
            X(
                "item-compare",
                B,
                "Gegenstände vergleichen",
                "Item comparison",
                "Zeigt beim Drüberfahren, was besser und was schlechter ist.",
                "Hover an item to see what gets better or worse."
            );
            X(
                "lootfilter",
                B,
                "Beutefilter",
                "Loot filter",
                "Hebt nur auf, was du haben willst. Taste F5.",
                "Picks up only what you want. Press F5."
            );
            X(
                "lootlog",
                B,
                "Beuteliste",
                "Loot log",
                "Schreibt mit, was gefallen ist und was du genommen hast. Taste F3.",
                "Keeps a list of what dropped and what you took. Press F3."
            );
            X(
                "improved-shops",
                B,
                "Bessere Händler",
                "Better merchants",
                "Händler haben ab und zu gute Stücke für deine Stufe.",
                "Merchants sometimes stock good items for your level."
            );
            X(
                "art-bars",
                B,
                "Mehr Kampfkunst-Leisten",
                "More combat art bars",
                "Bis zu drei zusätzliche Leisten für Kampfkünste und Zauber.",
                "Up to three extra bars for combat arts and spells."
            );
            X(
                "town-portal",
                B,
                "Stadtportal",
                "Town portal",
                "Eine Schriftrolle bringt dich zu einem Portal und wieder zurück.",
                "A scroll takes you to a portal and back again."
            );
            X(
                "minimap",
                B,
                "Minikarte",
                "Minimap",
                "Kleine runde Karte, die dem Helden folgt.",
                "A small round map that follows your hero."
            );
            X(
                "buffwatch",
                B,
                "Zauber im Blick",
                "Buff watch",
                "Zeigt, welche Zauber auf dir liegen und wie lange noch.",
                "Shows the spells on you and how long they last."
            );
            X(
                "layout",
                B,
                "Fenster verschieben",
                "Move windows",
                "Mit gehaltener Alt-Taste schiebst du Fenster, wohin du willst.",
                "Hold Alt to move windows where you want them."
            );
            X(
                "shared-stash",
                B,
                "Gemeinsame Truhe",
                "Shared stash",
                "Eine Truhe für alle deine Helden. Danach speichern nicht vergessen.",
                "One chest for all your heroes. Remember to save afterwards."
            );
            X(
                "sessiontracker",
                B,
                "Sitzung im Blick",
                "Session tracker",
                "Spielzeit, Gold und Erfahrung pro Stunde. Taste F2.",
                "Play time, gold and experience per hour. Press F2."
            );
            X(
                "damagemeter",
                B,
                "Schadensmesser",
                "Damage meter",
                "Zeigt, wie viel Schaden du machst und einsteckst.",
                "Shows how much damage you deal and take."
            );
            X(
                "name-editor",
                B,
                "Bunte Namen",
                "Name editor",
                "Heldennamen mit Farben und kleinen Bildern.",
                "Hero names with colors and little pictures."
            );
            X(
                "weapon-veils",
                M,
                "Beispiel: Waffenschimmer",
                "Example: weapon veils",
                "Ein Beispiel für Modder: vier Waffen mit Nebel und Schimmer.",
                "An example for modders: four weapons with mist and glow."
            );
            X(
                "item-effects",
                M,
                "Beispiel: Blitz und Giftnebel",
                "Example: thunder and poison mist",
                "Ein Beispiel für Modder: ein Hammer mit Blitzen und ein Set mit Giftnebel.",
                "An example for modders: a hammer with lightning and a set with poison mist."
            );
            X(
                "beastmaster",
                S,
                "Tierbegleiter",
                "Beastmaster",
                "Wölfe, Bären und andere Tiere ziehen mit dir.",
                "Wolves, bears and other animals travel with you."
            );
            X(
                "companions",
                S,
                "Heldengruppe",
                "Companions",
                "Nimm weitere Helden mit. Wer entlassen wird, verschwindet samt Ausrüstung.",
                "Bring more heroes along. Dismissed ones vanish with their gear."
            );
            X(
                "bounty",
                S,
                "Kopfgelder",
                "Bounty board",
                "Aufträge für jeden Tag und jede Woche, mit Belohnung.",
                "Daily and weekly hunts with rewards."
            );
            X(
                "world-events",
                S,
                "Weltereignisse",
                "World events",
                "Orkjagden mit gemeinsamem Ziel. Dabei kommen mehr Monster.",
                "Orc hunts with a shared goal. More monsters appear."
            );
            X(
                "custom-classes",
                S,
                "Eigene Klassen",
                "Custom classes",
                "Helden mit Zaubern anderer Klassen. Nur mit eigenem Testhelden ausprobieren.",
                "Heroes with spells of other classes. Try it with a test hero only."
            );
            X(
                "region-counter",
                R,
                "Regionsboss-Zähler",
                "Region counter",
                "Wie viele Gegner es bis zum Regionsboss braucht. Der Stand bleibt erhalten.",
                "How many kills until the region boss. Progress is kept."
            );
            X(
                "drop-tuning",
                R,
                "Beute einstellen",
                "Drop tuning",
                "Mehr oder weniger Beute, öfter oder seltener gute Stücke.",
                "More or less loot, good items more or less often."
            );
            X(
                "spawn-rate",
                R,
                "Mehr Gegner",
                "Spawn rate",
                "Vervielfacht die Gegner, von 1-fach bis 100-fach.",
                "Multiplies enemies, from 1x to 100x."
            );
            X(
                "spell-tuning",
                R,
                "Zauber einstellen",
                "Spell tuning",
                "Ändert Dauer und Stärke von Zaubern.",
                "Changes how long and how strong spells are."
            );
            X(
                Reborn.Id,
                R,
                "Sacred ReBorn HD",
                "Sacred ReBorn HD",
                "Der große Umbau: neue Werte für Helden, Beute und Gegner. Hat eigene Spielstände und braucht etwa 450 MB Platz.",
                "The big rework: new numbers for heroes, loot and enemies. Has its own saves and needs about 450 MB of space."
            );
            X(
                "no-global-cooldown",
                R,
                "Keine gemeinsame Wartezeit",
                "No global cooldown",
                "Jede Kampfkunst lädt für sich allein nach.",
                "Each combat art recharges on its own."
            );
            X(
                "balance-editor",
                M,
                "Werte-Editor",
                "Balance editor",
                "Ändert die Grundwerte des Spiels. Wirkt nach einem Neustart.",
                "Edits the game's base values. Takes effect after a restart."
            );
            X(
                "sprite-browser",
                M,
                "Bilder-Katalog",
                "Sprite browser",
                "Alle Bilder der Oberfläche mit ihrer Nummer.",
                "Every interface picture with its number."
            );
            X(
                "sector-tools",
                M,
                "Karten-Sektoren",
                "Sector tools",
                "Zeigt die Kartenstücke rund um den Helden.",
                "Shows the map sectors around your hero."
            );
            X(
                "npc-example",
                M,
                "Beispiel-Person",
                "NPC example",
                "Ein Beispiel für Modder: eine Person mit Gespräch.",
                "An example for modders: a person who talks."
            );
            X("hello", M, "Hallo Gear", "Hello Gear", "Das kleinste Beispiel für einen Mod.", "The smallest example mod.");
            X("enhanced-chat", N, "Besserer Chat", "Better chat", "Ein Chatfenster mit Verlauf.", "A chat window with history.");
            X(
                "auction-house",
                N,
                "Auktionshaus",
                "Auction house",
                "Kaufen und verkaufen mit den anderen im Netzspiel.",
                "Buy and sell with other players in a network game."
            );
            X(
                "questhelper",
                N,
                "Quest-Helfer",
                "Quest helper",
                "Zeigt Quest-Gegenstände. Einiges braucht einen besonderen Server.",
                "Shows quest items. Parts of it need a special server."
            );
            X(
                "achievements",
                N,
                "Erfolge",
                "Achievements",
                "Erfolge und Anmeldeserie. Braucht einen besonderen Server.",
                "Achievements and login streaks. Needs a special server."
            );
            X(
                "buildsharer",
                N,
                "Helden teilen",
                "Build sharer",
                "Zeigt deinen Helden anderen. Braucht einen besonderen Server.",
                "Shows your hero to others. Needs a special server."
            );
            X(
                "serverfeed",
                N,
                "Server-Nachrichten",
                "Server feed",
                "Meldungen eines besonderen Servers.",
                "Messages from a special server."
            );
            X(
                "realms",
                N,
                "Server wählen",
                "Choose a server",
                "Legt fest, welcher Server für das Internetspiel benutzt wird.",
                "Sets which server is used for internet games."
            );
            X(
                "twitch_integration",
                N,
                "Twitch (Grundlage)",
                "Twitch (base)",
                "Verbindung zu Twitch. Allein ohne Wirkung.",
                "Connects to Twitch. Does nothing on its own."
            );
            X(
                "twi_sacred",
                N,
                "Twitch: Zuschauer greifen ein",
                "Twitch: viewers take part",
                "Zuschauer können Monster rufen, Gold geben oder heilen.",
                "Viewers can call monsters, give gold or heal."
            );
            X(
                "cheat-menu",
                W,
                "Altes Cheat-Menü",
                "Old cheat menu",
                "Das frühere mit Tasten. Einfacher geht es mit „Cheats“.",
                "The earlier one, by keyboard. “Cheats” is easier."
            );
        }
    }
}
