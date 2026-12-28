using System.Collections.Generic;

namespace Ancaria.Kern.Baukasten
{
    static class VorlagenLua
    {
        public static readonly Dictionary<string, string> Teile = new Dictionary<string, string>
        {
            ["kopf"] = """
-- {{kopf}}
-- Gebaut mit dem Mod-Baukasten der Ancaria-Werkstatt. Der Code gehört dir: ändern, lernen, weitergeben.--@de
-- Built with the mod builder of the Ancaria-Werkstatt. The code is yours: change it, learn from it, share it.--@en
""",
            ["aendern"] = """
-- ---- Das kannst du gefahrlos ändern ------------------------------------------------------------------------ --@de
-- ---- Safe to change ---------------------------------------------------------------------------------------- --@en
""",
            ["arbeit"] = """
-- ---- Ab hier arbeitet der Mod ------------------------------------------------------------------------------ --@de
-- ---- From here on the mod does its work -------------------------------------------------------------------- --@en
""",
            ["frisch"] = """
-- „Ausprobieren“ im Baukasten legt frisch.json in diesen Ordner. Dann fängt hier einmal alles von vorn an, auch wer--@de
-- schon besiegt ist, steht wieder da. Beim normalen Spielen gibt es die Datei nicht.--@de
-- “Try it out” in the builder puts frisch.json into this folder. Then everything starts over once, and whoever was--@en
-- beaten is back. In normal play the file does not exist.--@en
local fresh = math.abs(os.time() - (tonumber(gear.store.load('frisch.json', {}).time) or 0)) < 1800
if fresh then gear.save('frisch.json', '{}') end
""",
            ["uebrig"] = """
--@teil frisch

-- Merkt sich im Spielstand, wo und wie die Figur hingestellt wurde. Änderst du das oben, stellt place() sie neu hin.--@de
-- Ein Spielstand ohne diese Notiz ist älter, dort bleibt die Figur stehen.--@de
-- Remembers in the savegame where and how the figure was placed. Change that above and place() puts it there anew.--@en
-- A savegame without this note is older, there the figure stays where it is.--@en
local spot = gear.store.game('platz.json', {})
local function changed(now)
    local before, again = spot.data.at, fresh
    if before ~= now then
        again = again or before ~= nil
        spot.data.at = now
        spot:changed()
    end
    fresh = false
    return again
end

-- Schaltest du den Mod mit F11 aus und ein, weiß er nur noch, was beim letzten Speichern galt. Steht seine Figur--@de
-- trotzdem noch irgendwo in der Welt, kommt sie hier weg. Sonst gäbe es sie gleich zweimal. all: auch die bekannten.--@de
-- When you switch the mod off and on with F11, it only knows what was true at the last save. If its figure still--@en
-- stands somewhere in the world, it goes away here. Otherwise there would be two of them. all: the known ones, too.--@en
local function clear_old(kind, all)
    local known, corner = {}, 6340 * gear.world.TILE
    for _, entry in ipairs(all and {} or gear.npc.list(kind)) do known[entry.creature.id] = true end
    for layer = 0, 64 do
        for _, creature in ipairs(gear.world.creatures_near(PLACE.x, PLACE.y, 999999, {layer = layer, limit = 4096})) do
            if not known[creature.id] and gear.npc.of(creature) == kind then
                -- Erst in eine leere Ecke der Karte, dann weg. Sonst bliebe ihr Bild stehen.--@de
                -- First to an empty corner of the map, then away. Otherwise its picture would stay.--@en
                creature:teleport(corner + math.random(0, 2700), corner + math.random(0, 2700), 0)
                gear.npc.remove(creature)
            end
        end
    end
end
""",
            ["bereit"] = """
-- place() läuft nach jedem Spielstart und nach jedem Laden genau einmal.--@de
-- place() runs exactly once after every start and after every load.--@en
local ready = false
gear.on('session.start', function() ready = false end)
gear.on('savegame.changed', function() ready = false end)
gear.on('simulation.tick', function()          -- läuft erst, wenn die Welt wirklich geladen ist--@de
gear.on('simulation.tick', function()          -- runs only once the world is really there--@en
    if ready or not gear.world.hero() or gear.mp.mode() ~= 'single' then return end
    ready = true
    place()
end)
""",
            ["gib"] = """
-- Legt einen Gegenstand in den Rucksack. Ist kein Platz, bleibt er vor dem Helden liegen.--@de
-- Puts an item into the backpack. If there is no room it stays on the ground in front of the hero.--@en
local function give(item_type)
    local x, y, layer = gear.world.hero():position()
    local item, problem = gear.world.spawn(item_type, x, y, {layer = layer})
    if not item then
        print('Gegenstand ' .. item_type .. ' ging nicht: ' .. tostring(problem))--@de
        print('item ' .. item_type .. ' failed: ' .. tostring(problem))--@en
        return
    end
    local backpack = gear.inv.container('backpack')
    local column, row = backpack:free_spot(gear.inv.size(item.id))
    if column then backpack:put(item.id, column, row) end
end
""",
            ["menue"] = """
-- Eintrag im Ancaria-Menü (Taste Ende). Ohne diesen Zusatz-Mod passiert hier einfach nichts.--@de
-- An entry in the Ancaria menu (End key). Without that extra mod nothing happens here.--@en
local OPEN = gear.mod.id .. '.open'
local function menu_entry()
    local entry = {titel = {{titel}}, text = {{menuetext}}}
    gear.emit('ancaria.eintrag', {id = gear.mod.id, reihenfolge = 500, de = entry, en = entry, ereignis = OPEN})
end
gear.on('load', menu_entry)
gear.on('ancaria.suche', menu_entry)
gear.on(OPEN, function() if not window then toggle() end end)
gear.keys.on('open', toggle)
""",
        };

