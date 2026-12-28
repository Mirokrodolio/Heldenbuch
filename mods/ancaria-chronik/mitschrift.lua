local W = gear.world
local N = require('namen')
local ORTE, QUESTS, TIEFEN = require('orte'), require('quests'), require('tiefen')
local DATEI = 'chronik.json'
local KACHEL = W.TILE
local MAX_EINTRAEGE, MAX_WEG = 1400, 1500

local M = {orte = ORTE, ortlos = function() end}

local function leer()
    return {fassung = 1, eintraege = {}, siege = {}, gesamt = 0, zeit = 0, tag = 1, weg = {}, orte = {}, regionen = {}, tiefen = {}, quests = {}, besitz = {},
        tode = 0, todesursache = {}, bosse = {}, gold = 0}
end

local datei
local ausgang
local letzte_minute, letzter_punkt, war_tot
local namen_gesehen = {}

local letzter_tod
local letzter_stand
local function tod_eintragen(x, tod)
    for _, e in ipairs(x.eintraege) do if e.a == 'tod' and e.w == tod.kennung then return false end end
    x.tode = (x.tode or 0) + 1
    x.todesursache = x.todesursache or {}
    if tod.wer then x.todesursache[tostring(tod.wer)] = (x.todesursache[tostring(tod.wer)] or 0) + 1 end
    x.eintraege[#x.eintraege + 1] = {a = 'tod', t = math.floor(x.zeit or 0), d = x.tag, m = tod.minute, z = x.gesamt, o = tod.ort, n = tod.wer, s = tod.stufe, w = tod.kennung}
    return true
end
local function tod_sichern(stand, x)
    local gut, fehler = gear.savegame.write_saved(stand, DATEI, gear.json.encode(x))
    if not gut then gear.log('Chronik: der Tod liess sich nicht festhalten: ' .. tostring(fehler)) end
end

local function wieder_da()
    letzte_minute, letzter_punkt, war_tot, letzter_stand = nil, nil, false, nil
    local d, stand = datei and datei.data, gear.savegame.scope()
    if d and letzter_tod and d.beginn == letzter_tod.beginn and d.name == letzter_tod.name and tod_eintragen(d, letzter_tod) then
        datei:changed()
        if stand then tod_sichern(stand, d) end
    end
    M.ortlos()
    namen_gesehen = {}
    M.bereit = false
end

datei = gear.store.game(DATEI, leer(), {every = 120, check = function(d)
    if type(d) ~= 'table' then d = {} end
    for k, v in pairs(leer()) do if type(d[k]) ~= type(v) then d[k] = v end end
    return d
end, on_change = wieder_da})
function M.daten() return datei.data end

local function merke_ausgang() local ok, t = pcall(gear.json.encode, datei.data); ausgang = ok and t or nil end

function M.naechster(x, y)
    local bester, weite
    for _, o in ipairs(ORTE) do
        local dx, dy = o[1] - x, o[2] - y
        local w = dx * dx + dy * dy
        if not weite or w < weite then bester, weite = o, w end
    end
    return bester, weite and math.sqrt(weite)
end

function M.tiefe(kx, ky)
    local function ist(s, z) local t = TIEFEN[z + 1]; return t and t:byte(s + 1) == 35 end
    local s, z = math.floor(kx / 64), math.floor(ky / 64)
    if not ist(s, z) then return nil end
    local offen, gesehen, klein = {{s, z}}, {[z * 100 + s] = true}, z * 100 + s
    while #offen > 0 do
        local f = table.remove(offen)
        for a = -1, 1 do for b = -1, 1 do
            local n = (f[2] + b) * 100 + f[1] + a
            if not gesehen[n] and ist(f[1] + a, f[2] + b) then
                gesehen[n] = true
                offen[#offen + 1] = {f[1] + a, f[2] + b}
                if n < klein then klein = n end
            end
        end end
    end
    return tostring(klein)
end

local feld_jetzt, tiefe_jetzt
local ort_jetzt

function M.ortlos() ort_jetzt = nil end

local function schreibe(art, mehr)
    local d = datei.data
    local e = mehr or {}
    e.a, e.t, e.d, e.m, e.z, e.o = art, math.floor(d.zeit), d.tag, letzte_minute, d.gesamt, e.o or ort_jetzt
    d.eintraege[#d.eintraege + 1] = e
    if #d.eintraege > MAX_EINTRAEGE then
        for i = 2, #d.eintraege do
            local a = d.eintraege[i].a
            if a == 'sieg' or a == 'stufe' or i > MAX_EINTRAEGE / 2 then table.remove(d.eintraege, i); break end
        end
    end
    datei:changed()
    M.neu = true
    return e
end
M.schreibe = schreibe

local arten
local function art(typ)
    if not arten then
        arten = {}
        local T = gear.data.creature_types
        for i = 0, T:count() - 1 do
            local r = T:get(i)
            local id = r and r:u32(0)
            if id and id > 0 then arten[id] = {klasse = (r:u32(4) or 0) % 65536, schaden = r:u16(8) or 0} end
        end
    end
    return arten[typ] or {klasse = 0, schaden = 1}
end

local BOSSE = {}
for _, t in ipairs{52, 53, 55, 74, 77, 88, 94, 100, 101, 102, 103, 136, 144, 182, 183, 185, 237, 247, 250, 251, 252, 256, 336, 348, 354, 356, 363, 365, 367, 700, 701} do BOSSE[t] = true end
local GRUPPEN = {[2] = 'ungeheuer', [3] = 'volk', [4] = 'tiere', [5] = 'untote', [6] = 'tiere', [7] = 'soldaten', [8] = 'orks', [9] = 'daemonen', [10] = 'echsen',
    [11] = 'geister', [12] = 'elfen', [14] = 'gesindel', [15] = 'elfen'}
function M.gruppe(typ) return GRUPPEN[art(typ).klasse] or 'ungeheuer' end
function M.ist_boss(typ) return BOSSE[typ] == true or datei.data.bosse[tostring(typ)] ~= nil end

local EIGENE = {[182] = {'Anducar', 'Anducar'}, [183] = {'Anducar in Dämonengestalt', 'Anducar in demon form'}, [356] = {'Piratenkapitän', 'Pirate Captain'},
    [146] = {'Eiselfen-Anführer', 'Ice Elf leader'}, [367] = {'Neophystis', 'Neophystis'}}
local typnamen = {}
function M.typname(typ)
    local n = typnamen[typ]
    if n then return n end
    n = gear.data.object_types:display_name(typ)
    if n then n = n:gsub('^%s+', ''):gsub('%s+$', '') end
    if (not n or n == '') and EIGENE[typ] then return EIGENE[typ][N.sprache() == 'en' and 2 or 1] end
    if not n or n == '' then return nil end
    typnamen[typ] = n
    return n
end

local boss_opfer = {}
local gesehen, gesehen_zahl = {}, 0
local letzter_angreifer, angriff_zeit = nil, -1e9

gear.on('damage', gear.guard('schaden', function(h)
    if h.victim_type and h.victim_type >= 1 and h.victim_type <= 9 then
        local held = W.hero()
        if held and h.victim == held.id then letzter_angreifer, angriff_zeit = h.attacker_type, gear.time() end
    elseif h.victim and h.victim > 0 and not gesehen[h.victim] then
        gesehen_zahl = gesehen_zahl + 1
        if gesehen_zahl > 400 then gesehen, gesehen_zahl = {}, 0 end
        gesehen[h.victim] = true
        local o = W.object(h.victim)
        local f = o and o:flags('behavior')
        if f and W.has_flag(f, W.FLAGS.behavior.BOSS) then boss_opfer[h.victim_type] = gear.time() end
    end
end))

gear.on('kill.recorded', gear.guard('sieg', function(e)
    local typ = e and e.id
    if not typ or typ < 10 or typ > 0x7E5F then return end
    local d = datei.data
    local k = tostring(typ)
    local erstes = not d.siege[k]
    d.siege[k] = (d.siege[k] or 0) + 1
    d.gesamt = d.gesamt + 1
    datei.dirty = true
    local name = M.typname(typ)
    local boss = BOSSE[typ] or boss_opfer[typ] and gear.time() - boss_opfer[typ] < 120
    if boss then
        d.bosse[k] = (d.bosse[k] or 0) + 1
        if d.bosse[k] <= 3 then schreibe('boss', {n = typ, x = d.bosse[k]}) end
        boss_opfer[typ] = nil
    elseif erstes and name and not namen_gesehen[name] then
        local a = art(typ)
        if a.klasse == 3 and a.schaden < 12 or a.schaden == 0 then
            local was = (a.klasse == 6 or a.klasse == 4) and 'tier' or 'untat'
            if not d[was] then d[was] = true; schreibe(was, {n = typ}) end
        else
            schreibe('sieg', {n = typ})
        end
    end
    if name then namen_gesehen[name] = true end
    for _, n in ipairs{100, 500, 1000, 2500, 5000, 10000, 25000, 50000} do if d.gesamt == n then schreibe('zahl', {n = n}) end end
end))

local function gestorben()
    local d = datei.data
    local wer = gear.time() - angriff_zeit < 20 and letzter_angreifer or nil
    if wer and wer < 10 then wer = nil end
    letzter_tod = {wer = wer, ort = ort_jetzt, minute = letzte_minute, stufe = M.stufe, kennung = os.time(), beginn = d.beginn, name = d.name}
    tod_eintragen(d, letzter_tod)
    datei:changed()
    M.neu = true
    local stand = letzter_stand or gear.savegame.scope()
    if not stand then return end
    local text = gear.savegame.read_saved(stand, DATEI) or ausgang
    local ok, alt = pcall(gear.json.decode, text or '')
    if ok and type(alt) == 'table' and type(alt.eintraege) == 'table' and tod_eintragen(alt, letzter_tod) then tod_sichern(stand, alt) end
end
gear.on('savegame.saving', gear.guard('stand', function(stand) letzter_stand = stand end))

local function besitz_lesen()
    local b = {}
    for _, w in ipairs{'backpack', 'chest'} do
        local c = gear.inv.container(w)
        for _, it in ipairs(c and c:items() or {}) do if it.set or it.quality == 'unique' then b[#b + 1] = it end end
    end
    local held = W.hero()
    for _, e in ipairs(held and held:equipment() or {}) do if e.item.set or e.item.quality == 'unique' then b[#b + 1] = e.item end end
    return b
end

local quest_ids, quest_welt
function M.questtafel() return gear.script.quest_state(13) and not gear.script.quest_state(2) and 'underworld' or 'haupt' end
local function questliste()
    local welt = M.questtafel()
    if quest_welt ~= welt then
        quest_welt, quest_ids = welt, {}
        for id in pairs(QUESTS[welt]) do quest_ids[#quest_ids + 1] = id end
        table.sort(quest_ids)
    end
    return quest_ids
end

function M.questtitel(id, klasse, welt)
    local k = (QUESTS[welt or 'haupt'] or {})[id]
    if type(k) == 'table' then k = k[klasse] or k[1] end
    if not k then return nil end
    local v = k:match('%+VAR%(([%w_]+)%)%+')
    if v then
        local wert = gear.script.var(v)
        if not wert then return nil end
        k = k:gsub('%+VAR%([%w_]+%)%+', tostring(wert))
    end
    return N.text(k)
end

local function quests_lesen(still)
    local d = datei.data
    for _, id in ipairs(questliste()) do
        local s = gear.script.quest_state(id)
        if s then
            local k = tostring(id)
            local jetzt = s.bits % 4 >= 2 and 2 or s.bits % 8 >= 4 and 1 or 0
            local vorher = d.quests[k] or 0
            if jetzt ~= vorher and jetzt > 0 then
                d.quests[k] = jetzt
                datei.dirty = true
                if not still then
                    local titel = M.questtitel(id, M.klasse, quest_welt)
                    if titel then schreibe('quest', {q = titel, i = id, x = jetzt}) end
                end
            end
        end
    end
end

local sek, gemach = 0, 0
local function blick(dt)
    local held = W.hero()
    if not held then return end
    local d = datei.data
    local x, y = held:position()
    if not x then return end
    local stufe = held:level() or 0
    M.name, M.klasse, M.stufe = held:name() or M.name, held:class() or M.klasse, stufe
    if not M.name then return end
    local minute = W.clock()
    if minute then
        if letzte_minute and minute < letzte_minute - 600 then d.tag = d.tag + 1 end
        letzte_minute = minute
    end
    local kx, ky = math.floor(x / KACHEL), math.floor(y / KACHEL)
    local feld = math.floor(kx / 64) + math.floor(ky / 64) * 100
    if feld ~= feld_jetzt then feld_jetzt, tiefe_jetzt = feld, M.tiefe(kx, ky) end
    local o, weite = M.naechster(kx, ky)
    if not tiefe_jetzt then ort_jetzt = o and weite < 260 and o[3] or nil end

    if not M.bereit then
        M.bereit = true
        for typ in pairs(d.siege) do local n = M.typname(tonumber(typ)); if n then namen_gesehen[n] = true end end
        if not d.name then
            d.name, d.klasse, d.anfangsstufe, d.stufe, d.beginn = M.name, M.klasse, stufe, stufe, os.time()
            schreibe('anfang', {s = stufe, o = ort_jetzt or (o and o[3])})
            if o and weite < 58 and not tiefe_jetzt then d.orte[o[3]] = 0 end
            if tiefe_jetzt then d.tiefen[tiefe_jetzt] = 0 end
            local r = gear.data.regions:of_creature(held)
            if r and r.name and r.name ~= '' then d.regionen[r.name] = 0 end
            quests_lesen(true)
            for _, it in ipairs(besitz_lesen()) do d.besitz[tostring(it.type)] = 1 end
            d.gold = held:gold() or 0
        end
        merke_ausgang()
        return
    end

    local tot = held:is_dead()
    if tot then
        if not war_tot then
            war_tot = true
            gestorben()
            if M.bei_tod then M.bei_tod() end
        end
        return
    end
    war_tot = false
    d.zeit = d.zeit + dt
    d.klasse, d.name = M.klasse, M.name

    if stufe > (d.stufe or 0) then schreibe('stufe', {s = stufe, v = d.stufe}); d.stufe = stufe end

    local r = gear.data.regions:of_creature(held)
    local rn = r and r.name
    if rn and rn ~= '' and not d.regionen[rn] then
        d.regionen[rn] = math.floor(d.zeit)
        schreibe('region', {r = rn})
    end

    if not tiefe_jetzt then
        if not letzter_punkt then
            d.weg[#d.weg + 1] = {kx, ky}
            letzter_punkt = {kx, ky}
        else
            local weg = math.max(math.abs(kx - letzter_punkt[1]), math.abs(ky - letzter_punkt[2]))
            if weg > 90 * math.max(1, dt) then
                d.weg[#d.weg + 1] = {kx, ky}
                letzter_punkt = {kx, ky}
            elseif weg >= 12 then
                local s = d.weg[#d.weg]
                s[#s + 1] = kx; s[#s + 1] = ky
                d.schritte = (d.schritte or 0) + weg
                letzter_punkt = {kx, ky}
                datei.dirty = true
                M.verkuerze(d)
            end
        end
        if o and weite < 58 and not d.orte[o[3]] then
            d.orte[o[3]] = math.floor(d.zeit)
            schreibe('ort', {o = o[3]})
        end
    elseif not d.tiefen[tiefe_jetzt] then
        d.tiefen[tiefe_jetzt] = math.floor(d.zeit)
        local n = 0
        for _ in pairs(d.tiefen) do n = n + 1 end
        letzter_punkt = nil
        schreibe('tiefe', {x = n})
    end

    gemach = gemach + dt
    if gemach >= 3 then
        gemach = 0
        for _, it in ipairs(besitz_lesen()) do
            local k = tostring(it.type)
            if not d.besitz[k] then d.besitz[k] = 1; schreibe('fund', {n = it.type, x = it.set and 's' or 'u'}) end
        end
        quests_lesen(false)
        local gold = held:gold() or 0
        for _, g in ipairs{10000, 100000, 1000000, 10000000} do
            if gold >= g and d.gold < g then schreibe('gold', {n = g}) end
        end
        if gold > d.gold then d.gold = gold end
    end
end

function M.verkuerze(d)
    local n = 0
    for _, s in ipairs(d.weg) do n = n + #s / 2 end
    if n <= MAX_WEG then return end
    local bis, i = n / 2, 0
    for nr, s in ipairs(d.weg) do
        local neu = {}
        for j = 1, #s, 2 do
            i = i + 1
            if i > bis or j == 1 or j == #s - 1 or (j + 1) / 2 % 2 == 1 then neu[#neu + 1] = s[j]; neu[#neu + 1] = s[j + 1] end
        end
        d.weg[nr] = neu
    end
    while #d.weg > 300 do table.remove(d.weg, 1) end
end

M.dauer, M.laengste = 0, 0
gear.on('simulation.tick', gear.guard('blick', function(dt)
    sek = sek + (tonumber(dt) or 0.1)
    if sek < 1 then return end
    local t = gear.time()
    blick(math.min(sek, 3))
    sek = 0
    t = (gear.time() - t) * 1000
    M.dauer = t
    if t > M.laengste then M.laengste = t end
end))

gear.on('game.saved', gear.guard('gespeichert', merke_ausgang)); gear.on('ancaria.gespeichert', gear.guard('gespeichert', merke_ausgang))
gear.on('game.saved_other', gear.guard('gespeichert2', merke_ausgang))
gear.on('session.stop', gear.guard('ende', function() letzter_punkt, letzte_minute = nil, nil end))

return M
