using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Ancaria.Kern.Baukasten
{
    using Zeile = Dictionary<string, string>;

    static class Stueckvorlage
    {
        static Feld Id(string id) => Feld.T(id, "", "", "", 200);

        static Feld En(Feld f)
        {
            var e = Feld.T(f.Id + "_en", f.Name, f.Hilfe, "", f.Laenge);
            e.Englisch = true;
            return e;
        }

        static IEnumerable<Feld> Zwei(Feld f)
        {
            yield return f;
            yield return En(f);
        }

        static readonly string[] Ed =  { "Körper", "Feuer", "Magie", "Gift" },
            Ee =  { "physical", "fire", "magic", "poison" };

        public static readonly (string Id, string De, string En, int Max, int Vor, string Einheit)[] Setboni =
        {
            ("angriff", "Angriff", "Attack", 200, 20, "%"),
            ("ruestung", "Verteidigung", "Defence", 200, 20, "%"),
            ("tempo", "Angriffstempo", "Attack speed", 100, 15, ""),
            ("lauf", "Lauftempo", "Running speed", 100, 15, ""),
            ("kunst", "Kampfkünste laden schneller", "Combat arts recharge faster", 200, 20, "%"),
            ("leben", "Leben kehrt schneller zurück", "Life returns faster", 200, 20, "%"),
            ("schaden0", "Körperschaden", "Physical damage", 5000, 40, ""),
            ("schaden1", "Feuerschaden", "Fire damage", 5000, 40, ""),
            ("schaden2", "Magieschaden", "Magic damage", 5000, 40, ""),
            ("schaden3", "Giftschaden", "Poison damage", 5000, 40, ""),
            ("schutz0", "Schutz vor Körperschaden", "Physical resistance", 5000, 40, ""),
            ("schutz1", "Schutz vor Feuer", "Fire resistance", 5000, 40, ""),
            ("schutz2", "Schutz vor Magie", "Magic resistance", 5000, 40, ""),
            ("schutz3", "Schutz vor Gift", "Poison resistance", 5000, 40, ""),
        };

        public static Vorlage Neu()
        {
            Feld Zahl(string id, string de, string en, int max, int schritt = 1) => Feld.Z(id, T.X(de, en), "", 0, 0, max, schritt);
            var teil = new List<Feld>
            {
                Id("nr"),
                Feld.G(
                    "ding",
                    T.X("Aussehen", "Look"),
                    T.X("Bild und Modell kommen von einem Gegenstand aus dem Spiel.", "Picture and model come from an item of the game."),
                    0,
                    true
                ),
            };
            teil.AddRange(Zwei(Feld.T("name", "Name", T.X("So heißt er im Spiel.", "Its name in the game."), "", 40)));
            teil.Add(Id("klassen"));
            teil.Add(
                Feld.W(
                    "guete",
                    T.X("Farbe des Namens", "Color of the name"),
                    T.X("Seltener heißt auch wertvoller.", "Rarer also means worth more."),
                    "8",
                    "0",
                    T.X("Weiß: normal", "White: normal"),
                    "8",
                    T.X("Blau: magisch", "Blue: magic"),
                    "12",
                    T.X("Gelb: selten", "Yellow: rare"),
                    "15",
                    T.X("Gold: einzigartig", "Gold: unique")
                )
            );
            teil.Add(
                Feld.Z(
                    "fassungen",
                    T.X("Freie Plätze für Runen und Schmuck", "Free sockets"),
                    T.X("Füllen kann sie der Schmied.", "The blacksmith fills them."),
                    0,
                    0,
                    4
                )
            );
            for (int e = 0; e < 4; e++)
            {
                teil.Add(Zahl("von" + e, "Schaden: " + Ed[e] + ", von", "Damage: " + Ee[e] + ", from", 30000));
                teil.Add(Zahl("bis" + e, "Schaden: " + Ed[e] + ", bis", "Damage: " + Ee[e] + ", to", 30000));
            }
            for (int e = 0; e < 4; e++)
                teil.Add(Zahl("schutz" + e, "Schutz: " + Ed[e], "Protection: " + Ee[e], 30000));
            teil.Add(Zahl("angriff", "Angriff", "Attack", 3000));
            teil.Add(Zahl("verteidigung", "Verteidigung", "Defence", 3000));
            teil.Add(Id("boni"));
            var tl = Feld.L("teile", T.X("Teile", "Pieces"), "", T.X("Teil", "Piece"), 8, teil.ToArray());
            return new Vorlage
            {
                Id = "gegenstand",
                Gruppe = "ding",
                Bild = "gegenstand",
                Titel = T.X("Eigener Gegenstand", "Item of your own"),
                Lua = Haupt,
                Satz = T.X(
                    "Such dir ein Bild aus, gib deinem Schwert einen Namen, fertig. Geht auch mit Rüstungen, Schmuck und ganzen Sets.",
                    "Pick a picture, give your sword a name, done. Works for armor, jewelry and whole sets, too."
                ),
                Ergebnis = T.X(
                    "Der Gegenstand liegt in deinem Rucksack. Mit I machst du ihn auf.",
                    "The item is in your backpack. Press I to open it."
                ),
                Felder = new[]
                {
                    Feld.W(
                        "bekommen",
                        T.X("Wie bekommt man ihn?", "How do you get it?"),
                        T.X(
                            "Als Ware, Beute oder Belohnung wählst du ihn in den anderen Vorlagen aus.",
                            "Pick it as ware, loot or reward in the other templates."
                        ),
                        "rucksack",
                        "rucksack",
                        T.X("Liegt einmal im Rucksack", "Once in the backpack"),
                        "nein",
                        T.X("Nur beim Händler, als Beute oder Belohnung", "Only from merchants, as loot or reward")
                    ),
                    tl,
                    Feld.S("set", T.X("Die Teile sind ein Set", "The pieces are a set"), "", false),
                }
                    .Concat(Zwei(Feld.T("setname", T.X("Name des Sets", "Name of the set"), "", "", 40)))
                    .Concat(
                        new[]
                        {
                            Feld.L(
                                "setboni",
                                T.X("Bonus für mehrere Teile", "Bonus for several pieces"),
                                "",
                                "Bonus",
                                12,
                                Feld.Z("ab", T.X("Ab so vielen Teilen", "From this many pieces"), "", 2, 2, 8),
                                Feld.W(
                                    "was",
                                    T.X("Was", "What"),
                                    "",
                                    "angriff",
                                    Setboni.SelectMany(b => new[] { b.Id, T.X(b.De, b.En) }).ToArray()
                                ),
                                Feld.Z("wert", T.X("Wie viel", "How much"), "", 20, 1, 5000, 5)
                            ),
                        }
                    )
                    .ToArray(),
                Anfang = w =>
                {
                    w.Liste("teile").Add(Bauer.NeueZeile(tl));
                },
                Fuellen = Fuellen,
            };
        }

        public static void Pruefe(Werte w, Spieldaten d, List<Hinweis> h)
        {
            var l = w.Liste("teile");
            void M(string feld, string de, string en)
            {
                if (!h.Any(x => x.Feld == feld))
                    h.Add(new Hinweis { Feld = feld, Text = T.X(de, en) });
            }
            if (l.Count == 0)
                M("teile", "Such dir ein Bild aus.", "Pick a picture.");
            for (int i = 0; i < l.Count; i++)
            {
                var z = l[i];
                string wo = "teile#" + (i + 1) + ".";
                int Z(string f) => z.TryGetValue(f, out var s) && int.TryParse(s, out int n) ? n : 0;
                if (Eigenstueck.Name(z, true) == "")
                    M(wo + "name", "Er braucht einen Namen.", "It needs a name.");
                if (Z("ding") > 0 && d != null && (d.Satz(Z("ding")) == null || !Eigenstueck.Tragbar(d.Satz(Z("ding"))[5])))
                    M(
                        wo + "ding",
                        "Das kann ein Held nicht tragen. Nimm eine Waffe, eine Rüstung oder Schmuck.",
                        "A hero cannot wear this. Take a weapon, armour or jewellery."
                    );
                if (d != null && d.Setteil(Z("ding")))
                    M(
                        wo + "ding",
                        "Dieses Stück gehört schon zu einem Set aus dem Spiel. Der Setname käme mit. Nimm ein anderes Bild.",
                        "This piece already belongs to a set of the game. The name of that set would come along. Take another picture."
                    );
                for (int e = 0; e < 4; e++)
                    if (Z("von" + e) > Z("bis" + e))
                        M(wo + "von" + e, "„Von“ ist größer als „bis“.", "“From” is larger than “to”.");
                var b = Eigenstueck.LiesBoni(z.TryGetValue("boni", out var s2) ? s2 : "");
                if (b.Count > 8)
                    M(wo + "boni", "Mehr als acht Boni passen nicht auf ein Stück.", "One item cannot hold more than eight bonuses.");
                foreach (var x in b)
                    if (x.Value < x.Key.Min || x.Value > x.Key.Max)
                        M(
                            wo + "boni",
                            "„" + x.Key.De + "“ geht von " + x.Key.Min + " bis " + x.Key.Max + ".",
                            "“" + x.Key.En + "” goes from " + x.Key.Min + " to " + x.Key.Max + "."
                        );
            }
            if (!w.An("set"))
            {
                h.RemoveAll(x => x.Feld.StartsWith("setboni"));
                return;
            }
            if (l.Count < 2)
                M("set", "Ein Set braucht mindestens zwei Teile.", "A set needs at least two pieces.");
            if (w["setname"].Trim() == "" && w["setname_en"].Trim() == "")
                M("setname", "Das Set braucht einen Namen.", "The set needs a name.");
            if (w.Liste("setboni").Count == 0)
                M("setboni", "Gib dem Set mindestens einen Bonus.", "Give the set at least one bonus.");
            int k = 0;
            foreach (var z in w.Liste("setboni"))
            {
                k++;
                if (z.TryGetValue("ab", out var a) && int.TryParse(a, out int n) && n > l.Count && l.Count >= 2)
                    M("setboni#" + k + ".ab", "Dein Set hat nur " + l.Count + " Teile.", "Your set has only " + l.Count + " pieces.");
            }
        }

        static string L2(string de, string en, bool deutsch)
        {
            de = de.Trim();
            en = en.Trim();
            if (de == "")
                de = en;
            if (en == "")
                en = de;
            return "{de = " + Lua.Str(de) + ", en = " + Lua.Str(en) + "}";
        }

        static void Fuellen(Bau b)
        {
            var l = b.W.Liste("teile");
            var t = new StringBuilder();
            string G(Zeile z, string f) => z.TryGetValue(f, out var s) ? s ?? "" : "";
            foreach (var z in l)
            {
                int ding = int.TryParse(G(z, "ding"), out int n) ? n : 0;
                var vor = b.D?.Satz(ding);
                if (vor == null)
                    throw new InvalidOperationException(
                        b.X("Für eigene Gegenstände brauche ich deinen Spielordner.", "Items of your own need your game folder.")
                    );
                var r = Eigenstueck.Bauen(z, vor, b.Id);
                var boni = Eigenstueck.LiesBoni(G(z, "boni"));
                t.Append(
                    "-- "
                        + Lua.Kommentar(Eigenstueck.Name(z, b.De))
                        + b.X(", sieht aus wie ", ", looks like ")
                        + Lua.Kommentar(b.DingName(ding.ToString()))
                        + b.X(". Stufe ", ". Level ")
                        + r[25]
                        + b.X(", ab Heldenstufe ", ", from hero level ")
                        + r[20]
                        + ".\n"
                );
                if (boni.Count > 0)
                    t.Append(
                        "-- " + string.Join(", ", boni.Select(x => b.X(x.Key.De, x.Key.En) + " +" + x.Value + (x.Key.Einheit ?? ""))) + "\n"
                    );
                t.Append(
                    "{type = "
                        + Bau.Nr(G(z, "nr"))
                        + ", base = "
                        + ding
                        + ", name = "
                        + L2(G(z, "name"), G(z, "name_en"), b.De)
                        + ",\n values = '"
                        + string.Concat(r.Select(x => x.ToString("x2")))
                        + "'},\n"
                );
            }
            b.E["teile"] = t.ToString();
            b.E["bekommen"] = b.W["bekommen"] == "nein" ? "false" : "true";
            bool set = b.W.An("set") && l.Count > 1;
            b.Wenn("set", set);
            b.E["setname"] = L2(b.W["setname"], b.W["setname_en"], b.De);
            var sb = new StringBuilder();
            if (set)
                foreach (
                    var g in b
                        .W.Liste("setboni")
                        .GroupBy(z => int.TryParse(G(z, "ab"), out int n) ? Math.Max(2, Math.Min(l.Count, n)) : 2)
                        .OrderBy(g => g.Key)
                )
                    sb.Append("[" + g.Key + "] = " + Setbonus(g.ToList(), b.De) + ",\n");
            b.E["setboni"] = sb.ToString();
            var namen = l.Select(z => Eigenstueck.Name(z, b.De)).ToList();
            b.E["kopf"] =
                b.X(
                    l.Count == 1 ? "Ein eigener Gegenstand: " : "Eigene Gegenstände: ",
                    l.Count == 1 ? "An item of your own: " : "Items of your own: "
                ) + Lua.Kommentar(string.Join(", ", namen));
            b.Beschreibung = b.X(
                "Eigene Gegenstände: "
                    + string.Join(", ", namen)
                    + ". Lass den Mod an, solange ein Held sie hat. Ohne ihn verschwinden sie beim nächsten Speichern.",
                "Own items: "
                    + string.Join(", ", namen)
                    + ". Keep the mod on as long as a hero has them. Without it they vanish with the next save."
            );
        }

        static string Setbonus(List<Zeile> l, bool deutsch)
        {
            string[] el = { "physical", "fire", "magic", "poison" };
            var stats = new List<string>();
            var faktor = new List<string>();
            var tempo = new List<string>();
            var de = new List<string>();
            var en = new List<string>();
            var inv = CultureInfo.InvariantCulture;
            foreach (var g in l.Where(z => z.TryGetValue("was", out var w) && Setboni.Any(b => b.Id == w)).GroupBy(z => z["was"]))
            {
                var b = Setboni.First(x => x.Id == g.Key);
                int v = g.Sum(z => z.TryGetValue("wert", out var s) && int.TryParse(s, out int n) ? n : 0);
                string f = (1 + v / 100.0).ToString("0.##", inv);
                de.Add(b.De + ": +" + v + b.Einheit);
                en.Add(b.En + ": +" + v + b.Einheit);
                if (b.Id == "angriff")
                    faktor.Add("attack_factor = " + f);
                else if (b.Id == "ruestung")
                    faktor.Add("armor_factor = " + f);
                else if (b.Id == "kunst")
                    faktor.Add("art_regen_factor = " + f);
                else if (b.Id == "leben")
                    faktor.Add("regen_factor = " + f);
                else if (b.Id == "tempo")
                    tempo.Add("attack_speed = " + v);
                else if (b.Id == "lauf")
                    tempo.Add("move_speed = " + v);
                else
                {
                    string e = el[b.Id[b.Id.Length - 1] - '0'];
                    if (b.Id.StartsWith("schaden"))
                    {
                        stats.Add("damage_min_" + e + " = " + v);
                        stats.Add("damage_max_" + e + " = " + v);
                    }
                    else
                        stats.Add("resist_" + e + " = " + v);
                }
            }
            string Tab(string n, List<string> x) => x.Count == 0 ? "" : n + " = {" + string.Join(", ", x) + "}, ";
            string Txt(List<string> x) => "{" + string.Join(", ", x.Select(Lua.Str)) + "}";
            return "{"
                + Tab("stats", stats)
                + Tab("factors", faktor)
                + Tab("speeds", tempo)
                + "text = {de = "
                + Txt(de)
                + ", en = "
                + Txt(en)
                + "}}";
        }

        const string Haupt = """
--@teil kopf

--@teil aendern
-- type: die Nummer. Sie steht in deinen Spielständen, also nie ändern. base: von diesem Gegenstand kommen Bild und Modell.--@de
-- type: the number. Your savegames keep it, so never change it. base: picture and model come from this item.--@en
-- values: Schaden, Schutz, Boni und so weiter, so wie das Spiel sie speichert. Das ändert man am besten im Baukasten.--@de
-- values: damage, protection, bonuses and so on, the way the game stores them. Best changed in the builder.--@en
local ITEMS = {
    {{teile}}
}
local GIFT = {{bekommen}}      -- true: liegt in jedem Spielstand einmal im Rucksack--@de
local GIFT = {{bekommen}}      -- true: lies in the backpack once in every savegame--@en
--@wenn set
local SET = {{setname}}
local SET_BONUSES = {          -- so viele Teile muss der Held tragen--@de
local SET_BONUSES = {          -- this many pieces the hero must wear--@en
    {{setboni}}
}
--@ende

--@teil arbeit
-- Spricht das Spiel deutsch? Auf die Einstellung ist kein Verlass, also fragen wir nach einem Namen.--@de
-- Does the game speak German? The setting cannot be trusted, so we ask for a name.--@en
local types = gear.data.object_types
local function language()
    local orc = types:find('ORC_WARRIOR.GRN')
    return orc and types:display_name(orc) == 'Orkkrieger' and 'de' or 'en'
end

-- Die Nummern gelten nur, solange das Spiel läuft. Darum meldet der Mod seine Gegenstände jedes Mal neu an.--@de
-- The numbers last only as long as the game runs. So the mod announces its items every time.--@en
local defined, taken = false, {}
local function ours(item)      -- hat schon ein anderer Mod diese Nummer?--@de
local function ours(item)      -- does another mod have this number already?--@en
    if (types:kind(item.type) or 0) == 0 then return true end
    local record = gear.inv.type_record(item.type)
    return record and record:sub(503, 508) == item.values:sub(247, 252) and record:sub(513, 514) == item.values:sub(257, 258)
end
local function define_items()
    if defined or not gear.inv.type_record(ITEMS[1].base) then return end
    local lang = language()
    for _, item in ipairs(ITEMS) do
        if not ours(item) then
            taken[item.type] = true
            print('Nummer ' .. item.type .. ' benutzt schon ein anderer Mod. Bau deinen Mod im Baukasten neu, dann bekommt er eine andere.')--@de
            print('another mod already uses number ' .. item.type .. '. Build your mod again, then it gets another one.')--@en
        else
            local name = gear.text.key(gear.mod.id .. '.' .. item.type, item.name[lang])
            local ok, problem = gear.inv.define_type(item.type, item.base, name, {values = item.values})
            if not ok then
                if tostring(problem):find('type table is not there', 1, true) then return end
                taken[item.type] = true
                print('Gegenstand ' .. item.type .. ' ging nicht: ' .. tostring(problem))--@de
                print('item ' .. item.type .. ' failed: ' .. tostring(problem))--@en
            end
        end
    end
--@wenn set
    local pieces, bonuses = {}, {}
    for i, item in ipairs(ITEMS) do pieces[i] = {type = item.type, name = item.name[lang]} end
    for count, bonus in pairs(SET_BONUSES) do
        bonuses[count] = {stats = bonus.stats, factors = bonus.factors, speeds = bonus.speeds, text = bonus.text[lang]}
    end
    gear.sets.define{id = gear.mod.id, name = SET[lang], pieces = pieces, bonuses = bonuses}
--@ende
    defined = true
end
define_items()
gear.every(0.5, define_items)
gear.on('session.start', define_items)

--@teil gib

-- Hat der Held das Stück schon? Rucksack, Truhe, am Körper und in den Waffenplätzen nachsehen.--@de
-- Does the hero have it already? Look in the backpack, the chest, on the body and in the weapon slots.--@en
local function has(item_type)
    for _, box in ipairs{'backpack', 'chest'} do
        local container = gear.inv.container(box)
        for _, item in ipairs(container and container:items() or {}) do if item.type == item_type then return true end end
    end
    local hero = gear.world.hero()
    for _, worn in ipairs(hero:equipment() or {}) do if worn.item.type == item_type then return true end end
    local weapons = hero:weapon_slots()
    for _, slot in ipairs(weapons and weapons.slots or {}) do
        for _, item in pairs(slot) do if type(item) == 'table' and item.type == item_type then return true end end
    end
    return false
end

local note = gear.store.game('given.json', {given = {}})
local function hand_out(all)
    local names = {}
    for _, item in ipairs(ITEMS) do
        local key = tostring(item.type)
        if not taken[item.type] and (all or not note.data.given[key] and not has(item.type)) then
            if all then                      -- beim Ausprobieren: das alte Stück im Rucksack geht, das neue kommt--@de
            if all then                      -- trying it out: the old one in the backpack goes, the new one comes--@en
                local backpack = gear.inv.container('backpack')
                for _, old in ipairs(backpack:items()) do if old.type == item.type then gear.inv.remove(backpack, old.id) end end
            end
            give(item.type)
            names[#names + 1] = item.name[language()]
        end
        note.data.given[key] = true
    end
    note:changed()
    if #names > 0 then
        print('Im Rucksack: ' .. table.concat(names, ', '))--@de
        print('in the backpack: ' .. table.concat(names, ', '))--@en
        gear.toast.show(language() == 'de' and 'Neu im Rucksack' or 'New in your backpack', table.concat(names, ', '))
    end
end

local function place()
    define_items()
    if GIFT then hand_out(false) end
end

--@teil bereit

-- „Ausprobieren“ im Baukasten legt probe.json in diesen Ordner. Dann gibt es alles sofort. Spieler bekommen das nie zu sehen.--@de
-- “Try it” in the builder puts probe.json into this folder. Then everything comes at once. Players never see this.--@en
gear.every(1, function()
    local text = ready and gear.world.hero() and gear.read('probe.json')
    local order = text and gear.json.decode(text)
    if type(order) ~= 'table' or order.done or math.abs(os.time() - (order.time or 0)) > 1800 then return end
    order.done = true
    gear.save('probe.json', gear.json.encode(order))
    hand_out(true)
end)
""";
    }
}