        public const string Haendler = """
--@teil kopf

--@teil aendern
local NAME  = {{name}}
local LOOK  = {{aussehen}}    -- {{aussehen_name}}
local PLACE = {x = {{x}}, y = {{y}}, layer = {{ebene}}}
--@wenn ware
local ONLY_MY_WARES = {{nur_eigene}}         -- true: er verkauft nur, was unten steht--@de
local ONLY_MY_WARES = {{nur_eigene}}         -- true: sells nothing but the list below--@en
local WARES = {
    {{ware}}
}
--@ende
--@teil arbeit

require 'schnellladen'    -- damit der Mod auch nach F8 (Schnellladen) zum richtigen Spielstand gehört--@de
require 'schnellladen'    -- so the mod still belongs to the right savegame after F8 (quick load)--@en

local KIND = gear.mod.id .. '.trader'
local TRADE = gear.world.FLAGS.state.{{flagge}}    -- {{flagge_text}}

gear.npc.define(KIND, {type = LOOK, name = NAME})

--@teil uebrig

-- Stellt den Händler einmal je Spielstand hin. gear.npc merkt sich die Figur zusammen mit dem Spielstand.--@de
-- Puts the trader into the world once per savegame. gear.npc remembers him together with the savegame.--@en
local function place()
    clear_old(KIND, changed(table.concat({LOOK, PLACE.x, PLACE.y, PLACE.layer}, ' ')))
    if #gear.npc.list(KIND) == 0 then
        local trader, problem = gear.npc.spawn(KIND, PLACE.x, PLACE.y, {layer = PLACE.layer})
        if not trader then
            print('Der Händler konnte nicht erscheinen: ' .. tostring(problem))--@de
            print('the trader could not appear: ' .. tostring(problem))--@en
            return
        end
        print(NAME .. ' steht jetzt bei ' .. PLACE.x .. ', ' .. PLACE.y)--@de
        print(NAME .. ' now stands at ' .. PLACE.x .. ', ' .. PLACE.y)--@en
    end
    for _, entry in ipairs(gear.npc.list(KIND)) do
        entry.creature:set_flags('state', TRADE)     -- damit öffnet ein Klick das Fenster des Spiels--@de
        entry.creature:set_flags('state', TRADE)     -- a click now opens the game's own window--@en
    end
end

--@teil bereit
--@wenn ware

-- Auf welche Seite des Handelsfensters gehört ein Gegenstand (Waffen, Rüstungen, Verschiedenes)?--@de
-- Which page of the trade window does an item belong to (weapons, armour, miscellaneous)?--@en
local function page_of(item_type, pages)
    local kind = gear.data.object_types:kind(item_type)
    for _, page in ipairs(pages) do
        for _, group in ipairs(page.categories) do
            if group.category == kind then return page.container end
        end
    end
    return pages[#pages].container
end

local function fill_shelves()
    local shop = gear.shop.info()
    local trader = shop and gear.world.object(shop.merchant)
    if not trader or gear.npc.of(trader) ~= KIND then return end     -- ein anderer Händler: Finger weg--@de
    if not trader or gear.npc.of(trader) ~= KIND then return end     -- some other trader: hands off--@en
    local on_sale = {}
    for _, item in ipairs(gear.shop.items()) do
        if ONLY_MY_WARES then gear.shop.remove(item.id) else on_sale[item.type] = true end
    end
    for _, ware in ipairs(WARES) do
        if not on_sale[ware.type] then
            local id, problem = gear.shop.add{container = page_of(ware.type, shop.pages),
                type = ware.type, quality = ware.quality}
            if not id then print('Ware ' .. ware.type .. ' passte nicht: ' .. tostring(problem)) end--@de
            if not id then print('ware ' .. ware.type .. ' did not fit: ' .. tostring(problem)) end--@en
        end
    end
end

-- Das Spiel füllt die drei Seiten nacheinander. Erst wenn alle fertig sind, räumen wir ein.--@de
-- The game fills the three pages one after the other. We stock ours once all of them are done.--@en
local waiting = false
gear.on('shop.stock', function()
    if waiting then return end
    waiting = true
    gear.after(0.05, function() waiting = false; fill_shelves() end)
end)
--@ende
""";

