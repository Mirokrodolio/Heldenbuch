local W = gear.world
local F, neu = require('figuren'), require('leben')
local S = {gefallen = false}
S.STAERKE = {weak = {health = 0.5, damage = 0.5}, strong = {health = 2, damage = 1.5}, mighty = {health = 5, damage = 2}}
local leben, vorher
local gaeste, welt_seit = {}, -9

function S.probe() return leben ~= nil end

local function alle(tschuess, haengt)
    local l = {}
    for i, e in ipairs(F.liste) do l[i] = F.leben(e) end
    return neu{figures = l, prefix = 'platzieren:', attack_from = 900, strength = S.STAERKE, farewell = tschuess, on_blocked = haengt}
end
function S.start(o)
    local h = W.hero()
    if leben or not h then return end
    local x, y, ebene = h:position()
    vorher, S.gefallen = {id = h.id, leben = h:hp(), x = x, y = y, ebene = ebene}, false
    F.verstecken()
    leben = alle(o.tschuess, o.haengt)
    return leben:place()
end
function S.ende()
    if not leben then return end
    leben:take_all()
    local h = W.hero()
    leben = nil
    if h and h.id == vorher.id and not h:is_dead() then
        h:order_stop()
        h:set_hp(math.max(1, math.min(vorher.leben, h:max_hp())))
        if (h:distance(vorher.x, vorher.y) or 0) > 40 then h:teleport(vorher.x, vorher.y, vorher.ebene) end
    end
end
function S.vergiss()
    leben, welt_seit = nil, gear.time()
    for _, g in pairs(gaeste) do g.steht = false end
end
function S.takt()
    if leben then leben:tick() end
    if gear.time() - welt_seit < 1.5 or not F.solo() then return end
    for _, g in pairs(gaeste) do if g.steht then g.leben:tick() else g.steht = true; g.leben:place() end end
end

function S.gast(projekt, tschuess)
    F.verstecken()
    gaeste[projekt] = {leben = alle(tschuess), steht = false}
end
function S.gast_da(projekt) return gaeste[projekt] ~= nil end
function S.gast_weg(projekt)
    if not gaeste[projekt] then return end
    gaeste[projekt].leben:take_all()
    gaeste[projekt] = nil
end
function S.gaeste() local l = {}; for p in pairs(gaeste) do l[#l + 1] = p end return l end

function S.treffer(hit)
    for _, g in pairs(gaeste) do if g.leben:safe(hit.victim) then return 0 end end
    if not leben then return end
    if leben:safe(hit.victim) then return 0 end
    local h = W.hero()
    if h and h.id == hit.victim then
        if S.gefallen then return 0 end
        if hit.damage >= h:hp() then
            S.gefallen = true
            return math.max(0, h:hp() - 1)
        end
        return
    end
    local figur, zustand = leben:of(hit.victim)
    if figur and hit.damage >= zustand.creature:hp() then
        zustand.creature:set_modifiers(nil)
        zustand.creature:set_level(1)
        return math.max(hit.damage, zustand.creature:hp())
    end
end
function S.ohne_beute(e) return S.probe() and leben:of(e.id) ~= nil end

local vor
function S.vorlauf(e, haengt)
    local f, c = F.leben(e), F.stelle(e)
    if not c then vor = nil return end
    f.says, f.kind = nil, 'figure'
    local alt = vor and vor.id == e.id and vor.leben.state[e.id]
    vor = {id = e.id, figur = f, leben = neu{figures = {f}, prefix = 'platzieren:', on_blocked = function(_, von, nach) haengt(von, nach) end}}
    vor.leben.state[e.id] = {at = alt and math.min(alt.at, #(f.route or {}) + 1) or 1, step = 1, creature = c, key = c:name_key()}
end
function S.vorlauf_ende() vor = nil end
function S.vorlauf_takt()
    local h = W.hero()
    if not vor or not h then return end
    local z = vor.leben.state[vor.id]
    if vor.leben:creature(vor.figur) and (z.to or vor.figur.route) then vor.leben:walk(vor.figur, z, z.creature, h, gear.time()) end
end
return S
