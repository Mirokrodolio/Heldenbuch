using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Ancaria.Kern.Baukasten
{
    public sealed class Vorlage
    {
        public string Id,
            Titel,
            Satz,
            Ergebnis;
        public Feld[] Felder;
        public string Bild;

        public string Gruppe = "profi";
        internal string Lua;
        internal Action<Bau> Fuellen;
        public bool Fenster;
        internal Action<Werte> Anfang;

        public IEnumerable<Feld> AlleFelder() => new[] { Vorlagen.Modname, Vorlagen.Autor }.Concat(Felder);
    }

    sealed class Bau
    {
        public Werte W;
        public Spieldaten D;
        public bool De;
        public Dictionary<string, string> E = new Dictionary<string, string>();
        public SortedDictionary<string, string> Dateien = new SortedDictionary<string, string>(StringComparer.Ordinal);
        public string TasteName,
            Id,
            Einstellungen,
            Beschreibung;
        public Dictionary<string, byte[]> Binaer = new Dictionary<string, byte[]>();

        public string X(string de, string en) => De ? de : en;

        public void Wenn(string n, bool an) => E["?" + n] = an ? "1" : "0";

        public void Text(string n, string wert) => E[n] = Lua.Str(wert);

        public void Zahl(string n, string feld) => E[n] = Lua.Zahl(W.Zahl(feld));

        public string KreaturName(string id) =>
            int.TryParse(id, out int i) && D?.Kreatur(i) is Eintrag e ? e.Name : X("Kreatur ", "creature ") + id;

        public string DingName(string id) =>
            int.TryParse(id, out int i) && D?.Gegenstand(i) is Eintrag e ? e.Name : X("Gegenstand ", "item ") + id;

        public void Kreatur(string n, string feld)
        {
            E[n] = Nr(W[feld]);
            E[n + "_name"] = Lua.Kommentar(KreaturName(W[feld]));
        }

        public void Ding(string n, string feld)
        {
            bool da = W[feld] != "";
            Wenn(n, da);
            E[n] = da ? Nr(W[feld]) : "nil";
            E[n + "_name"] = da ? Lua.Kommentar(DingName(W[feld])) : X("kein Gegenstand", "no item");
        }

        public static string Nr(string s) =>
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) ? i.ToString(CultureInfo.InvariantCulture) : "0";

        public void Ort(string feld)
        {
            var o = Kern.Baukasten.Ort.Lies(W[feld]) ?? throw new InvalidOperationException(X("Der Ort fehlt.", "The place is missing."));
            E["x"] = o.X.ToString(CultureInfo.InvariantCulture);
            E["y"] = o.Y.ToString(CultureInfo.InvariantCulture);
            E["ebene"] = o.Ebene.ToString(CultureInfo.InvariantCulture);
        }

        public List<int> Arten(string id)
        {
            int i = int.Parse(Nr(id));
            var e = D?.Kreatur(i);
            if (e == null || !e.HatName)
                return new List<int> { i };
            return D.Kreaturen.Where(k => k.HatName && k.Name == e.Name).Select(k => k.Id).OrderBy(k => k).ToList();
        }
    }

    public static class Vorlagen
    {
        internal static readonly int[] Leute =
        {
            692,
            688,
            317,
            696,
            318,
            652,
            657,
            640,
            646,
            665,
            672,
            677,
            310,
            691,
            257,
            297,
            689,
            78,
            82,
            312,
            311,
            216,
            239,
            242,
            171,
            176,
            321,
            322,
            699,
            83,
        };
        internal static readonly int[] Gegner =
        {
            38,
            37,
            512,
            260,
            313,
            32,
            33,
            36,
            41,
            76,
            69,
            55,
            68,
            48,
            262,
            536,
            46,
            51,
            53,
            256,
            52,
            185,
        };

        public static Feld Modname =>
            Feld.T(
                    "modname",
                    T.X("Name deines Mods", "Name of your mod"),
                    T.X("So steht er im Spiel in der Mod-Liste (F11).", "This is how the mod list in the game (F11) shows it."),
                    "",
                    40
                )
                .Nebenbei();
        public static Feld Autor =>
            Feld.T(
                    "autor",
                    T.X("Dein Name", "Your name"),
                    T.X("Steht als Autor im Mod. Ein Spitzname reicht.", "Shown as the author. A nickname is fine."),
                    "",
                    30
                )
                .Nebenbei();

        static Feld Ort(string wer) =>
            Feld.O("ort", T.X("Ort", "Place"), T.X("Klick die Stelle auf der Karte an.", "Click the spot on the map.") + wer);

        static Feld Aussehen(int vorgabe) =>
            Feld.K(
                "aussehen",
                T.X("Aussehen", "Look"),
                T.X("Klick auf das Bild und such dir eine andere Figur aus.", "Click the picture and pick another figure."),
                vorgabe,
                Leute
            );

        static Feld Taste(string vorgabe) =>
            Feld.W(
                "taste",
                T.X("Taste", "Key"),
                T.X("Im Spiel änderst du sie mit F11.", "In the game you change it with F11."),
                vorgabe,
                Tasten().SelectMany(t => new[] { t.Key, t.Value }).ToArray()
            );

        public static List<KeyValuePair<string, string>> Tasten()
        {
            var r = new List<KeyValuePair<string, string>>();
            void N(string k, string de, string en) => r.Add(new KeyValuePair<string, string>(k, T.X(de, en)));
            N("insert", "Einfg", "Insert");
            N("delete", "Entf", "Delete");
            N("home", "Pos1", "Home");
            N("pageup", "Bild auf", "Page up");
            N("pagedown", "Bild ab", "Page down");
            N("pause", "Pause", "Pause");
            N("f4", "F4", "F4");
            N("f12", "F12", "F12");
            foreach (var c in "tzxgkuy")
                N(c.ToString(), char.ToUpper(c).ToString(), char.ToUpper(c).ToString());
            for (int i = 0; i <= 9; i++)
                N("num" + i, "Ziffernblock " + i, "Numpad " + i);
            N("mouse4", "Maustaste 4", "Mouse button 4");
            N("mouse5", "Maustaste 5", "Mouse button 5");
            return r;
        }

        public static string TastenName(string k) => Tasten().Where(t => t.Key == k).Select(t => t.Value).FirstOrDefault() ?? k;

        public static List<Vorlage> Alle()
        {
            var v = new List<Vorlage>();

            v.Add(
                new Vorlage
                {
                    Id = "haendler",
                    Gruppe = "leute",
                    Bild = "haendler",
                    Titel = T.X("Händler", "Merchant"),
                    Lua = VorlagenLua.Haendler,
                    Satz = T.X(
                        "Steht, wo du willst, und verkauft im echten Handelsfenster des Spiels, was du aussuchst.",
                        "Stands where you want and sells what you pick, in the game's own trade window."
                    ),
                    Ergebnis = T.X("Klick die Figur an, dann geht der Handel auf.", "Click the figure and the trade window opens."),
                    Felder = new[]
                    {
                        Feld.T(
                            "name",
                            T.X("Name der Figur", "Name of the figure"),
                            T.X("Erscheint über ihrem Kopf.", "Shown above their head."),
                            T.X("Grimbart der Krämer", "Grim the Pedlar"),
                            40,
                            true
                        ),
                        Feld.W(
                            "art",
                            T.X("Beruf", "Trade"),
                            T.X("Der Beruf bestimmt, welches Fenster sich öffnet.", "Decides which window opens."),
                            "haendler",
                            "haendler",
                            T.X("Händler", "Merchant"),
                            "schmied",
                            T.X("Schmied", "Blacksmith"),
                            "kampfkunst",
                            T.X("Kombomeister", "Combo master")
                        ),
                        Ort(""),
                        Aussehen(692),
                        Feld.L(
                                "ware",
                                T.X("Ware", "Wares"),
                                T.X(
                                    "Ohne Eintrag verkauft er, was Händler sonst haben.",
                                    "Without an entry he sells what merchants usually have."
                                ),
                                T.X("Ware", "Item"),
                                12,
                                Feld.G("ding", T.X("Gegenstand", "Item"), "", 0, true),
                                Feld.W(
                                    "guete",
                                    T.X("Güte", "Quality"),
                                    T.X(
                                        "Magische und seltene Stücke bekommen zufällige Boni.",
                                        "Magic and rare pieces get random bonuses."
                                    ),
                                    "0",
                                    "0",
                                    T.X("normal", "normal"),
                                    "8",
                                    T.X("magisch", "magic"),
                                    "13",
                                    T.X("selten", "rare")
                                )
                            )
                            .NurWenn("art=haendler"),
                        Feld.S(
                                "nur_eigene",
                                T.X("Nur meine Ware verkaufen", "Sell nothing but my wares"),
                                T.X(
                                    "Aus: Er verkauft deine Ware zusätzlich zu dem, was Händler sonst haben.",
                                    "Off: he sells your wares on top of what merchants usually have."
                                ),
                                true
                            )
                            .NurWenn("art=haendler&ware")
                            .Nebenbei(),
                    },
                    Fuellen = b =>
                    {
                        b.Text("name", b.W["name"]);
                        b.Kreatur("aussehen", "aussehen");
                        b.Ort("ort");
                        string art = b.W["art"] == "" ? "haendler" : b.W["art"];
                        var ware = b.W.Liste("ware").Where(z => z.TryGetValue("ding", out var d) && d != "").ToList();
                        bool h = art == "haendler" && ware.Count > 0;
                        b.Wenn("ware", h);
                        b.E["nur_eigene"] = b.W.An("nur_eigene") ? "true" : "false";
                        b.E["flagge"] =
                            art == "schmied" ? "SMITH"
                            : art == "kampfkunst" ? "COMBAT_MASTER"
                            : "MERCHANT";
                        b.E["flagge_text"] =
                            art == "schmied" ? b.X("Schmied", "blacksmith")
                            : art == "kampfkunst" ? b.X("Kombomeister", "combo master")
                            : b.X("Händler", "merchant");
                        b.E["ware"] = Spalten(
                            ware.Select(z =>
                                new[]
                                {
                                    "{type = " + Bau.Nr(z["ding"]) + ",",
                                    "quality = " + Bau.Nr(z.TryGetValue("guete", out var g) ? g : "0") + "},",
                                    "-- " + Lua.Kommentar(b.DingName(z["ding"])),
                                }
                            )
                        );
                        b.E["kopf"] =
                            b.X("Ein Händler mit eigenem Namen: ", "A merchant with a name of his own: ") + Lua.Kommentar(b.W["name"]);
                    },
                }
            );

            v.Add(
                new Vorlage
                {
                    Id = "gespraech",
                    Gruppe = "leute",
                    Bild = "gespraech",
                    Titel = T.X("Person zum Reden", "Person to talk to"),
                    Lua = VorlagenLua.Gespraech,
                    Satz = T.X(
                        "Begrüßt den Helden, beantwortet bis zu drei Fragen und verschenkt auf Wunsch etwas.",
                        "Greets the hero, answers up to three questions and gives a present if you like."
                    ),
                    Ergebnis = T.X("Klick die Person an und rede mit ihr.", "Click the person and talk."),
                    Felder = new[]
                    {
                        Feld.T(
                            "name",
                            T.X("Name der Figur", "Name of the figure"),
                            T.X("Erscheint über ihrem Kopf und im Gespräch.", "Shown above their head and in the talk."),
                            T.X("Tessa die Kräuterfrau", "Tessa the Herbalist"),
                            40,
                            true
                        ),
                        Ort(""),
                        Aussehen(646),
                        Feld.M(
                            "begruessung",
                            T.X("Begrüßung", "Greeting"),
                            T.X("Das sagt sie, wenn man sie anklickt.", "What they say when clicked."),
                            T.X(
                                "Sei gegrüßt! Suchst du Kräuter oder nur jemanden zum Reden?",
                                "Well met! Are you after herbs, or just someone to talk to?"
                            ),
                            400,
                            true
                        ),
                        Feld.L(
                            "fragen",
                            T.X("Fragen und Antworten", "Questions and answers"),
                            T.X(
                                "Die Fragen werden zu Knöpfen im Gespräch. Kurz halten, sonst passen sie nicht nebeneinander.",
                                "The questions become buttons in the talk. Keep them short so they fit side by side."
                            ),
                            T.X("Frage", "Question"),
                            3,
                            Feld.T(
                                "frage",
                                T.X("Frage", "Question"),
                                T.X("Der Text auf dem Knopf", "The text on the button"),
                                "",
                                20,
                                true
                            ),
                            Feld.M(
                                "antwort",
                                T.X("Antwort", "Answer"),
                                T.X("Was die Person dann sagt", "What the person says then"),
                                "",
                                400,
                                true
                            )
                        ),
                        Feld.T(
                                "abschied",
                                T.X("Knopf zum Gehen", "Button to leave"),
                                T.X("Beendet das Gespräch.", "Ends the talk."),
                                T.X("Leb wohl", "Farewell"),
                                16,
                                true
                            )
                            .Nebenbei(),
                        Feld.Z(
                            "gold",
                            T.X("Geschenk: Gold", "Present: gold"),
                            T.X("0 = kein Gold. Jeder Held bekommt das Geschenk einmal.", "0 = no gold. Every hero gets the present once."),
                            0,
                            0,
                            1000000,
                            50
                        ),
                        Feld.G("ding", T.X("Geschenk: Gegenstand", "Present: item"), ""),
                        Feld.T(
                                "geschenktext",
                                T.X("Worte zum Geschenk", "Words with the present"),
                                "",
                                T.X("Hier, das kannst du unterwegs gut brauchen.", "Here, this will come in handy on the road."),
                                200
                            )
                            .NurWenn("gold>0|ding"),
                    },
                    Fuellen = b =>
                    {
                        foreach (var f in new[] { "name", "begruessung", "abschied", "geschenktext" })
                            b.Text(f, b.W[f]);
                        b.Kreatur("aussehen", "aussehen");
                        b.Ort("ort");
                        b.Zahl("gold", "gold");
                        b.Ding("ding", "ding");
                        bool gold = b.W.Zahl("gold") > 0,
                            ding = b.W["ding"] != "";
                        b.Wenn("geschenk", gold || ding);
                        b.Wenn("geschenk_gold", gold);
                        b.Wenn("geschenk_ding", ding);
                        if (!ding)
                            b.E["ding_name"] = b.X("nur Gold", "gold only");
                        string zurueck = "{label = " + Lua.Str(b.X("Zurück", "Back")) + ", go = 'hello'}";
                        b.E["zurueck"] = zurueck;
                        var fragen = b.W.Liste("fragen").Where(z => z.TryGetValue("frage", out var q) && q.Trim() != "").ToList();
                        int n = 0,
                            m = 0;
                        b.E["fragen"] = string.Join(
                            "\n",
                            fragen.Select(z => "{label = " + Lua.Str(z["frage"].Trim()) + ", go = 'answer" + ++n + "'},")
                        );
                        b.E["antworten"] = string.Join(
                            "\n",
                            fragen.Select(z =>
                                "answer"
                                + ++m
                                + " = {text = "
                                + Lua.Str(z.TryGetValue("antwort", out var a) ? a.Trim() : "")
                                + ",\n    options = {"
                                + zurueck
                                + "}},"
                            )
                        );
                        b.E["kopf"] = b.X("Eine Person zum Reden: ", "A person to talk to: ") + Lua.Kommentar(b.W["name"]);
                    },
                }
            );

            v.Add(
                new Vorlage
                {
                    Id = "boss",
                    Gruppe = "kampf",
                    Bild = "boss",
                    Titel = T.X("Boss", "Boss"),
                    Lua = VorlagenLua.Boss,
                    Satz = T.X(
                        "Ein starker Gegner mit Namen, Gefolge und Belohnung. Auf Wunsch kommt er wieder.",
                        "A strong enemy with a name, guards and a reward. He comes back if you like."
                    ),
                    Ergebnis = T.X(
                        "Er wartet schon. Ist er zu stark geraten, stell ihn hier schwächer ein.",
                        "He is waiting already. If he turned out too strong, make him weaker here."
                    ),
                    Felder = new[]
                    {
                        Feld.T(
                            "name",
                            T.X("Name des Bosses", "Name of the boss"),
                            T.X("Erscheint über seinem Kopf.", "Shown above his head."),
                            T.X("Grollzahn der Schlächter", "Grimtooth the Butcher"),
                            40,
                            true
                        ),
                        Feld.K(
                            "kreatur",
                            T.X("Kreatur", "Creature"),
                            T.X("Jede Kreatur des Spiels geht, auch ein Huhn.", "Any creature of the game will do, even a chicken."),
                            38,
                            Gegner
                        ),
                        Ort(""),
                        Feld.Z(
                            "stufe",
                            T.X("Stufe", "Level"),
                            T.X("Am besten etwas über der Stufe deines Helden.", "Best a little above the level of your hero."),
                            20,
                            1,
                            250
                        ),
                        Feld.Z(
                            "leben",
                            T.X("Leben", "Health"),
                            T.X(
                                "So oft das Leben, das die Kreatur auf dieser Stufe hätte.",
                                "Times the health the creature would have at this level."
                            ),
                            5,
                            1,
                            100,
                            1,
                            "×"
                        ),
                        Feld.Z(
                            "schaden",
                            T.X("Schaden", "Damage"),
                            T.X("So oft der Schaden, den sie auf dieser Stufe macht.", "Times the damage it would deal at this level."),
                            1.5,
                            0.5,
                            20,
                            0.5,
                            "×"
                        ),
                        Feld.Z(
                                "groesse",
                                T.X("Größe", "Size"),
                                T.X("1 = normal, 1,5 = anderthalbmal so groß.", "1 = normal, 1.5 = one and a half times as big."),
                                1.3,
                                0.5,
                                3,
                                0.1,
                                "×"
                            )
                            .Nebenbei(),
                        Feld.T(
                                "ruf",
                                T.X("Kampfruf", "Battle cry"),
                                T.X("Erscheint oben im Bild, wenn der Held näher kommt.", "Shown at the top when the hero comes close."),
                                T.X("Noch ein Held? Dann gibt es heute Eintopf.", "Another hero? Stew it is, then."),
                                90
                            )
                            .Nebenbei(),
                        Feld.Z(
                                "gefolge",
                                T.X("Gefolge: Anzahl", "Guards: number"),
                                T.X("0 = er kämpft allein.", "0 = he fights alone."),
                                0,
                                0,
                                6
                            )
                            .Nebenbei(),
                        Feld.K(
                                "gefolge_art",
                                T.X("Gefolge: Kreatur", "Guards: creature"),
                                T.X(
                                    "Sie stehen um ihn herum und sind drei Stufen schwächer.",
                                    "They stand around him, three levels weaker."
                                ),
                                85,
                                Gegner
                            )
                            .NurWenn("gefolge>0")
                            .Nebenbei(),
                        Feld.Z(
                            "gold",
                            T.X("Belohnung: Gold", "Reward: gold"),
                            T.X("Bekommt der Held sofort.", "The hero gets it at once."),
                            1000,
                            0,
                            1000000,
                            100
                        ),
                        Feld.G(
                            "ding",
                            T.X("Belohnung: Gegenstand", "Reward: item"),
                            T.X("Liegt danach neben dem Boss.", "Lies next to the boss afterwards.")
                        ),
                        Feld.Z(
                                "wiederkehr",
                                T.X("Kommt wieder nach", "Comes back after"),
                                T.X("0 = einmal besiegt, für immer weg.", "0 = beaten once, gone for good."),
                                0,
                                0,
                                1440,
                                5,
                                T.X("Minuten", "minutes")
                            )
                            .Nebenbei(),
                    },
                    Fuellen = b =>
                    {
                        b.Text("name", b.W["name"]);
                        b.Text("ruf", b.W["ruf"]);
                        b.Kreatur("kreatur", "kreatur");
                        b.Ort("ort");
                        foreach (var f in new[] { "stufe", "leben", "schaden", "groesse", "gold", "wiederkehr" })
                            b.Zahl(f, f);
                        b.Ding("ding", "ding");
                        b.Wenn("gefolge", b.W.Zahl("gefolge") > 0);
                        b.Kreatur("gefolge_art", "gefolge_art");
                        b.E["gefolge_name"] = Lua.Str(b.KreaturName(b.W["gefolge_art"]));
                        b.Zahl("gefolge_zahl", "gefolge");
                        b.E["kopf"] = b.X("Ein Boss mit eigenem Namen: ", "A boss with a name of his own: ") + Lua.Kommentar(b.W["name"]);
                    },
                }
            );

            v.Add(Questvorlage.Neu());
            v.Add(Stueckvorlage.Neu());

            v.Add(
                new Vorlage
                {
                    Id = "beute",
                    Gruppe = "kampf",
                    Bild = "beute",
                    Titel = T.X("Beute ändern", "Change the loot"),
                    Lua = VorlagenLua.Beute,
                    Satz = T.X(
                        "Lege fest, wer was wie oft fallen lässt, oder mach Beute insgesamt häufiger.",
                        "Decide who drops what and how often, or make loot more common overall."
                    ),
                    Ergebnis = T.X(
                        "Besiege passende Gegner. Rechts steht jedes Stück, das durch deine Regel fällt.",
                        "Beat matching enemies. The right page lists every piece your rule drops."
                    ),
                    Felder = new[]
                    {
                        Feld.G(
                            "ding",
                            T.X("Was soll fallen?", "What should drop?"),
                            T.X("Es fällt zusätzlich zur normalen Beute.", "It drops on top of the normal loot.")
                        ),
                        Feld.Z(
                                "chance",
                                T.X("Chance", "Chance"),
                                T.X(
                                    "100 = jedes Mal, 0,5 = im Schnitt bei jedem zweihundertsten Gegner.",
                                    "100 = every time, 0.5 = one in two hundred enemies on average."
                                ),
                                10,
                                0.1,
                                100,
                                0.5,
                                "%"
                            )
                            .NurWenn("ding"),
                        Feld.W(
                                "wer",
                                T.X("Wer lässt ihn fallen?", "Who drops it?"),
                                "",
                                "alle",
                                "alle",
                                T.X("alle Gegner", "every enemy"),
                                "bestimmte",
                                T.X("nur diese", "only these")
                            )
                            .NurWenn("ding"),
                        Feld.L(
                                "gegner",
                                T.X("Gegner", "Enemies"),
                                T.X("Alle mit demselben Namen gelten zusammen.", "All with the same name count together."),
                                T.X("Gegner", "Enemy"),
                                8,
                                Feld.K("kreatur", T.X("Wer?", "Who?"), "", 0, Gegner).AlsGruppe()
                            )
                            .NurWenn("ding&wer=bestimmte"),
                        Feld.Z(
                                "menge",
                                T.X("Beute insgesamt", "Loot overall"),
                                T.X(
                                    "1 = wie im Spiel, 2 = Gegner lassen doppelt so oft etwas fallen.",
                                    "1 = as in the game, 2 = enemies drop something twice as often."
                                ),
                                1,
                                0,
                                10,
                                0.5,
                                "×"
                            )
                            .Nebenbei(),
                        Feld.Z(
                                "selten",
                                T.X("Seltene Stücke", "Rare pieces"),
                                T.X(
                                    "1 = wie im Spiel, 3 = seltene Stücke fallen dreimal so oft.",
                                    "1 = as in the game, 3 = rare pieces drop three times as often."
                                ),
                                1,
                                1,
                                20,
                                1,
                                "×"
                            )
                            .Nebenbei(),
                    },
                    Fuellen = b =>
                    {
                        b.Ding("ding", "ding");
                        b.Zahl("chance", "chance");
                        b.Zahl("menge", "menge");
                        b.Zahl("selten", "selten");
                        b.Wenn("allgemein", b.W.Zahl("menge", 1) != 1 || b.W.Zahl("selten", 1) != 1);
                        var g =
                            b.W["wer"] == "bestimmte"
                                ? b
                                    .W.Liste("gegner")
                                    .Where(z => z.TryGetValue("kreatur", out var k) && k != "")
                                    .Select(z => z["kreatur"])
                                    .ToList()
                                : new List<string>();
                        b.Wenn("bestimmte", g.Count > 0);
                        b.E["gegner"] = Spalten(
                            g.SelectMany(k =>
                                b.Arten(k).Select(i => new[] { "[" + i + "] = true,", "-- " + Lua.Kommentar(b.KreaturName(i.ToString())) })
                            )
                        );
                        b.E["kopf"] = b.X("Eigene Regeln für Beute.", "Loot rules of your own.");
                    },
                }
            );

            v.Add(
                new Vorlage
                {
                    Id = "gegnerwerte",
                    Gruppe = "kampf",
                    Anfang = w => w.Liste("gegner").Add(Bauer.NeueZeile(Bauer.Vorlage("gegnerwerte").Felder.First(f => f.Id == "gegner"))),
                    Bild = "gegnerwerte",
                    Titel = T.X("Stärkere Gegner", "Stronger enemies"),
                    Lua = VorlagenLua.Gegnerwerte,
                    Satz = T.X(
                        "Mach einzelne Gegner oder alle zäher, schwächer oder gefährlicher.",
                        "Make single enemies or all of them tougher, weaker or more dangerous."
                    ),
                    Ergebnis = T.X(
                        "Kämpfe gegen einen der Gegner. Schaltest du den Mod aus, ist alles wie vorher.",
                        "Fight one of the enemies. Your save is not changed: mod off, everything as before."
                    ),
                    Felder = new[]
                    {
                        Feld.L(
                            "gegner",
                            T.X("Welche Gegner?", "Which enemies?"),
                            T.X("Alle mit demselben Namen gelten zusammen.", "All with the same name count together."),
                            T.X("Gegner", "Enemy"),
                            8,
                            Feld.K("kreatur", T.X("Wer?", "Who?"), "", 0, Gegner).AlsGruppe(),
                            Feld.Z(
                                "leben",
                                T.X("Hält aus", "Takes"),
                                T.X("2 = doppelt so viel", "2 = twice as much"),
                                2,
                                0.1,
                                50,
                                0.5,
                                "×"
                            ),
                            Feld.Z(
                                "schaden",
                                T.X("Schaden", "Damage"),
                                T.X("1,5 = um die Hälfte mehr", "1.5 = half as much again"),
                                1,
                                0,
                                50,
                                0.5,
                                "×"
                            )
                        ),
                        Feld.Z(
                                "alle_leben",
                                T.X("Alle anderen halten aus", "All others take"),
                                T.X("1 = wie im Spiel.", "1 = as in the game."),
                                1,
                                0.1,
                                50,
                                0.5,
                                "×"
                            )
                            .Nebenbei(),
                        Feld.Z(
                                "alle_schaden",
                                T.X("Schaden aller anderen", "Damage of all others"),
                                T.X("1 = wie im Spiel.", "1 = as in the game."),
                                1,
                                0,
                                50,
                                0.5,
                                "×"
                            )
                            .Nebenbei(),
                    },
                    Fuellen = b =>
                    {
                        b.Zahl("alle_leben", "alle_leben");
                        b.Zahl("alle_schaden", "alle_schaden");
                        b.Wenn("alle", b.W.Zahl("alle_leben", 1) != 1 || b.W.Zahl("alle_schaden", 1) != 1);
                        string Z(Dictionary<string, string> z, string f) =>
                            Lua.Zahl(
                                z.TryGetValue(f, out var s)
                                && double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)
                                    ? d
                                    : 1
                            );
                        b.E["gegner"] = Spalten(
                            b.W.Liste("gegner")
                                .Where(z => z.TryGetValue("kreatur", out var k) && k != "")
                                .SelectMany(z =>
                                    b.Arten(z["kreatur"])
                                        .Select(i =>
                                            new[]
                                            {
                                                "[" + i + "] =",
                                                "{health = " + Z(z, "leben") + ",",
                                                "damage = " + Z(z, "schaden") + "},",
                                                "-- " + Lua.Kommentar(b.KreaturName(i.ToString())),
                                            }
                                        )
                                )
                        );
                        b.E["kopf"] = b.X(
                            "Gegner zäher, schwächer oder gefährlicher machen.",
                            "Make enemies tougher, weaker or more dangerous."
                        );
                    },
                }
            );

            v.Add(
                new Vorlage
                {
                    Id = "text",
                    Anfang = w => w.Liste("texte").Add(Bauer.NeueZeile(Bauer.Vorlage("text").Felder.First(f => f.Id == "texte"))),
                    Bild = "text",
                    Titel = T.X("Texte ändern", "Change texts"),
                    Lua = VorlagenLua.Text,
                    Satz = T.X(
                        "Suche einen Text aus dem Spiel und schreib ihn neu: Namen, Gespräche, Questbuch.",
                        "Find a text of the game and rewrite it: names, talks, quest book."
                    ),
                    Ergebnis = T.X(
                        "Der neue Text steht überall dort, wo im Spiel der alte stand.",
                        "The new text shows up wherever the old one did."
                    ),
                    Felder = new[]
                    {
                        Feld.L(
                            "texte",
                            T.X("Texte", "Texts"),
                            "",
                            "Text",
                            30,
                            new Feld
                            {
                                Id = "text",
                                Art = Feldart.Spieltext,
                                Name = T.X("Text im Spiel", "Text in the game"),
                                Hilfe = "",
                                Pflicht = true,
                            },
                            Feld.M(
                                "neu",
                                T.X("Neuer Text", "New text"),
                                T.X(
                                    "So soll er heißen. Lange Texte zeigt ein laufendes Spiel erst nach einem Neustart.",
                                    "What it should say. A running game shows long texts only after a restart."
                                ),
                                "",
                                2000,
                                true
                            )
                        ),
                    },
                    Fuellen = TexteFuellen,
                }
            );

            v.Add(
                new Vorlage
                {
                    Id = "fenster",
                    Anfang = FensterAnfang,
                    Bild = "fenster",
                    Titel = T.X("Eigenes Fenster", "Window of your own"),
                    Lua = VorlagenLua.Fenster,
                    Fenster = true,
                    Satz = T.X(
                        "Ein Fenster im Look des Spiels mit Text und Knöpfen, die etwas tun.",
                        "A window in the look of the game, with text and buttons that do something."
                    ),
                    Ergebnis = T.X(
                        "Drück im Spiel die gewählte Taste oder nimm das Ancaria-Menü.",
                        "Press the key you chose, or use the Ancaria menu."
                    ),
                    Felder = new[]
                    {
                        Feld.T(
                            "titel",
                            T.X("Titel", "Title"),
                            T.X("Steht oben im Fenster.", "Shown at the top of the window."),
                            T.X("Mein Fenster", "My window"),
                            36,
                            true
                        ),
                        Feld.M(
                            "text",
                            "Text",
                            T.X("Steht im Fenster über den Knöpfen.", "Shown in the window above the buttons."),
                            T.X("Willkommen, Held! Was darf es sein?", "Welcome, hero! What will it be?"),
                            600
                        ),
                        Taste("insert"),
                        Feld.L(
                            "knoepfe",
                            T.X("Knöpfe", "Buttons"),
                            "",
                            T.X("Knopf", "Button"),
                            5,
                            Feld.T("name", T.X("Aufschrift", "Label"), "", "", 30, true),
                            Feld.W(
                                "was",
                                T.X("Tut", "Does"),
                                "",
                                "heilen",
                                "heilen",
                                T.X("Leben auffüllen", "restore health"),
                                "gold",
                                T.X("Gold geben", "give gold"),
                                "tempo",
                                T.X("schneller laufen", "run faster"),
                                "meldung",
                                T.X("Meldung zeigen", "show a message"),
                                "schliessen",
                                T.X("Fenster schließen", "close the window")
                            ),
                            Feld.T("wert", T.X("Wie viel, wie lange, welcher Text?", "How much, how long, which text?"), "", "", 120)
                                .NurBeiWas("gold,tempo,meldung")
                        ),
                    },
                    Fuellen = FensterFuellen,
                }
            );

            v.Add(
                new Vorlage
                {
                    Id = "reisepunkt",
                    Bild = "reisepunkt",
                    Titel = T.X("Reisepunkte", "Travel points"),
                    Lua = VorlagenLua.Reisepunkt,
                    Fenster = true,
                    Satz = T.X(
                        "Ein Fenster mit deinen Lieblingsorten. Ein Klick, und der Held ist dort.",
                        "A window with your favorite places. One click and the hero is there."
                    ),
                    Ergebnis = T.X(
                        "Drück im Spiel die gewählte Taste und klicke auf ein Ziel.",
                        "Press the key you chose and click a destination."
                    ),
                    Felder = new[]
                    {
                        Feld.T(
                                "titel",
                                T.X("Titel", "Title"),
                                T.X("Steht oben im Fenster.", "Shown at the top of the window."),
                                T.X("Reisen", "Travel"),
                                36,
                                true
                            )
                            .Nebenbei(),
                        Feld.L(
                            "orte",
                            T.X("Ziele", "Destinations"),
                            T.X("Jeder Klick auf die Karte ist ein neues Ziel.", "Every click on the map is a new destination."),
                            T.X("Ziel", "Destination"),
                            10,
                            Feld.T("name", "Name", "", "", 30, true),
                            Feld.O("ort", T.X("Ort", "Place"), "")
                        ),
                        Taste("insert"),
                        Feld.Z(
                                "preis",
                                T.X("Preis je Reise", "Price per journey"),
                                T.X("0 = kostenlos.", "0 = free."),
                                0,
                                0,
                                100000,
                                10,
                                "Gold"
                            )
                            .Nebenbei(),
                        Feld.S(
                                "kampf",
                                T.X("Nicht aus dem Kampf heraus", "Not out of a fight"),
                                T.X("An: Sind Gegner da, geht die Reise nicht.", "On: no journey while enemies are about."),
                                true
                            )
                            .Nebenbei(),
                    },
                    Fuellen = b =>
                    {
                        b.Text("titel", b.W["titel"]);
                        b.Zahl("preis", "preis");
                        b.Wenn("kampf", b.W.An("kampf"));
                        b.Text("menuetext", b.X("Zu deinen Lieblingsorten reisen.", "Travel to your favorite places."));
                        b.TasteName = b.X("Reisefenster öffnen", "Open the travel window");
                        b.E["orte"] = string.Join(
                            "\n",
                            b.W.Liste("orte")
                                .Where(z => z.TryGetValue("ort", out var o) && o != "")
                                .Select(z =>
                                {
                                    var o = Kern.Baukasten.Ort.Lies(z["ort"])
                                        ?? throw new InvalidOperationException(
                                            b.X("Ein Ort ist nicht lesbar: ", "A place cannot be read: ") + z["ort"]
                                        );
                                    return "{name = "
                                        + Lua.Str(z["name"])
                                        + ", x = "
                                        + o.X
                                        + ", y = "
                                        + o.Y
                                        + ", layer = "
                                        + o.Ebene
                                        + "},";
                                })
                        );
                        b.E["kopf"] = b.X("Ein Reisefenster mit eigenen Zielen.", "A travel window with destinations of your own.");
                    },
                }
            );

            v.Add(
                new Vorlage
                {
                    Id = "leer",
                    Bild = "leer",
                    Titel = T.X("Leerer Mod", "Empty mod"),
                    Lua = VorlagenLua.Leer,
                    Satz = T.X(
                        "Nur das Nötigste mit Erklärungen. Der richtige Anfang, wenn du selbst schreiben willst.",
                        "Only what is needed, with explanations. The right start if you want to write it yourself."
                    ),
                    Ergebnis = T.X(
                        "Drück im Spiel die gewählte Taste: Oben erscheint deine Meldung.",
                        "Press the key you chose: your message appears at the top."
                    ),
                    Felder = new[]
                    {
                        Feld.T(
                            "meldung",
                            T.X("Meldung", "Message"),
                            T.X("Erscheint oben im Bild, wenn man die Taste drückt.", "Shown at the top when the key is pressed."),
                            T.X("Hallo Ancaria!", "Hello Ancaria!"),
                            60,
                            true
                        ),
                        Taste("insert"),
                    },
                    Fuellen = b =>
                    {
                        b.Text("meldung", b.W["meldung"]);
                        b.TasteName = b.X("Meldung zeigen", "Show the message");
                        b.E["kopf"] = b.X("Ein leerer Mod zum Selbermachen.", "An empty mod to build on.");
                    },
                }
            );
            v.Add(Platzvorlage.Neu());
            return v;
        }

        static string Spalten(IEnumerable<string[]> zeilen)
        {
            var l = zeilen.ToList();
            if (l.Count == 0)
                return "";
            int n = l.Max(z => z.Length);
            var breit = Enumerable.Range(0, n).Select(i => l.Max(z => i < z.Length ? z[i].Length : 0)).ToArray();
            return string.Join("\n", l.Select(z => string.Join(" ", z.Select((s, i) => i == z.Length - 1 ? s : s.PadRight(breit[i])))));
        }

        const int Kurz = 63;

        static void TexteFuellen(Bau b)
        {
            var zahl = new List<string[]>();
            var datei = new List<KeyValuePair<uint, string>>();
            foreach (var z in b.W.Liste("texte"))
            {
                if (!z.TryGetValue("text", out var t) || t == "" || !z.TryGetValue("neu", out var neu))
                    continue;
                if (t.StartsWith("n:"))
                {
                    string nr = Bau.Nr(t.Substring(2));
                    string alt = b.D?.Texte.FirstOrDefault(x => x.Nummer.ToString() == nr)?.Text ?? "";
                    uint s = Spieldaten.Schluessel(nr);
                    if ((neu.Length > Kurz || alt.Length > Kurz) && b.D != null && b.D.Textdateien.Any(d => d.Hat(s)))
                    {
                        datei.Add(new KeyValuePair<uint, string>(s, neu));
                        continue;
                    }
                    zahl.Add(new[] { "[" + nr + "] =", Lua.Str(neu) + ",", "-- " + b.X("vorher: ", "before: ") + Lua.Kommentar(alt) });
                }
                else if (
                    t.StartsWith("k:") && uint.TryParse(t.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint k)
                )
                    datei.Add(new KeyValuePair<uint, string>(k, neu));
            }
            b.Wenn("laufzeit", zahl.Count > 0);
            b.Wenn("datei", datei.Count > 0);
            b.E["texte"] = Spalten(zahl);
            b.E["kopf"] = b.X("Texte des Spiels neu geschrieben.", "Texts of the game, rewritten.");
            if (datei.Count == 0)
                return;
            if (b.D == null || b.D.Textdateien.Count == 0)
                throw new InvalidOperationException(
                    b.X("Für lange Texte brauche ich den Spielordner.", "Long texts need the game folder.")
                );
            var overlay = new StringBuilder(
                b.X(
                    "# Links: Datei des Spiels. Rechts: womit sie beim Start ergänzt wird. Die Spieldatei selbst bleibt unverändert.\n",
                    "# Left: a file of the game. Right: what it is patched with when the game starts. The file itself stays as it is.\n"
                )
            );
            foreach (var d in b.D.Textdateien)
            {
                var hier = datei.Where(p => d.Hat(p.Key)).ToList();
                if (hier.Count == 0)
                    continue;
                string name = "texte_" + d.Pfad.Split('\\')[1].ToLowerInvariant() + ".lua";
                overlay.Append(d.Pfad).Append(" = patch:").Append(name).Append('\n');
                var s = new StringBuilder();
                s.Append(b.X("-- Nur Daten: Diese Texte setzt das Spiel beim Start in ", "-- Data only: the game puts these texts into "))
                    .Append(d.Pfad)
                    .Append(b.X(" ein.\n", " when it starts.\n"));
                s.Append(
                    b.X(
                        "-- size und crc32 gehören zur Textdatei deiner Spielversion. Passt sie nicht, bleibt der alte Text und das Log sagt es.\n",
                        "-- size and crc32 belong to the text file of your version of the game. If it differs, the old text stays and the log says so.\n"
                    )
                );
                s.Append("return {\n    kind = 'texts',\n    size = ")
                    .Append(d.Groesse)
                    .Append(",\n    crc32 = 0x")
                    .Append(d.Crc.ToString("x8"))
                    .Append(",\n    set = {\n");
                foreach (var p in hier)
                    s.Append("        -- ")
                        .Append(b.X("vorher: ", "before: "))
                        .Append(Lua.Kommentar(d.Inhalt[p.Key]))
                        .Append("\n        [")
                        .Append(p.Key)
                        .Append("] = ")
                        .Append(Lua.Str(p.Value))
                        .Append(",\n");
                s.Append("    },\n}\n");
                b.Dateien[name] = s.ToString();
            }
            b.Dateien["overlay.txt"] = overlay.ToString();
        }

        static string Html(string s) =>
            (s ?? "")
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("\r", "")
                .Replace("\n", "<br/>");

        static void FensterAnfang(Werte w)
        {
            var f = Bauer.Vorlage("fenster").Felder.First(x => x.Id == "knoepfe");
            foreach (
                var p in new[]
                {
                    new[] { T.X("Heile mich", "Heal me"), "heilen" },
                    new[] { T.X("Das war alles", "That is all"), "schliessen" },
                }
            )
            {
                var z = Bauer.NeueZeile(f);
                z["name"] = p[0];
                z["was"] = p[1];
                w.Liste("knoepfe").Add(z);
            }
        }

        static void FensterFuellen(Bau b)
        {
            b.Text("titel", b.W["titel"]);
            b.Text("menuetext", b.X("Öffnet das Fenster.", "Opens the window."));
            b.E["titel_html"] = Html(b.W["titel"]);
            b.E["text_html"] = Html(b.W["text"]);
            b.TasteName = b.X("Fenster öffnen", "Open the window");
            var hinweise = new List<string[]>();
            var lua = new List<string>();
            var html = new List<string>();
            int n = 0;
            hinweise.Add(new[] { "close =", Lua.Str(b.X("Schließt das Fenster.", "Closes the window.")) + "," });
            foreach (var z in b.W.Liste("knoepfe"))
            {
                if (!z.TryGetValue("name", out var name) || name.Trim() == "")
                    continue;
                string id = "knopf" + ++n;
                if (!b.De)
                    id = "button" + n;
                z.TryGetValue("was", out var was);
                z.TryGetValue("wert", out var wert);
                wert = (wert ?? "").Trim();
                int menge = int.TryParse(wert, out int m) ? m : 0;
                string hin,
                    tun;
                switch (was)
                {
                    case "gold":
                        if (menge == 0)
                            menge = 100;
                        hin = b.X("Gibt dir " + menge + " Gold.", "Gives you " + menge + " gold.");
                        tun = "gear.world.hero():add_gold(" + menge + ")";
                        break;
                    case "tempo":
                        if (menge <= 0)
                            menge = 30;
                        hin = b.X("Du läufst " + menge + " Sekunden lang schneller.", "You run faster for " + menge + " seconds.");
                        tun =
                            "gear.buffs.apply(gear.world.hero(), {id = 'tempo', name = "
                            + Lua.Str(name.Trim())
                            + ", speeds = {move_speed = 80}, seconds = "
                            + menge
                            + "})";
                        break;
                    case "meldung":
                        hin = b.X("Zeigt eine Meldung.", "Shows a message.");
                        tun = "gear.toast.show(" + b.E["titel"] + ", " + Lua.Str(wert) + ")";
                        break;
                    case "schliessen":
                        hin = b.X("Schließt das Fenster.", "Closes the window.");
                        tun = "toggle()";
                        break;
                    default:
                        hin = b.X("Füllt dein Leben auf.", "Restores your health.");
                        tun = "local hero = gear.world.hero()\n    hero:set_hp(hero:max_hp())";
                        break;
                }
                hinweise.Add(new[] { id + " =", Lua.Str(hin) + "," });
                html.Add("<button id=\"" + id + "\" class=\"game-button choice\">" + Html(name.Trim()) + "</button>");
                lua.Add("window:on('#" + id + "', 'click', function()\n    " + tun + "\nend)");
            }
            b.E["hinweise"] = Spalten(hinweise);
            b.E["knoepfe"] = string.Join("\n", lua);
            b.E["knoepfe_html"] = string.Join("\n", html);
            b.E["text_hoch"] = (340 - 44 * n).ToString();
            b.E["kopf"] = b.X("Ein eigenes Fenster: ", "A window of your own: ") + Lua.Kommentar(b.W["titel"]);
            b.Dateien["fenster.rml"] = Lua.Baue(VorlagenLua.FensterRml, b.E, VorlagenLua.Teile, b.De);
        }
    }
}