        public const string Gespraech = """
--@teil kopf

--@teil aendern
local NAME  = {{name}}
local LOOK  = {{aussehen}}    -- {{aussehen_name}}
local PLACE = {x = {{x}}, y = {{y}}, layer = {{ebene}}}
local HELLO = {{begruessung}}
local BYE   = {{abschied}}
--@wenn geschenk
local GIFT  = {gold = {{gold}}, item = {{ding}}, text = {{geschenktext}}}    -- {{ding_name}}
--@ende
--@teil arbeit

require 'schnellladen'    -- damit der Mod auch nach F8 (Schnellladen) zum richtigen Spielstand gehört--@de
require 'schnellladen'    -- so the mod still belongs to the right savegame after F8 (quick load)--@en

local KIND = gear.mod.id .. '.person'
--@wenn geschenk

-- Diese kleine Notiz gehört zum Spielstand: Das Geschenk gibt es nur einmal je Held.--@de
-- This little note belongs to the savegame: every hero gets the present only once.--@en
local note = gear.store.game('notiz.json', {given = false})
--@ende
--@wenn geschenk_ding

--@teil gib
--@ende

gear.npc.define(KIND, {
    type = LOOK,
    name = NAME,
    dialog = {
        start = 'hello',
        pages = {
            hello = {
                text = HELLO,
                options = {
                    {{fragen}}
--@wenn geschenk
                    {label = 'Ein Geschenk?', go = 'gift',--@de
                    {label = 'Anything for me?', go = 'gift',--@en
                        when = function() return not note.data.given end,     -- nur, solange es noch da ist--@de
                        when = function() return not note.data.given end,     -- only while there is one left--@en
                        on = function()
                            note.data.given = true
                            note:changed()
--@wenn geschenk_gold
                            gear.world.hero():add_gold(GIFT.gold)
--@ende
--@wenn geschenk_ding
                            give(GIFT.item)
--@ende
                        end},
--@ende
                    {label = BYE, close = true},
                },
            },
            {{antworten}}
--@wenn geschenk
            gift = {text = GIFT.text, options = {{{zurueck}}}},
--@ende
        },
    },
})

--@teil uebrig

-- Stellt die Person einmal je Spielstand hin. gear.npc merkt sich die Figur zusammen mit dem Spielstand.--@de
-- Puts the person into the world once per savegame. gear.npc remembers the figure together with the savegame.--@en
local function place()
--@wenn geschenk
    if fresh then note.data.given = false note:changed() end
--@ende
    clear_old(KIND, changed(table.concat({LOOK, PLACE.x, PLACE.y, PLACE.layer}, ' ')))
    if #gear.npc.list(KIND) > 0 then return end
    local person, problem = gear.npc.spawn(KIND, PLACE.x, PLACE.y, {layer = PLACE.layer})
    if person then
        print(NAME .. ' steht jetzt bei ' .. PLACE.x .. ', ' .. PLACE.y)--@de
        print(NAME .. ' now stands at ' .. PLACE.x .. ', ' .. PLACE.y)--@en
    else
        print('Die Person konnte nicht erscheinen: ' .. tostring(problem))--@de
        print('the person could not appear: ' .. tostring(problem))--@en
    end
end

--@teil bereit
""";

