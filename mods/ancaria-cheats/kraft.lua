local W, S = gear.world, gear.settings
local K = {an = {}, GOLD = 2000000000, STUFE = 216}
local held_id, allein = nil, false
local L
function K.sprache(f) L = f end
function K.allein() allein = gear.mp.mode() == 'single' return allein end

local function erfahrung_fuer(stufe)
    local k = stufe - 1
    return math.floor((110 + k + 150 * k * k + 40 * k * k * k + k * k * k * k) / 100) * 100
end

local ERHOLUNG, TEMPO
local function verstaerker()
    ERHOLUNG = gear.buffs.define({id = 'erholung', name = 'Schnelle Erholung', factors = {art_regen_factor = tonumber(S.get('erholung')) or 10}})
    TEMPO = gear.buffs.define({id = 'tempo', name = 'Schneller laufen', speeds = {move_speed = tonumber(S.get('tempo')) or 120}})
end
verstaerker()
local function anlegen(h)
    if not h then return end
    if K.an.erholung and allein then gear.buffs.apply(h, ERHOLUNG.id, {key = 'cheat-regen'}) else gear.buffs.remove(h, 'cheat-regen') end
    if K.an.tempo and allein then gear.buffs.apply(h, TEMPO.id, {key = 'cheat-speed'}) else gear.buffs.remove(h, 'cheat-speed') end
end
local function fehlt(h)
    local da = {}; for _, b in ipairs(gear.buffs.list(h) or {}) do da[b.key] = true end
    return (K.an.erholung and not da['cheat-regen']) or (K.an.tempo and not da['cheat-speed'])
end
gear.on('settings.changed', function(id) if id == 'erholung' or id == 'tempo' then verstaerker() pcall(anlegen, W.hero()) end end)

local function abklingzeit(an)
    local A = gear.data.abilities
    if not an then A:restore() return end
    for _, id in ipairs(A:ids()) do
        local r = A[id]
        if r then pcall(function() r.regen_base = 0 end) pcall(function() r.regen_per_level = 0 end) end
    end
end

function K.schalter()
    return {
        {'gott', L('Unverwundbar', 'God mode'), L('Treffer machen dir keinen Schaden.', 'Hits do no damage to you.')},
        {'schlag', L('Ein Treffer tötet', 'One hit kills'), L('Jeder deiner Treffer macht den höchsten Schaden.', 'Every hit of yours does maximum damage.')},
        {'gold', L('Unendlich Gold', 'Endless gold'), L('Dein Beutel füllt sich immer wieder auf.', 'Your purse keeps filling up.')},
        {'kuehl', L('Keine Wartezeit', 'No cooldown'), L('Kampfkünste und Zauber sofort wieder bereit. Gilt auch für Gegner.', 'Arts and spells are ready at once. Enemies get it too.')},
        {'erholung', L('Schnelle Erholung', 'Fast recovery'), L('Deine Kampfkünste erholen sich viel schneller, die der Gegner nicht.', 'Your arts recover much faster, those of enemies do not.')},
        {'tempo', L('Schneller laufen', 'Run faster'), L('Dein Held rennt.', 'Your hero runs.')},
        {'runen', L('Alle Runen lesen', 'Read all runes'), L('Auch Runen anderer Klassen. Fremde Künste können komisch aussehen.', 'Runes of other classes too. Foreign arts may look odd.')},
    }
end
function K.schalte(id)
    K.an[id] = not K.an[id]
    local h = W.hero()
    if id == 'kuehl' then abklingzeit(K.an[id]) elseif id == 'erholung' or id == 'tempo' then anlegen(h) elseif id == 'gold' and K.an.gold and h then h:set_gold(K.GOLD) end
end

gear.on('damage', function(t)
    if not allein or not held_id then return nil end
    if K.an.gott and t.victim == held_id then return 0 end
    if K.an.schlag and t.attacker == held_id and t.victim ~= held_id then return 65534 end
    return nil
end)
gear.on('rune.usable', function() if K.an.runen and allein then return true end return nil end)
gear.every(1, function()
    K.allein()
    local h = W.hero()
    held_id = h and h.id or nil
    if h and allein and (K.an.erholung or K.an.tempo) and fehlt(h) then pcall(anlegen, h) end
    if h and allein and K.an.gold and (h:gold() or 0) < K.GOLD then pcall(h.set_gold, h, K.GOLD) end
end)
gear.on('session.start', function(h) held_id = h and h.id or nil K.allein() pcall(anlegen, h) end)
gear.on('unload', function()
    pcall(function() gear.data.abilities:restore() end)
    pcall(gear.classes.restore_hero_skills)
    local h = W.hero()
    if h then pcall(gear.buffs.remove, h, 'cheat-regen') pcall(gear.buffs.remove, h, 'cheat-speed') end
end)

