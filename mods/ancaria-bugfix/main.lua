local X = require('texte')

local ORDNER = {'SERAPHIM', 'GLADIATOR', 'MAGICIAN', 'DARKELVE', 'ELVE', 'VAMPIRELADY', 'VAMPIRELADY', 'ZWERG', 'DAEMONIN'}
local NETZ = {'bin\\NetScript\\', 'bin\\NetScriptCamp\\', 'bin\\Addon\\NetScript\\', 'bin\\Addon\\NetScriptCamp\\'}

local SATZ = {}
for _, s in ipairs((gear.store.load('satz.json', {})).ordner or {}) do SATZ[s] = true end

local function stand()
    if not gear.files.overlay() then return 'neustart' end
    local held = gear.world.hero()
    if not held then return 'warten' end
    local o = ORDNER[held:type() or 0]
    local orte = gear.mp.active() and NETZ or (o and {'bin\\TYPE_NPC_' .. o .. '\\', 'bin\\Addon\\TYPE_NPC_' .. o .. '\\'}) or NETZ
    local offen, vermischt, fremd = 0, false, nil
    for _, s in ipairs(orte) do
        local n = gear.files.served(s .. 'FunkCode.bin')
        if SATZ[s:lower():sub(1, -2)] then
            if gear.files.resolve(s .. 'FunkCode.bin'):lower():find('sacredgear-native', 1, true) then offen = offen + 1 end
        elseif n > 0 then
            local mod = gear.files.resolve(s .. 'FunkCode.bin'):lower():match('\\mods\\([^\\]+)\\')
            if mod == 'ancaria-bugfix' then offen = offen + n else fremd = mod or 'SacredGear' end
        end
        local v = s .. 'Vectoren.bin'
        if not SATZ[s:lower():sub(1, -2)] and gear.files.resolve(v):lower() ~= v:lower() then vermischt = true end
    end
    if fremd then return 'fremd', fremd end
    if offen == 0 then return 'unpassend' end
    return vermischt and 'vermischt' or 'aktiv'
end

local function sicher(t) return (t:gsub('&', '&amp;'):gsub('<', '&lt;'):gsub('>', '&gt;')) end
local function seite()
    local L, z = X.L(), {}
    local s, mod = stand()
    z[1] = ('<div class="stand %s">%s</div>'):format((s == 'aktiv' or s == 'warten') and 'gut' or 'warnung', sicher(L[s]:format(mod or '')))
    if gear.mp.active() then z[#z + 1] = '<div class="stand warnung">' .. sicher(L.mehrspieler) .. '</div>' end
    for _, teil in ipairs{{'teil_quests', 'liste'}, {'teil_rest', 'rest'}, {'teil_hilfe', 'hilfe'}} do
        z[#z + 1] = '<div class="teil">' .. sicher(L[teil[1]]) .. '</div>'
        for _, p in ipairs(L[teil[2]]) do
            z[#z + 1] = ('<div class="punkt"><span class="name">%s</span><br/><span class="satz">%s</span></div>'):format(sicher(p[1]), sicher(p[2]))
        end
    end
    return table.concat(z)
end
local gezeigt
gear.mods.page_rml('ui/liste.rml', {update = function(doc)
    local neu = seite()
    if neu ~= gezeigt then gezeigt = neu; doc:html('#page', neu) end
end})

local function eintrag()
    gear.emit('ancaria.eintrag', {id = 'bugfix', reihenfolge = 80, ereignis = 'ancaria.bugfix.oeffnen',
        de = {titel = X.alle.de.titel, text = X.alle.de.menue}, en = {titel = X.alle.en.titel, text = X.alle.en.menue}})
end
gear.on('load', eintrag)
gear.on('ancaria.suche', eintrag)
gear.on('ancaria.bugfix.oeffnen', function() gear.emit('mods.open', {mod = 'ancaria-bugfix', tab = 'page'}) end)

local function melde(was)
    local L = X.L()
    gear.toast.show(L[was .. '_titel'], L[was .. '_text'])
    print(X.alle.de[was .. '_titel'])
end
local function hat(name, n)
    local v = gear.script.var(name)
    return v ~= nil and bit.band(v, bit.lshift(1, n)) ~= 0
end
local FLASCHE = {x = 2775, y = 4295, typ = 6103}
local BARON = 17215
local wartet, voll

local function flasche(held)
    if not hat('52', 5) or hat('52', 4) then wartet = nil return end
    local T, x, y, ebene = gear.world.TILE, held:position()
    local fx, fy = FLASCHE.x * T, FLASCHE.y * T
    if ebene ~= 0 or (x - fx) ^ 2 + (y - fy) ^ 2 > (12 * T) ^ 2 then wartet = nil return end
    for _, i in ipairs(gear.world.items_near(fx, fy, 40 * T, {layer = 0, limit = 256})) do
        if i.type == FLASCHE.typ then wartet = nil return end
    end
    wartet = wartet or os.time()
    if os.time() - wartet < 20 then return end
    wartet = nil
    if gear.script.call('NimmtWasserflasche52') then melde('flasche') end
end

local function baron(held)
    if not hat('1702', 1) or hat('1702', 2) then return end
    local x, y, ebene = held:position()
    for _, c in ipairs(gear.world.creatures_near(x, y, 30 * gear.world.TILE, {layer = ebene, limit = 128})) do
        if c:name_text() == BARON and not c:is_dead() and held:is_enemy(c) == false then
            if c:set_allegiance{faction = 5, aggressive = true} and held:is_enemy(c) then melde('baron') end
        end
    end
end

local function arena()
    if gear.script.var('2002') == bit.lshift(1, 30) and (gear.script.var('2002a') or 0) == 0 then
        if gear.script.set_var('2002', 1) then melde('arena') end
    end
end

local function rucksack()
    local r = gear.inv.container('backpack')
    if not r then return end
    local platz = r:free_spot(2, 3) ~= nil
    if platz then voll = false elseif not voll then voll = true; melde('voll') end
end

local uhr = 0
gear.on('simulation.tick', function(dt)
    uhr = uhr + dt
    if uhr < 2 then return end
    uhr = 0
    local held = gear.world.hero()
    if not held or held:is_dead() then return end
    if gear.settings.get('rucksack') then rucksack() end
    if gear.settings.get('helfer') and not gear.mp.active() then flasche(held); baron(held); arena() end
end)
gear.on('session.start', function()
    wartet, voll, uhr = nil, false, 0
    gear.task(function()
        gear.wait(3)
        local s, mod = stand()
        print('Quest-Reparaturen: ' .. s .. (mod and ' (' .. mod .. ')' or ''))
        if s ~= 'aktiv' and s ~= 'warten' then
            local L = X.L()
            gear.toast.show(L.titel, L[s]:format(mod or ''))
        end
    end)
end)