        public const string Boss = """
--@teil kopf

--@teil aendern
local NAME   = {{name}}
local TYPE   = {{kreatur}}    -- {{kreatur_name}}
local PLACE  = {x = {{x}}, y = {{y}}, layer = {{ebene}}}
local LEVEL  = {{stufe}}
local HEALTH = {{leben}}                      -- so oft das Leben, das er sonst hätte--@de
local DAMAGE = {{schaden}}                      -- so oft der Schaden, den er sonst macht--@de
local HEALTH = {{leben}}                      -- times the health he would have--@en
local DAMAGE = {{schaden}}                      -- times the damage he would deal--@en
local SIZE   = {{groesse}}                    -- 1 = normal--@de
local SIZE   = {{groesse}}                    -- 1 = normal--@en
local SHOUT  = {{ruf}}
local GOLD   = {{gold}}
--@wenn ding
local LOOT   = {{ding}}    -- {{ding_name}}
--@ende
--@wenn gefolge
local GUARDS = {type = {{gefolge_art}}, name = {{gefolge_name}}, count = {{gefolge_zahl}}}
--@ende
local BACK_AFTER = {{wiederkehr}}                  -- Minuten bis er wiederkommt, 0 = nie--@de
local BACK_AFTER = {{wiederkehr}}                  -- minutes until he comes back, 0 = never--@en
--@teil arbeit

require 'schnellladen'    -- damit der Mod auch nach F8 (Schnellladen) zum richtigen Spielstand gehört--@de
require 'schnellladen'    -- so the mod still belongs to the right savegame after F8 (quick load)--@en

local KIND = gear.mod.id .. '.boss'
gear.npc.define(KIND, {type = TYPE, name = NAME})
local GUARD = gear.mod.id .. '.guard'
--@wenn gefolge
gear.npc.define(GUARD, {type = GUARDS.type, name = GUARDS.name})
--@sonst
gear.npc.define(GUARD, {type = TYPE, name = NAME})     -- damit auch Begleiter aus einer früheren Fassung weggehen--@de
gear.npc.define(GUARD, {type = TYPE, name = NAME})     -- so that companions of an earlier version go away, too--@en
--@ende

-- Gehört zum Spielstand: lebt er, ist er besiegt, und wo lag er zuletzt?--@de
-- Belongs to the savegame: is he alive, is he beaten, and where was he last?--@en
local note = gear.store.game('boss.json', {state = 'none'})
local shouted = false

local function look(boss)
    boss:set_flags('behavior', gear.world.FLAGS.behavior.BOSS)     -- der rote Ring unter den Füßen--@de
    boss:set_flags('behavior', gear.world.FLAGS.behavior.BOSS)     -- the red ring under his feet--@en
    if SIZE ~= 1 then boss:set_pet{scale = SIZE} end
end

--@teil uebrig

local function place()
    shouted = false
    if fresh then note.data = {state = 'none'} end
--@wenn gefolge
    local again = changed(table.concat({TYPE, PLACE.x, PLACE.y, PLACE.layer, LEVEL, SIZE, GUARDS.type, GUARDS.count}, ' '))
--@sonst
    local again = changed(table.concat({TYPE, PLACE.x, PLACE.y, PLACE.layer, LEVEL, SIZE}, ' '))
--@ende
    if note.data.state == 'beaten' then return end
    clear_old(KIND, again)
    local boss = gear.npc.list(KIND)[1]
    if boss then                                       -- er steht schon da (Spielstand geladen)--@de
    if boss then                                       -- he is already there (savegame loaded)--@en
        look(boss.creature)
        -- Leben und Schaden mal X vergisst das Spiel beim Speichern, also noch einmal sagen--@de
        -- the game forgets health and damage times X when it saves, so say it again--@en
        boss.creature:set_modifiers{health = HEALTH, damage = DAMAGE, base_hp = note.data.base_hp}
        return
    end
    clear_old(GUARD, true)
    local creature, problem = gear.npc.spawn(KIND, PLACE.x, PLACE.y, {layer = PLACE.layer})
    if not creature then
        print('Der Boss konnte nicht erscheinen: ' .. tostring(problem))--@de
        print('the boss could not appear: ' .. tostring(problem))--@en
        return
    end
    gear.npc.hostile(creature, {level = LEVEL, health = HEALTH, damage = DAMAGE, aggro = 900})
    look(creature)
--@wenn gefolge
    for i = 1, GUARDS.count do
        local x, y = gear.world.around(PLACE.x, PLACE.y, 90, 170)
        local guard = gear.npc.spawn(GUARD, x, y, {layer = PLACE.layer})
        if guard then gear.npc.hostile(guard, {level = math.max(1, LEVEL - 3), aggro = 900}) end
    end
--@ende
    note.data = {state = 'alive', id = creature.id, base_hp = math.max(1, math.floor(creature:max_hp() / HEALTH + 0.5))}
    note:changed()
    print(NAME .. ' wartet bei ' .. PLACE.x .. ', ' .. PLACE.y)--@de
    print(NAME .. ' waits at ' .. PLACE.x .. ', ' .. PLACE.y)--@en
end

--@teil bereit

local function reward(boss)
    local x, y, layer = PLACE.x, PLACE.y, PLACE.layer
    if boss:exists() then x, y, layer = boss:position() end
    if GOLD > 0 then gear.world.hero():add_gold(GOLD) end
--@wenn ding
    gear.world.spawn(LOOT, x + 20, y + 20, {layer = layer})
--@ende
    gear.toast.show(NAME .. ' ist besiegt!', GOLD > 0 and (GOLD .. ' Gold für dich.') or '')--@de
    gear.toast.show(NAME .. ' is beaten!', GOLD > 0 and (GOLD .. ' gold for you.') or '')--@en
    print(NAME .. ' ist besiegt')--@de
    print(NAME .. ' is beaten')--@en
    note.data = {state = 'beaten', at = os.time()}
    note:changed()
end

-- Zweimal je Sekunde nachsehen: Ist der Held nah genug? Ist der Boss tot? Ist es Zeit für die Rückkehr?--@de
-- Look twice a second: is the hero close? Is the boss dead? Is it time for his return?--@en
gear.every(0.5, function()
    local hero = gear.world.hero()
    if not ready or not hero then return end
    if note.data.state == 'alive' then
        local boss = gear.world.object(note.data.id)
        if not boss then return end
        if boss:is_dead() then
            reward(boss)
        elseif not shouted and SHOUT ~= '' and (hero:distance(boss) or 9999) < 700 then
            shouted = true
            gear.toast.show(NAME, SHOUT)
        end
    elseif note.data.state == 'beaten' and BACK_AFTER > 0 and os.time() - note.data.at > BACK_AFTER * 60 then
        note.data = {state = 'none'}
        ready = false        -- gleich stellt place() ihn wieder hin--@de
        ready = false        -- place() puts him back in a moment--@en
    end
end)
""";

