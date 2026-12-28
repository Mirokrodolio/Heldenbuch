namespace Ancaria.Kern.Baukasten
{
    static class QuestLua
    {
        public const string Haupt = """
--@teil kopf
-- Hier steht nur die Geschichte. Wie sie abläuft, regelt ablauf.lua.--@de
-- This file only tells the story. ablauf.lua makes it run.--@en

local QUEST = {
    number = {{nummer}},                 -- unter dieser Nummer steht die Quest im Questbuch--@de
    number = {{nummer}},                 -- the number of the quest in the quest book--@en
    language = {{sprache}},              -- 'auto': wie das Spiel--@de
    language = {{sprache}},              -- 'auto': same as the game--@en
    title = {{titel}},
--@wenn ding
    reward = {gold = {{gold}}, experience = {{erfahrung}}, item = {{ding}}},    -- {{ding_name}}
--@sonst
    reward = {gold = {{gold}}, experience = {{erfahrung}}},
--@ende

    people = {
        {{leute}}
    },

    steps = {
        {{schritte}}
    },
}

require('ablauf')(QUEST)
""";

        public const string Ablauf = """
-- Lässt die Quest aus main.lua ablaufen. Für deine Geschichte musst du hier nichts ändern.--@de
-- Runs the quest of main.lua. To change your story you need not touch this file.--@en
-- Gebaut mit dem Mod-Baukasten der Ancaria-Werkstatt. Der Code gehört dir: ändern, lernen, weitergeben.--@de
-- Built with the mod builder of the Ancaria-Werkstatt. The code is yours: change it, learn from it, share it.--@en

local W, S = gear.world, gear.script
local TILE = W.TILE                -- ein Schritt in der Welt--@de
local TILE = W.TILE                -- one pace in the world--@en
local NEAR = 45 * TILE             -- so nah muss der Held sein, damit Gegner und Gegenstände erscheinen--@de
local NEAR = 45 * TILE             -- how close the hero has to be for enemies and items to appear--@en

local WORDS = {
    de = {bye = 'Leb wohl', on = 'Weiter', idle = 'Schönen Tag noch.', done = 'Geschafft!', lost = 'Quest beendet', gold = 'Gold', exp = 'Erfahrung', here = 'gleich hier', paces = 'Schritte',
        where = {'Osten', 'Südosten', 'Süden', 'Südwesten', 'Westen', 'Nordwesten', 'Norden', 'Nordosten'}, test = 'Probe, Schritt %d von %d', back = 'Zurück', forth = 'Weiter', goal = 'Zum Ziel'},
    en = {bye = 'Farewell', on = 'Go on', idle = 'Have a nice day.', done = 'Done!', lost = 'Quest ended', gold = 'gold', exp = 'experience', here = 'right here', paces = 'paces',
        where = {'east', 'south-east', 'south', 'south-west', 'west', 'north-west', 'north', 'north-east'}, test = 'Test, step %d of %d', back = 'Back', forth = 'Next', goal = 'To the goal'},
}

require 'schnellladen'             -- damit die Quest auch nach F8 (Schnellladen) weiß, wo der Held steht--@de
require 'schnellladen'             -- so the quest also knows where the hero is after F8 (quick load)--@en

return function(QUEST)

local LANG = QUEST.language == 'en' and 'en' or 'de'
local function say(text)                       -- Texte gibt es einfach oder als {de = ..., en = ...}--@de
local function say(text)                       -- a text is plain or {de = ..., en = ...}--@en
    if type(text) == 'table' then return text[LANG] or text.de or text.en end
    return text
end
local function word(name) return WORDS[LANG][name] end

-- Der Stand der Quest gehört zum Spielstand. state: 'new', 'run', 'won' oder 'lost'.--@de
-- The state of the quest belongs to the savegame. state: 'new', 'run', 'won' or 'lost'.--@en
local note = gear.store.game('quest.json', {state = 'new', count = 0}, {every = 2})
-- Dazu, wo und wie jede Person hingestellt wurde. Änderst du es in main.lua, kommt sie dort neu hin.--@de
-- Also where and how each person was placed. Change it in main.lua and she is put there anew.--@en
local spots = gear.store.game('leute.json', {}, {every = 2})
--@teil frisch
local ready = false
local missing = 0                              -- wie lange fehlt schon etwas, das da sein müsste?--@de
local missing = 0                              -- for how long has something been missing that should be there?--@en

-- Beim Aus- und Einschalten mit F11 fiele der Stand sonst auf den letzten Spielstand zurück. Also kurz aufheben.--@de
-- When the mod is switched off and on with F11, the state would fall back to the last savegame. So keep it for a moment.--@en
local function this_game() return math.floor((os.time() - gear.time()) / 5 + 0.5) end      -- wann das Spiel gestartet ist--@de
local function this_game() return math.floor((os.time() - gear.time()) / 5 + 0.5) end      -- when the game was started--@en
gear.on('unload', function()
    local hero = W.hero()
    if ready and hero then gear.save('pause.json', gear.json.encode{game = this_game(), scope = gear.savegame.scope(), hero = hero:name(), experience = hero:experience(), data = note.data}) end
end)
local function resume()
    local kept = gear.json.decode(gear.read('pause.json') or '{}')
    if type(kept) ~= 'table' or not kept.data then return false end
    gear.save('pause.json', '{}')
    local hero = W.hero()
    if math.abs(kept.game - this_game()) > 1 or kept.scope ~= gear.savegame.scope() or kept.hero ~= hero:name() or hero:experience() < kept.experience then return false end
    note.data = kept.data
    note:changed()
    return true
end

---------------------------------------------------------------------------------------------------------------
-- Schritte und Personen finden--@de
-- Finding steps and people--@en
---------------------------------------------------------------------------------------------------------------
local function index_of(key)
    for i, step in ipairs(QUEST.steps) do if step.key == key then return i end end
end
local function current()
    if note.data.state == 'won' or note.data.state == 'lost' then return nil end
    return QUEST.steps[index_of(note.data.step) or 1]
end
local function person_of(key)
    for i, person in ipairs(QUEST.people) do if person.key == key then return person, i end end
end
local function kind_of(key) return gear.mod.id .. '.' .. key end
local function standing(key) return gear.npc.list(kind_of(key))[1] end

-- Wohin soll der Held gerade? nil: überall in der Welt.--@de
-- Where should the hero go now? nil: anywhere in the world.--@en
local function goal_of(step)
    if step.place and not (step.kind == 'bring' and note.data.had) then return step.place end
    local person = person_of(step.who)
    return person and person.place
end
local function hero_near(place, range)
    local hero = W.hero()
    local _, _, layer = hero:position()
    return layer == place.layer and (hero:distance(place.x, place.y) or 1e9) < range
end

---------------------------------------------------------------------------------------------------------------
-- Das Questbuch, der Pfeil am Kompass und der Punkt auf der Karte sind Skripte des Spiels (Ordner bin). Sie gibt es--@de
-- nur, wenn der Mod beim Start des Spiels schon an war. Ohne sie läuft die Quest trotzdem, mit der Zeile am Rand.--@de
-- The quest book, the compass arrow and the mark on the map are scripts of the game (folder bin). They only exist if--@en
-- the mod was on when the game started. Without them the quest still runs, with the line at the edge.--@en
---------------------------------------------------------------------------------------------------------------
local function script(name) return S.call('bk' .. QUEST.number .. '_' .. name) ~= nil end
local function book(name, open)
    gear.after(0.1, function()
        local entry = S.quest_state(QUEST.number)
        if not entry then return end
        if not entry.started and open then
            if not entry.set_up then script('an') end
            if S.start_quest(QUEST.number, true) then script('titel_' .. LANG) end
        end
        entry = S.quest_state(QUEST.number)
        if entry.started and entry.bits % 4 < 2 then script(name) end      -- 2 = die Quest ist im Buch schon abgehakt--@de
        if entry.started and entry.bits % 4 < 2 then script(name) end      -- 2 = already ticked off in the book--@en
    end)
end

---------------------------------------------------------------------------------------------------------------
-- Von Schritt zu Schritt--@de
-- From step to step--@en
---------------------------------------------------------------------------------------------------------------
--@teil gib

local function reward()
    local gift, lines = QUEST.reward or {}, {}
    if (gift.gold or 0) > 0 then W.hero():add_gold(gift.gold) lines[#lines + 1] = gift.gold .. ' ' .. word('gold') end
    if (gift.experience or 0) > 0 then W.hero():add_experience(gift.experience) lines[#lines + 1] = gift.experience .. ' ' .. word('exp') end
    if gift.item then give(gift.item) lines[#lines + 1] = gear.data.object_types:label(gift.item) end
    return table.concat(lines, ', ')
end
local function finish(won)
    note.data.state = won and 'won' or 'lost'
    note:changed()
    book((won and 'sieg_' or 'ende_') .. LANG, true)
    gear.after(0.3, function() gear.toast.show(say(QUEST.title), won and word('done') or word('lost'), won and reward() or '') end)
    print(won and 'Quest geschafft' or 'Quest ohne Belohnung beendet')--@de
    print(won and 'quest won' or 'quest ended without a reward')--@en
end
local function enter(step)
    local first = step == QUEST.steps[1] and step.kind == 'talk'       -- erst zuhören, dann steht sie im Questbuch--@de
    local first = step == QUEST.steps[1] and step.kind == 'talk'       -- listen first, then it is in the quest book--@en
    note.data = {state = first and 'new' or 'run', step = step.key, count = 0}
    note:changed()
    missing = 0
    if not first then
        book(step.key .. '_' .. LANG, true)
        gear.toast.show(say(QUEST.title), say(step.short or step.task))
    end
    print('Schritt ' .. index_of(step.key) .. ' von ' .. #QUEST.steps)--@de
    print('step ' .. index_of(step.key) .. ' of ' .. #QUEST.steps)--@en
end
-- go: 'win', 'lose', die Kennung eines Schritts oder nil für den nächsten--@de
-- go: 'win', 'lose', the key of a step, or nil for the next one--@en
local function advance(step, go)
    if go == 'win' or go == 'lose' then return finish(go == 'win') end
    local following = QUEST.steps[go and index_of(go) or index_of(step.key) + 1]
    if following then enter(following) else finish(true) end
end

---------------------------------------------------------------------------------------------------------------
-- Gegenstände im Rucksack--@de
-- Items in the backpack--@en
---------------------------------------------------------------------------------------------------------------
local function carried(item_type, box)
    local found, container = {}, gear.inv.container(box or 'backpack')
    for _, item in ipairs(container and container:items() or {}) do if item.type == item_type then found[#found + 1] = item.id end end
    return found
end
local function has_all(step) return #carried(step.item) >= step.amount end
local function hand_over(step)
    local backpack, mine = gear.inv.container('backpack'), carried(step.item)
    for i = 1, step.amount do if backpack:take(mine[i]) then gear.inv.destroy(mine[i]) end end
end

---------------------------------------------------------------------------------------------------------------
-- Gespräche--@de
-- Talks--@en
---------------------------------------------------------------------------------------------------------------
local reply                                    -- was die Person auf die letzte Antwort sagt--@de
local reply                                    -- what the person says to the last answer--@en

local function duty(key)                       -- der Schritt, für den diese Person gerade gebraucht wird--@de
local function duty(key)                       -- the step this person is needed for right now--@en
    local step = current()
    if step and step.who == key then return step end
end
local function speak(person)
    local step = duty(person.key)
    if step then return say(step.text) end
    local over = note.data.state == 'won' or note.data.state == 'lost'
    return say(over and person.after or person.idle or word('idle'))
end
local function follow_up(person, e, text)
    if text then reply = say(text) e.go('reply') elseif duty(person.key) then e.go('talk') else e.close() end
end
local function choose(person, number, e)
    local step = duty(person.key)
    local answer = step.answers[number]
    if answer.gold then W.hero():add_gold(answer.gold) end
    if answer.go ~= 'stay' then advance(step, answer.go) end
    if answer.go == 'stay' and not answer.reply then return e.close() end
    follow_up(person, e, answer.reply)
end
local function define(person)
    local function answer(number)
        local step = duty(person.key)
        return step and step.kind == 'talk' and step.answers[number]
    end
    local options = {}
    for number = 1, 3 do
        options[number] = {
            label = function() return say(answer(number).text) end,
            when = function() return answer(number) and true or false end,
            on = function(e) choose(person, number, e) end,
        }
    end
    options[4] = {                             -- den gesuchten Gegenstand geben--@de
    options[4] = {                             -- hand over the wanted item--@en
        label = function() return say(duty(person.key).button) end,
        when = function() local step = duty(person.key) return step ~= nil and step.kind == 'bring' and has_all(step) end,
        on = function(e)
            local step = duty(person.key)
            hand_over(step)
            advance(step, step.go)
            follow_up(person, e, step.thanks)
        end,
    }
    options[5] = {label = function() return word('bye') end, close = true, when = function() return not answer(1) end}
    gear.npc.define(kind_of(person.key), {type = person.look, name = say(person.name), dialog = {start = 'talk', pages = {
        talk = {text = function() return speak(person) end, options = options},
        reply = {text = function() return reply or '' end, options = {{label = function() return word('on') end, on = function(e) follow_up(person, e) end}}},
    }}})
end

---------------------------------------------------------------------------------------------------------------
-- Gegner--@de
-- Enemies--@en
---------------------------------------------------------------------------------------------------------------
local function define_all()
    for _, person in ipairs(QUEST.people) do define(person) end
    for _, step in ipairs(QUEST.steps) do
        if step.kind == 'kill' or step.kind == 'boss' then gear.npc.define(kind_of(step.key), {type = step.creature, name = say(step.name)}) end
        if step.guards then gear.npc.define(kind_of(step.key .. '.guard'), {type = step.guards.creature}) end
    end
end
define_all()

local function make_boss(step, creature, loaded)
    creature:set_flags('behavior', W.FLAGS.behavior.BOSS)              -- der rote Ring unter den Füßen--@de
    creature:set_flags('behavior', W.FLAGS.behavior.BOSS)              -- the red ring under his feet--@en
    if step.size ~= 1 then creature:set_pet{scale = step.size} end
    -- Leben und Schaden mal X vergisst das Spiel beim Speichern, also nach dem Laden noch einmal sagen--@de
    -- the game forgets health and damage times X when it saves, so say it again after loading--@en
    if loaded then creature:set_modifiers{health = step.health, damage = step.damage, base_hp = note.data.base_hp} end
end
local function call_enemy(step, place)
    local x, y = place.x, place.y
    if step.kind == 'kill' then x, y = W.around(x, y, 40, 60 + 25 * step.amount) end
    local level = step.level > 0 and step.level or math.max(1, W.hero():level() + (step.kind == 'boss' and 2 or 0))
    local enemy, problem = gear.npc.spawn(kind_of(step.key), x, y, {layer = place.layer})
    if not enemy then
        print('Gegner konnte nicht erscheinen: ' .. tostring(problem))--@de
        print('an enemy could not appear: ' .. tostring(problem))--@en
        return
    end
    gear.npc.hostile(enemy, {level = level, health = step.health, damage = step.damage, aggro = 900})
    if step.kind == 'boss' then
        note.data.base_hp = math.max(1, math.floor(enemy:max_hp() / step.health + 0.5))
        make_boss(step, enemy)
    end
    return enemy.id
end
local function call_enemies(step, place)
    note.data.enemies = {}
    for i = 1, step.amount or 1 do note.data.enemies[i] = call_enemy(step, place) or false end
    for _ = 1, step.guards and step.guards.amount or 0 do
        local x, y = W.around(place.x, place.y, 90, 170)
        local guard = gear.npc.spawn(kind_of(step.key .. '.guard'), x, y, {layer = place.layer})
        if guard then gear.npc.hostile(guard, {level = math.max(1, W.hero():level() - 1), aggro = 900}) end
    end
    note:changed()
end
-- Das Spiel meldet jeden, den der Held besiegt. kill.id ist seine Kreatur-Nummer. Manche (Skelette) verschwinden sofort,--@de
-- dann ist diese Meldung das Einzige, was von ihnen bleibt.--@de
-- The game reports every one the hero beats. kill.id is its creature number. Some (skeletons) vanish at once, and then--@en
-- this report is all that is left of them.--@en
local beaten = {}
gear.on('kill.recorded', function(kill)
    local step = current()
    if not ready or not step or note.data.state ~= 'run' then return end
    if step.counts and step.counts[kill.id] then                       -- Gegner überall in der Welt--@de
    if step.counts and step.counts[kill.id] then                       -- enemies anywhere in the world--@en
        note.data.count = note.data.count + 1
        note:changed()
        if note.data.count >= step.amount then gear.after(0.2, function() if current() == step then advance(step, step.go) end end) end
    elseif kill.id == step.creature then beaten[#beaten + 1] = gear.time() end
end)
local function just_beaten()
    while beaten[1] and gear.time() - beaten[1] > 3 do table.remove(beaten, 1) end
    return table.remove(beaten, 1) ~= nil
end

-- Zählt die Toten. Ist ein Gegner spurlos verschwunden, kommt nach acht Sekunden ein neuer.--@de
-- Counts the dead. If an enemy vanished without a trace, a new one comes after eight seconds.--@en
local function watch_enemies(step)
    local place = step.place
    if not note.data.enemies then
        if place and hero_near(place, NEAR) then call_enemies(step, place) end
        return
    end
    local gone
    for i, id in ipairs(note.data.enemies) do
        if id ~= 0 then
            local enemy = id and W.object(id)
            local dead = enemy and enemy:is_dead() or not enemy and just_beaten()
            if dead then
                note.data.enemies[i] = 0
                note.data.count = note.data.count + 1
                if enemy then just_beaten() end
                note:changed()
            elseif not enemy then gone = i
            elseif step.shout and not note.data.shouted and (W.hero():distance(enemy) or 9999) < 13 * TILE then
                note.data.shouted = true
                gear.toast.show(say(step.name), say(step.shout))
            end
        end
    end
    missing = gone and place and hero_near(place, 20 * TILE) and missing + 1 or 0
    if missing >= 16 then missing = 0 note.data.enemies[gone] = call_enemy(step, place) or false note:changed() end
    if note.data.count >= (step.amount or 1) then advance(step, step.go) end
end

---------------------------------------------------------------------------------------------------------------
-- Gegenstand suchen und bringen--@de
-- Finding and bringing an item--@en
---------------------------------------------------------------------------------------------------------------
local function lay_out(step)
    for _ = 1, step.amount do
        local x, y = step.place.x, step.place.y
        if step.amount > 1 then x, y = W.around(x, y, 10, 60 + 10 * step.amount) end
        W.spawn(step.item, x, y, {layer = step.place.layer})
    end
end
local function watch_item(step)
    if not step.place then return end
    if has_all(step) then
        if not note.data.had then note.data.had = true note:changed() book(step.key .. '_hin') end
        missing = 0
        return
    end
    if not hero_near(step.place, NEAR) then missing = 0 return end
    if not note.data.laid then note.data.laid = true note:changed() lay_out(step) return end
    -- Liegt er nicht mehr da und hat ihn der Held auch nicht, kommt er nach acht Sekunden wieder.--@de
    -- If it is no longer there and the hero does not have it either, it comes back after eight seconds.--@en
    local count = #carried(step.item) + #carried(step.item, 'chest')
    for _, worn in ipairs(W.hero():equipment() or {}) do if worn.item and worn.item.type == step.item then count = count + 1 end end
    for _, item in ipairs(W.items_near(step.place.x, step.place.y, 30 * TILE, {layer = step.place.layer})) do if item.type == step.item then count = count + 1 end end
    missing = count < step.amount and missing + 1 or 0
    if missing >= 16 then missing = 0 W.spawn(step.item, step.place.x, step.place.y, {layer = step.place.layer}) end
end

---------------------------------------------------------------------------------------------------------------
-- Personen in die Welt stellen, zweimal je Sekunde nach dem Rechten sehen--@de
-- Putting the people into the world, and looking after things twice a second--@en
---------------------------------------------------------------------------------------------------------------
-- Nimmt Figuren weg, egal wo in der Welt sie stehen: Reste, von denen der Mod nichts mehr weiß, weil er mit F11 aus--@de
-- und wieder an war. all: auch die bekannten.--@de
-- Takes figures away wherever they stand: leftovers the mod no longer knows about because it was switched off and on--@en
-- with F11. all: the known ones, too.--@en
local function clear_old(key, all)
    local known, kind, corner = {}, kind_of(key), 6340 * TILE
    for _, entry in ipairs(all and {} or gear.npc.list(kind)) do known[entry.creature.id] = true end
    for layer = 0, 64 do
        for _, creature in ipairs(W.creatures_near(corner, corner, 999999, {layer = layer, limit = 4096})) do
            if not known[creature.id] and gear.npc.of(creature) == kind then
                -- Erst in eine leere Ecke der Karte, dann weg. Sonst bliebe ihr Bild stehen.--@de
                -- First to an empty corner of the map, then away. Otherwise its picture would stay.--@en
                creature:teleport(corner + math.random(0, 2700), corner + math.random(0, 2700), 0)
                gear.npc.remove(creature)
            end
        end
    end
end
local function place_person(person, again)
    local place, there, before = person.place, standing(person.key), spots.data[person.key]
    local now = table.concat({person.look, place.x, place.y, place.layer}, ' ')
    if before ~= now then
        again = again or before ~= nil         -- ohne Notiz ist der Spielstand älter: Dann bleibt sie, wie sie ist--@de
        again = again or before ~= nil         -- without a note the savegame is older: then nothing changes--@en
        spots.data[person.key] = now
        spots:changed()
    end
    if again or there and there.creature:is_dead() then there = nil end
    if there then                              -- hast du ihren Ort geändert, zieht sie um--@de
    if there then                              -- if you changed the place, the person moves--@en
        local _, _, layer = there.creature:position()
        if layer ~= place.layer or (there.creature:distance(place.x, place.y) or 0) > 12 * TILE then there.creature:teleport(place.x, place.y, place.layer) end
        return
    end
    clear_old(person.key, true)
    local creature, problem = gear.npc.spawn(kind_of(person.key), place.x, place.y, {layer = place.layer})
    if creature then
        print(say(person.name) .. ' steht jetzt bei ' .. place.x .. ', ' .. place.y)--@de
        print(say(person.name) .. ' now stands at ' .. place.x .. ', ' .. place.y)--@en
    else
        print(say(person.name) .. ' konnte nicht erscheinen: ' .. tostring(problem))--@de
        print(say(person.name) .. ' could not appear: ' .. tostring(problem))--@en
    end
end
local function show_icons()                    -- „!?“ über dem Kopf, wenn die Person etwas von dir will--@de
local function show_icons()                    -- the “!?” above the head of whoever wants something--@en
    local icon = W.FLAGS.object.DIALOGUE_ICON
    for _, person in ipairs(QUEST.people) do
        local there = standing(person.key)
        if there then there.creature:set_flags('object', duty(person.key) and icon or 0, duty(person.key) and 0 or icon) end
    end
end

local function find_language()
    if QUEST.language ~= 'auto' then return end
    local types = gear.data.object_types
    local orc = types:find('ORC_WARRIOR.GRN')
    local new = orc and types:display_name(orc) ~= 'Orkkrieger' and 'en' or 'de'
    if new ~= LANG then LANG = new define_all() end
end
-- Nach F11 aus und an kennt das Spiel die Gegner nicht mehr als unsere: Die Übrigen gehen, gleich viele neue kommen.--@de
-- After F11 off and on the game no longer knows the enemies as ours: those left go away, as many new ones come.--@en
local function renew_enemies(step)
    if step.guards then clear_old(step.key .. '.guard', true) end
    for i, id in ipairs(note.data.enemies) do
        if id ~= 0 then
            local enemy = id and W.object(id)
            if enemy and gear.npc.of(enemy) == kind_of(step.key) then enemy:remove() end
            note.data.enemies[i] = call_enemy(step, step.place) or false
        end
    end
    note:changed()
end
local function start_up()
    find_language()
    local resumed = resume()
    if not note.data.step then note.data.step = QUEST.steps[1].key end
    for _, person in ipairs(QUEST.people) do
        clear_old(person.key)
        place_person(person, fresh)
    end
    fresh = false
    local step = current()
    if not step then return end
    if note.data.state == 'new' and step.kind ~= 'talk' then return enter(step) end
    if not note.data.enemies then return end
    if resumed and step.place then return renew_enemies(step) end
    local there = step.kind == 'boss' and standing(step.key)
    if there then make_boss(step, there.creature, true)
    end
end

gear.on('session.start', function() ready = false end)
gear.on('savegame.changed', function() ready = false end)
gear.on('simulation.tick', function()          -- läuft erst, wenn die Welt wirklich geladen ist--@de
gear.on('simulation.tick', function()          -- runs only once the world is really there--@en
    if ready or not W.hero() or gear.mp.mode() ~= 'single' then return end
    ready = true
    start_up()
end)

local ticks = 0
gear.every(0.5, function()
    local hero = W.hero()
    if not ready or not hero or hero:is_dead() or gear.mp.mode() ~= 'single' then return end
    ticks = ticks + 1
    if ticks % 4 == 0 then show_icons() end
    if ticks % 20 == 0 then for _, person in ipairs(QUEST.people) do if hero_near(person.place, NEAR) then place_person(person) end end end
    local step = current()
    if not step or note.data.state ~= 'run' then return end
    if step.kind == 'kill' or step.kind == 'boss' then watch_enemies(step)
    elseif step.kind == 'bring' then watch_item(step)
    elseif step.kind == 'go' and hero_near(step.place, step.range * TILE) then
        if step.text then gear.toast.show(say(QUEST.title), say(step.text)) end
        advance(step, step.go)
    end
end)

---------------------------------------------------------------------------------------------------------------
-- Die Zeile am linken Rand--@de
-- The line at the left edge--@en
---------------------------------------------------------------------------------------------------------------
local function covered()                       -- Questbuch, Karte oder Gespräch offen: nichts darüber malen--@de
local function covered()                       -- quest book, map or a talk is open: draw nothing on top--@en
    return gear.npc.dialog_state() or gear.ui.window_open('UI_WND_QUESTBOOK') or gear.ui.window_open('UI_WND_MEGAMAP') or gear.ui.window_open('UI_WND_ESCMENU') or gear.ui.window_open('UI_WND_SAVEGAME')
end
gear.toast.options{seconds = 5, when = function(state) return state.mode == 'game' and not covered() end}

local function way_to(place)
    local x, y, layer = W.hero():position()
    if layer ~= place.layer then return nil end
    local right, down = (place.x - x) - (place.y - y), (place.x - x) + (place.y - y)
    local paces = math.floor(W.hero():distance(place.x, place.y) / TILE)
    if paces < 8 then return word('here') end
    local direction = math.floor(math.atan2(down, right) / (math.pi / 4) + 0.5) % 8 + 1
    return paces .. ' ' .. word('paces') .. ', ' .. word('where')[direction]
end
local function draw_line(step)
    local task = say(step.short or step.task)
    if (step.amount or 1) > 1 then
        local count = step.kind == 'bring' and math.min(#carried(step.item), step.amount) or note.data.count
        task = task .. ' (' .. count .. ' / ' .. step.amount .. ')'
    end
    local left, top = gear.ui.screen()
    local lines = {{say(QUEST.title), 0xFFFFE9B0}}
    for _, line in ipairs(gear.ui.text_wrap(task, 300, {font = 'game3'})) do lines[#lines + 1] = {line, 0xFFFFFFFF} end
    local goal = goal_of(step)
    local way = goal and way_to(goal)
    if way then lines[#lines + 1] = {way, 0xFFB8C8A8} end
    local width, height = 0, 0
    for _, line in ipairs(lines) do
        local w, h = gear.ui.text_size(line[1], 'game3')
        width, height = math.max(width, w), math.max(height, h + 3)
    end
    gear.ui.rect(left + 12, top + 118, width + 20, height * #lines + 10, 0xA0000000)
    for i, line in ipairs(lines) do gear.ui.text(line[1], left + 22, top + 123 + (i - 1) * height, {font = 'game3', color = line[2]}) end
end

---------------------------------------------------------------------------------------------------------------
-- „Ab hier ausprobieren“ im Baukasten: Er legt probe.json in den Ordner des Mods. Dann springt die Quest zu diesem--@de
-- Schritt, der Held steht am Ziel, und oben erscheinen Knöpfe für die anderen Schritte. Spieler bekommen das nie zu sehen.--@de
-- “Try from here” in the builder: it puts probe.json into the folder of the mod. The quest then jumps to that step,--@en
-- the hero stands at the goal, and buttons for the other steps appear at the top. Players never see any of this.--@en
---------------------------------------------------------------------------------------------------------------
local testing
local function to_goal()
    local step = current()
    local goal = step and goal_of(step)
    if goal then W.hero():teleport(goal.x + 3 * TILE, goal.y + 3 * TILE, goal.layer) end
end
local function jump(number)
    local step = QUEST.steps[math.max(1, math.min(#QUEST.steps, number))]
    gear.npc.close()
    for _, other in ipairs(QUEST.steps) do
        for _, kind in ipairs{kind_of(other.key), kind_of(other.key .. '.guard')} do for _, entry in ipairs(gear.npc.list(kind)) do gear.npc.remove(entry.creature) end end
    end
    enter(step)
    if step.kind == 'bring' and not step.place then for _ = 1, step.amount do give(step.item) end end
    to_goal()
    if step.counts then                        -- „überall in der Welt“: zum Testen stehen welche in der Nähe--@de
    if step.counts then                        -- “anywhere in the world”: for the test some stand close by--@en
        local x, y, layer = W.hero():position()
        for _ = 1, step.amount do call_enemy(step, {x = x + 6 * TILE, y = y, layer = layer}) end
    end
end
gear.every(1, function()
    local text = ready and W.hero() and gear.read('probe.json')
    local order = text and gear.json.decode(text)
    testing = type(order) == 'table' and order.done and math.abs(order.done - this_game()) <= 1
    if type(order) ~= 'table' or order.done or math.abs(os.time() - (order.time or 0)) > 1800 then return end
    order.done = this_game()                   -- nur einmal, nicht bei jedem Start des Spiels--@de
    order.done = this_game()                   -- only once, not on every start of the game--@en
    gear.save('probe.json', gear.json.encode(order))
    if index_of(order.step) then
        print('Probe ab Schritt ' .. index_of(order.step))--@de
        print('test from step ' .. index_of(order.step))--@en
        jump(index_of(order.step))
    end
end)
local function draw_test()
    local left, top = gear.ui.screen()
    local step = current()
    local number = step and index_of(step.key) or #QUEST.steps + 1
    local x, y = left + 12, top + 40
    gear.ui.rect(x, y, 290, 66, 0xC0000000)
    gear.ui.text(step and word('test'):format(number, #QUEST.steps) or note.data.state == 'won' and word('done') or word('lost'), x + 10, y + 7, {font = 'game3', color = 0xFFFFE9B0})
    if number > 1 and gear.ui.button('back', x + 8, y + 34, 80, 26, word('back')) then gear.after(0, function() jump(number - 1) end) end
    if number < #QUEST.steps and gear.ui.button('forth', x + 94, y + 34, 80, 26, word('forth')) then gear.after(0, function() jump(number + 1) end) end
    if step and goal_of(step) and gear.ui.button('goal', x + 180, y + 34, 100, 26, word('goal')) then gear.after(0, to_goal) end
end

gear.on('draw', function(state)
    if state.mode ~= 'game' or not ready or not W.hero() or covered() then return end
    if testing then draw_test() end
    if note.data.state == 'run' and current() and gear.settings.get('line') ~= false then draw_line(current()) end
end)

end
""";
    }
}