function K.heilen(h) local ok, w = h:set_hp(h:max_hp()) if not ok then return nil, w end return L('Leben ist voll.', 'Health is full.') end
function K.gold(h) local ok, w = h:set_gold(K.GOLD) if not ok then return nil, w end return L('Du hast jetzt 2 Milliarden Gold.', 'You now have 2 billion gold.') end
function K.stufe(h, plus)
    local ziel = math.min(K.STUFE, plus and (h:level() or 1) + plus or K.STUFE)
    local fehlt = erfahrung_fuer(ziel) - (h:experience() or 0)
    if fehlt <= 0 then return L('Höher geht es nicht.', 'That is the top.') end
    while fehlt > 0 do
        local teil = math.min(fehlt, 1000000000)
        local ok, w = h:add_experience(teil)
        if not ok then return nil, w end
        fehlt = fehlt - teil
    end
    return L('Stufe %d. Deine Punkte verteilst du im Heldenfenster.', 'Level %d. Spend your points in the hero window.'):format(ziel)
end
function K.gegenstand(h, id, name, anzahl)
    local x, y = h:position()
    local n, warum = 0, nil
    for i = 1, anzahl do local o, w = W.spawn(id, x + i, y + 1) if o then n = n + 1 else warum = w end end
    if n == 0 then return nil, warum end
    return n == 1 and L('%s liegt vor dir.', '%s lies in front of you.'):format(name) or L('%s, %d Stück, liegt vor dir.', '%s, %d of them, lies in front of you.'):format(name, n)
end
function K.lernen(h, id, name, stufe) local ok, w = h:learn(id, stufe) if not ok then return nil, w end return L('%s gelernt, Stufe %d.', 'Learned %s, level %d.'):format(name, stufe) end
function K.steigern(h, id, um) local ok, w = h:raise(id, um) if ok == nil or ok == false then return nil, w end return L('Gesteigert.', 'Raised.') end
function K.kunstname(id)
    local r = gear.data.abilities[id]
    if r then local ok, t = pcall(gear.text.get, r.name_text) if ok and t and t ~= '' then return t end end
    return L('Kunst ', 'Art ') .. tostring(id)
end

function K.fertigkeiten(h)
    local hs = gear.classes.hero_skills(h:type())
    if not hs then return nil end
    local art = {}
    for _, id in ipairs(hs.available or {}) do art[id] = 'lernbar' end
    for _, id in ipairs(hs.start or {}) do art[id] = 'start' end
    local t = {}
    for _, s in ipairs(gear.classes.skills() or {}) do t[#t + 1] = {id = s.id, name = s.name or tostring(s.id), art = art[s.id]} end
    table.sort(t, function(a, b) if (a.art ~= nil) ~= (b.art ~= nil) then return a.art ~= nil end return a.name < b.name end)
    return t
end
function K.fertigkeit_dazu(h, id, name)
    local hs = gear.classes.hero_skills(h:type())
    if not hs then return nil, 'hero_skills' end
    local l = {}
    for _, v in ipairs(hs.available or {}) do l[#l + 1] = v end
    if #l >= 16 then l[16] = id else l[#l + 1] = id end
    local ok, w = gear.classes.set_hero_skills(h:type(), hs.start, l)
    if not ok then return nil, w end
    return L('%s steht beim nächsten Fertigkeitspunkt zur Wahl.', '%s can be chosen at your next skill.'):format(name)
end

K.PORTALE = {
    {180182, 131990, 'Schönblick', 'Bellevue'}, {141811, 164082, 'Porto Vallum', 'Porto Vallum'}, {72099, 120184, 'Eisbachpass', 'Icecreek Pass'}, {128064, 223275, 'Ebene von Urkuk', 'Fields of Urkuk'},
    {74783, 151856, 'Biberingen', 'Timberton'}, {99844, 187641, 'Mascarell', 'Mascarell'}, {187856, 192686, 'Khorad-Nur', 'Khorad-Nur'}, {131775, 107894, 'Burg Hohenmut', 'Braverock Castle'},
    {74890, 80954, 'Klosterfeste der Seraphim', 'Monastery of the Seraphim'}, {168107, 119164, 'Heckenheim', 'Hedgenton'}, {176640, 74997, 'Tal von Zhurag-Nar', 'Valley of Zhurag-Nar'}, {218016, 134620, 'Burg Sternental', 'Mystdale Castle'}, {248230, 133600, 'Shaddar-Nur', 'Shaddar-Nur'},
}
function K.kennt(i) return math.floor((W.portals() or 0) / 2 ^ (i - 1)) % 2 == 1 end
function K.reisen(h, p) local ok, w = h:teleport(p[1], p[2], 0) if not ok then return nil, w or '?' end return true end
function K.portale() local r, w = W.portals(0x1FFF) if r == nil then return nil, w end return L('Du kennst jetzt alle 13 Portale.', 'You now know all 13 portals.') end

return K