        public const string Beute = """
--@teil kopf

--@teil aendern
--@wenn ding
local ITEM   = {{ding}}    -- {{ding_name}}
local CHANCE = {{chance}}            -- in Prozent--@de
local CHANCE = {{chance}}            -- in percent--@en
--@wenn bestimmte
local ENEMIES = {
    {{gegner}}
}
--@ende
--@ende
--@wenn allgemein
local MORE_LOOT = {{menge}}         -- 1 = wie im Spiel, 2 = doppelt so oft--@de
local MORE_LOOT = {{menge}}         -- 1 = as in the game, 2 = twice as often--@en
local MORE_RARE = {{selten}}         -- 1 = wie im Spiel, 2 = seltene Stücke doppelt so oft--@de
local MORE_RARE = {{selten}}         -- 1 = as in the game, 2 = rare finds twice as often--@en
--@ende
--@teil arbeit
--@wenn allgemein

-- Nur wenn du allein spielst. In einem Netzwerkspiel bleibt alles, wie es ist.--@de
-- Only when you play alone. In a network game everything stays as it is.--@en
gear.on('session.start', function()
    local alone = gear.mp.mode() == 'single'
    gear.drops.chance_scale(alone and MORE_LOOT or 1)
    -- Güte 1 bis 14: ab 12 zeigt das Spiel den Namen gelb (selten).--@de
    -- quality 1 to 14: from 12 on the game shows the name in yellow (rare).--@en
    gear.drops.rarity_weights(alone and {[12] = MORE_RARE, [13] = MORE_RARE, [14] = MORE_RARE} or nil)
end)
--@ende
--@wenn ding

-- Das Spiel ruft uns jedes Mal, wenn eine Kreatur stirbt und ihre Beute ausgewürfelt wird.--@de
-- The game calls us every time a creature dies and its loot is rolled.--@en
gear.on('drops.roll', function(roll)
    if gear.mp.mode() ~= 'single' then return end        -- nur, wenn du allein spielst--@de
    if gear.mp.mode() ~= 'single' then return end        -- only when you play alone--@en
--@wenn bestimmte
    if not ENEMIES[roll.creature] then return end
--@sonst
    if gear.data.object_types:kind(roll.creature) ~= 3 then return end      -- 3 = Kreatur, also keine Truhe--@de
    if gear.data.object_types:kind(roll.creature) ~= 3 then return end      -- 3 = creature, so not a chest--@en
--@ende
    if gear.drops.random(10000) >= CHANCE * 100 then return end             -- diesmal Pech gehabt--@de
    if gear.drops.random(10000) >= CHANCE * 100 then return end             -- no luck this time--@en
    local dead = gear.world.object(roll.id)
    if not dead then return end
    local x, y, layer = dead:position()
    gear.after(0.1, function()       -- kurz warten, bis das Spiel mit seiner Beute fertig ist--@de
    gear.after(0.1, function()       -- wait a moment until the game is done with its own loot--@en
        local item, problem = gear.world.spawn(ITEM, x + 15, y + 15, {layer = layer})
        if item then
            print('Beute gefallen: ' .. gear.data.object_types:label(ITEM))--@de
            print('dropped: ' .. gear.data.object_types:label(ITEM))--@en
        else
            print('Beute ging nicht: ' .. tostring(problem))--@de
            print('drop failed: ' .. tostring(problem))--@en
        end
    end)
end)
--@ende
""";

