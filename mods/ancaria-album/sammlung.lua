local W, inv = gear.world, gear.inv
local N = require('namen')
local X = require('texte')

local S = {sets = require('daten'), von_typ = {}, teile_gesamt = 0}
for i, s in ipairs(S.sets) do
    s.platz = i
    for j, t in ipairs(s.teile) do S.von_typ[t[1]] = {set = s, teil = j, platz = t[2]}; S.teile_gesamt = S.teile_gesamt + 1 end
end

S.datei = gear.store.file('album.json', {fassung = 1, gefunden = {}, helden = {}}, {every = 20, check = function(d)
    if type(d) ~= 'table' then d = {} end
    if type(d.gefunden) ~= 'table' then d.gefunden = {} end
    if type(d.helden) ~= 'table' then d.helden = {} end
    d.fassung = 1
    return d
end})

function S.fund(typ) return S.datei.data.gefunden[tostring(typ)] end

local namen = {}
function S.teilname(typ)
    local n = namen[typ]
    if not n then
        n = gear.data.object_types:display_name(typ)
        if n then namen[typ] = n end
    end
    local v = S.von_typ[typ]
    return n or (v and X.platz(v.platz)) or ('#' .. typ)
end
function S.setname(s) return N.text('SetName' .. s.nr) or ('Set ' .. s.nr) end

function S.zahl(s)
    local n = 0
    for _, t in ipairs(s.teile) do if S.fund(t[1]) then n = n + 1 end end
    return n, #s.teile
end

function S.summe(klasse)
    local a, b, c, d = 0, 0, 0, 0
    for _, s in ipairs(S.sets) do
        if not klasse or s.klasse == klasse then
            local n, von = S.zahl(s)
            a, b, d = a + n, b + von, d + 1
            if n == von then c = c + 1 end
        end
    end
    return a, b, c, d
end

function S.wer(typ)
    local liste, summe = {}, 0
    for _, h in pairs(S.datei.data.helden) do
        local t = h.teile and h.teile[tostring(typ)]
        if t then
            liste[#liste + 1] = {held = h, g = t.g or 0, r = t.r or 0, t = t.t or 0}
            summe = summe + (t.g or 0) + (t.r or 0) + (t.t or 0)
        end
    end
    table.sort(liste, function(a, b) return tostring(a.held.name) < tostring(b.held.name) end)
    return liste, summe
end

local function gleich(a, b)
    if not a then return false end
    for k, v in pairs(b) do
        local w = a[k]
        if not w or (w.g or 0) ~= (v.g or 0) or (w.r or 0) ~= (v.r or 0) or (w.t or 0) ~= (v.t or 0) then return false end
    end
    for k in pairs(a) do if not b[k] then return false end end
    return true
end

local truhe, truhe_zeit = {}, -1e9
local function bestand(held)
    local b, gesehen = {}, {}
    local function dazu(item, wo)
        if not item or gesehen[item.id] or not S.von_typ[item.type] then return end
        gesehen[item.id] = true
        local k = tostring(item.type)
        local e = b[k]
        if not e then e = {}; b[k] = e end
        e[wo] = (e[wo] or 0) + 1
    end
    for _, e in ipairs(held:equipment() or {}) do dazu(e.item, 'g') end
    local w = held:weapon_slots()
    for _, p in ipairs(w and w.slots or {}) do dazu(p.main, 'g'); dazu(p.off, 'g') end
    local rucksack = inv.container('backpack')
    if rucksack then for _, it in ipairs(rucksack:items()) do dazu(it, 'r') end end
    if gear.time() - truhe_zeit > 5 then
        truhe_zeit = gear.time()
        local c = inv.container('chest')
        truhe = {}
        for _, it in ipairs(c and c:items() or {}) do if S.von_typ[it.type] then truhe[#truhe + 1] = it end end
    end
    for _, it in ipairs(truhe) do dazu(it, 't') end
    return b
end

S.erster = true
function S.neuer_held() S.erster = true; truhe, truhe_zeit = {}, -1e9 end

function S.pruefen()
    local held = W.hero()
    if not held then return nil end
    local name, klasse = held:name(), held:class()
    if not name or not klasse then return nil end
    local d = S.datei.data
    local b = bestand(held)
    local schluessel = name .. '|' .. klasse
    local alt = d.helden[schluessel]
    local neu, anders = {}, false
    for k in pairs(b) do
        if not d.gefunden[k] then
            d.gefunden[k] = {z = os.time(), h = name, k = klasse, s = held:level() or 0}
            neu[#neu + 1] = tonumber(k)
            anders = true
        end
    end
    if not alt or not gleich(alt.teile, b) or alt.stufe ~= held:level() then
        d.helden[schluessel] = {name = name, klasse = klasse, stufe = held:level() or 0, z = os.time(), teile = b}
        anders = true
    end
    if anders then S.datei:changed() end
    if #neu > 0 then S.datei:save() end
    table.sort(neu)
    local erster = S.erster
    S.erster = false
    return neu, anders, erster, name
end

return S