        public const string Text = """
--@teil kopf
--@wenn laufzeit

-- ---- Das kannst du gefahrlos ändern: links die Nummer des Textes, rechts dein neuer Text ------------------------ --@de
-- ---- Safe to change: the number of the text on the left, your new text on the right ---------------------------- --@en
local TEXTS = {
    {{texte}}
}
-- -----------------------------------------------------------------------------------------------------------------

local before = {}        -- was vorher dort stand, damit es beim Ausschalten zurückkommt--@de
local before = {}        -- what was there before, so it comes back when the mod is switched off--@en

gear.on('session.start', function()
    for number, text in pairs(TEXTS) do
        before[number] = before[number] or gear.text.get(number)
        local ok, problem = gear.text.set(number, text)
        if not ok then print('Text ' .. number .. ' ging nicht: ' .. tostring(problem)) end--@de
        if not ok then print('text ' .. number .. ' failed: ' .. tostring(problem)) end--@en
    end
end)

gear.on('unload', function()
    for number, text in pairs(before) do
        -- Über 63 Zeichen geht das im laufenden Spiel nicht gut. So ein Text kommt beim nächsten Start zurück.--@de
        -- Above 63 characters this goes wrong in a running game. Such a text comes back on the next start.--@en
        if select(2, text:gsub('[^' .. string.char(128) .. '-' .. string.char(191) .. ']', '')) <= 63 then gear.text.set(number, text) end
    end
end)
--@ende
--@wenn datei

-- Lange Texte (Gespräche, Questbuch) stehen in den Dateien texte_*.lua. overlay.txt sagt dem Spiel,--@de
-- dass es sie beim Start in seine eigenen Texte einsetzen soll. Die Spieldateien bleiben, wie sie sind.--@de
-- Long texts (talks, quest book) are in the files texte_*.lua. overlay.txt tells the game to put them--@en
-- into its own texts when it starts. The files of the game stay as they are.--@en
--@ende
""";

        public const string Gegnerwerte = """
--@teil kopf

--@teil aendern
-- health = 2: hält doppelt so viel aus. damage = 1.5: trifft um die Hälfte härter. 1 = wie im Spiel.--@de
-- health = 2: takes twice as much. damage = 1.5: hits half as hard again. 1 = as in the game.--@en
local ENEMIES = {
    {{gegner}}
}
--@wenn alle
local ALL_OTHERS = {health = {{alle_leben}}, damage = {{alle_schaden}}}      -- alle anderen Gegner--@de
local ALL_OTHERS = {health = {{alle_leben}}, damage = {{alle_schaden}}}      -- every other enemy--@en
--@ende
--@teil arbeit

local NOTHING = {health = 1, damage = 1}
local function values_of(creature_type, id)
--@wenn alle
    if ENEMIES[creature_type] then return ENEMIES[creature_type] end
    local hero, creature = gear.world.hero(), gear.world.object(id)
    if hero and creature and hero:is_enemy(creature) then return ALL_OTHERS end
    return NOTHING
--@sonst
    return ENEMIES[creature_type] or NOTHING
--@ende
end

-- Das Spiel fragt uns bei jedem Treffer, wie viel Schaden er wirklich macht.--@de
-- Weil nur der Treffer geändert wird, bleibt der Spielstand unberührt: Mod aus, alles wie vorher.--@de
-- The game asks us on every hit how much damage it really does.--@en
-- Only the hit is changed, so the savegame stays clean: mod off, everything as before.--@en
gear.on('damage', function(hit)
    if hit.damage <= 0 or gear.mp.mode() ~= 'single' then return end        -- nur, wenn du allein spielst--@de
    if hit.damage <= 0 or gear.mp.mode() ~= 'single' then return end        -- only when you play alone--@en
    local attacker = values_of(hit.attacker_type, hit.attacker)
    local victim = values_of(hit.victim_type, hit.victim)
    local damage = hit.damage * attacker.damage / victim.health
    if damage ~= hit.damage then return math.max(1, math.floor(damage + 0.5)) end
end)

gear.on('load', function() print('Gegnerwerte sind aktiv') end)--@de
gear.on('load', function() print('enemy values are active') end)--@en
""";

        public const string Fenster = """
--@teil kopf
-- Wie das Fenster aussieht, steht in fenster.rml. Hier steht, was die Knöpfe tun.--@de
-- What the window looks like is in fenster.rml. What the buttons do is in here.--@en

local window                                    -- das offene Fenster, nil = zu--@de
local window                                    -- the open window, nil = closed--@en

-- Diese Zeile steht unten im Fenster, wenn die Maus auf einem Knopf ist.--@de
-- This line is shown at the bottom while the mouse is over a button.--@en
local HINTS = {
    {{hinweise}}
}

local function toggle()
    if window then window:close() window = nil return end
    if not gear.world.hero() then return end
    if gear.mp.mode() ~= 'single' then
        gear.toast.show(gear.mod.name, 'Das geht nur, wenn du allein spielst.')--@de
        gear.toast.show(gear.mod.name, 'This works in single player only.')--@en
        return
    end
    local problem
    window, problem = gear.ui.rml.load('fenster.rml')
    if not window then
        print('fenster.rml konnte nicht geladen werden: ' .. tostring(problem))--@de
        print('fenster.rml could not be loaded: ' .. tostring(problem))--@en
        return
    end
    window:on('#close', 'click', toggle)
    window:on('button', 'mouseover', function(event) window:text('#hint', HINTS[event.current] or ' ') end)
    window:on('button', 'mouseout', function() window:text('#hint', ' ') end)

    {{knoepfe}}
end

--@teil menue

gear.on('draw', function(state)
    if window and state.mode == 'game' then window:draw() end
end)
gear.on('session.stop', function() if window then toggle() end end)
""";

        public const string FensterRml = """
<rml>
<head>
    <title>{{titel_html}}</title>
    <!-- Farben und Größen: hier kannst du nichts kaputt machen. Fehlt der Mod sacred-theme, sieht es schlichter aus. --@de
    <!-- Colours and sizes: nothing can break here. Without the mod sacred-theme it looks plainer. --@en
    -->
    <style>
        body    { width: 100%; }
        #window { position: absolute; left: 312px; top: 190px; width: 400px; }
        #text   { padding: 6px 12px 6px 4px; margin-bottom: 8px; line-height: 20px; }
        /* Ein langer Text rollt mit dem Mausrad, damit das Fenster nicht über die Leiste unten reicht. */--@de
        /* A long text scrolls with the mouse wheel, so that the window does not reach over the bar below. */--@en
        #text   { max-height: {{text_hoch}}px; overflow-x: hidden; overflow-y: auto; }
        #text scrollbarvertical { width: 10px; }
        #text scrollbarvertical slidertrack { width: 10px; background-color: #0c0c14; decorator: none; }
        #text scrollbarvertical sliderbar { width: 10px; min-height: 24px; background-color: #8c7440; decorator: none; }
        #text scrollbarvertical sliderarrowdec, #text scrollbarvertical sliderarrowinc { width: 0px; height: 0px; decorator: none; }
        #window .choice { display: block; width: 300px; margin: 0px auto 8px auto; text-align: center; }
        #window .body { background-color: #08080ab0; }
        #hint   { height: 20px; text-align: center; margin-top: 4px; color: #d8cdb0; }
    </style>
</head>
<body>
    <div id="window" class="window" data-panel="window" data-title="{{titel_html}}">
        <div class="titlebar">
            <button id="close" class="ibtn close act" data-no-padkey="" style="float: right; margin: 0px;"><span class="icon icon-close"></span></button>
            {{titel_html}}
        </div>
        <div class="body">
            <div id="text" data-nav-scroll="">{{text_html}}</div>
            {{knoepfe_html}}
            <div id="hint"> </div>
        </div>
    </div>
</body>
</rml>
""";

        public const string Reisepunkt = """
--@teil kopf

--@teil aendern
local TITLE  = {{titel}}
local PRICE  = {{preis}}                       -- Gold je Reise, 0 = kostenlos--@de
local PRICE  = {{preis}}                       -- gold per journey, 0 = free--@en
local PLACES = {
    {{orte}}
}
--@teil arbeit

require 'schnellladen'    -- damit der Mod auch nach F8 (Schnellladen) zum richtigen Spielstand gehört--@de
require 'schnellladen'    -- so the mod still belongs to the right savegame after F8 (quick load)--@en

local kit = gear.kit
local window                                  -- das offene Fenster, nil = zu--@de
local window                                  -- the open window, nil = closed--@en
local note = gear.store.game('reise.json', {})     -- merkt sich je Spielstand den Weg zurück--@de
local note = gear.store.game('reise.json', {})     -- remembers the way back, per savegame--@en

local toggle                                  -- kommt weiter unten; travel() braucht den Namen schon hier--@de
local toggle                                  -- follows further down; travel() needs the name here--@en

local function travel(target)
    local hero = gear.world.hero()
    if gear.mp.mode() ~= 'single' then
        gear.toast.show(TITLE, 'Das geht nur, wenn du allein spielst.')--@de
        gear.toast.show(TITLE, 'This works in single player only.')--@en
        return
    end
--@wenn kampf
    if hero:in_combat() then
        gear.toast.show(TITLE, 'Erst die Gegner loswerden, dann reisen.')--@de
        gear.toast.show(TITLE, 'Get rid of the enemies first.')--@en
        return
    end
--@ende
    if hero:gold() < PRICE then
        gear.toast.show(TITLE, 'Dir fehlt Gold. Die Reise kostet ' .. PRICE .. '.')--@de
        gear.toast.show(TITLE, 'Not enough gold. The journey costs ' .. PRICE .. '.')--@en
        return
    end
    local x, y, layer = hero:position()
    local ok, problem = hero:teleport(target.x, target.y, target.layer)
    if not ok then
        print('Reise ging nicht: ' .. tostring(problem))--@de
        print('journey failed: ' .. tostring(problem))--@en
        return
    end
    if PRICE > 0 then hero:add_gold(-PRICE) end
    note.data.back = {name = 'Zurück', x = x, y = y, layer = layer}--@de
    note.data.back = {name = 'Back', x = x, y = y, layer = layer}--@en
    note:changed()
    toggle()
    print('Reise nach ' .. target.name)--@de
    print('journey to ' .. target.name)--@en
end

toggle = function()
    if window then window:close() window = nil return end
    if not gear.world.hero() then return end
    local targets, buttons = {}, {}
    for _, place in ipairs(PLACES) do targets[#targets + 1] = place end
    if note.data.back then targets[#targets + 1] = note.data.back end
    for i, target in ipairs(targets) do
        buttons[i] = kit.button('go' .. i, target.name, {class = 'choice'})
    end
    local hint = PRICE > 0 and ('Jede Reise kostet ' .. PRICE .. ' Gold.') or 'Such dir ein Ziel aus.'--@de
    local hint = PRICE > 0 and ('Every journey costs ' .. PRICE .. ' gold.') or 'Pick a destination.'--@en
    local top = math.max(80, 160 - math.max(0, #targets - 6) * 22)      -- viele Ziele: weiter oben anfangen, damit unten nichts verdeckt wird--@de
    local top = math.max(80, 160 - math.max(0, #targets - 6) * 22)      -- many destinations: start higher so that nothing is covered below--@en
    window = gear.ui.rml.load_string(kit.page(
        kit.window{id = 'window', title = TITLE, close = 'close', x = 332, y = top, width = 360,
            body = table.concat(buttons) .. '<div id="hint">' .. kit.esc(hint) .. '</div>'},
        {head = '<style>#window .choice { display: block; width: 280px; margin: 0px auto 8px auto; text-align: center; } #window .body { background-color: #08080ab0; } #hint { text-align: center; margin-top: 8px; color: #d8cdb0; }</style>'}))
    if not window then return end
    window:on('#close', 'click', function() toggle() end)
    for i, target in ipairs(targets) do
        window:on('#go' .. i, 'click', function() travel(target) end)
        window:on('#go' .. i, 'mouseover', function()
            window:text('#hint', target == note.data.back and 'Dorthin, wo du vor der letzten Reise warst.' or 'Reise nach ' .. target.name .. '.')--@de
            window:text('#hint', target == note.data.back and 'To where you were before the last journey.' or 'Travel to ' .. target.name .. '.')--@en
        end)
        window:on('#go' .. i, 'mouseout', function() window:text('#hint', hint) end)
    end
end

--@teil menue

gear.on('draw', function(state)
    if window and state.mode == 'game' then window:draw() end
end)
gear.on('session.stop', function() if window then toggle() end end)
""";

        public const string Leer = """
--@teil kopf

-- Diese Datei läuft einmal, wenn das Spiel den Mod lädt. Alles, was print() schreibt, steht im Log.--@de
-- This file runs once when the game loads the mod. Whatever print() writes ends up in the log.--@en
print('Hallo, ich bin ' .. gear.mod.name)--@de
print('Hello, I am ' .. gear.mod.name)--@en

-- Ein Druck auf die Taste zeigt eine Meldung. Welche Taste es ist, steht in mod.lua unter keys.--@de
-- Pressing the key shows a message. Which key it is stands in mod.lua under keys.--@en
gear.keys.on('open', function()
    local hero = gear.world.hero()
    if not hero then return end                  -- im Hauptmenü gibt es noch keinen Helden--@de
    if not hero then return end                  -- there is no hero in the main menu--@en
    local x, y, layer = hero:position()
    gear.toast.show({{meldung}}, 'Du stehst bei ' .. x .. ', ' .. y .. ' auf Ebene ' .. layer .. '.')--@de
    gear.toast.show({{meldung}}, 'You stand at ' .. x .. ', ' .. y .. ' on layer ' .. layer .. '.')--@en
end)
""";
    }
}
