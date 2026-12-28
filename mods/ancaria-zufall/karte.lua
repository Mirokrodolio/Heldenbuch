local S, Z, X = require('spiel'), require('wort'), require('mischung')
local W = gear.world
local M = {WOCHE_MIN = 60}
local tode = gear.store.file('tode.json', {}, {every = 5})
local bekannt, lebt, warte, handel = nil, true, 0, -99

local function d() return S.d() end
function M.k() return d().karte end
function M.tode() local k = M.k(); return k and tode.data[k.lauf] or 0 end

function M.neu(woche)
    local h = W.hero()
    d().karte = {lauf = ('%d-%06d'):format(os.time(), math.floor(gear.time() * 1000) % 1000000), zeit = 0, siege = 0, woche = woche,
        held = h and h:name() or '?', klasse = h and (h:class()) or nil, von = h and h:level() or 0, bis = h and h:level() or 0, grad = gear.game.difficulty()}
    bekannt = nil
end
function M.neu_geladen() bekannt, lebt, warte, handel = nil, true, 0, -99 end

local function wert(it) return (it.quality_rank or 1) * 100 + (it.rarity or 0) end
local function sichten()
    local h, k = W.hero(), M.k()
    local alle = {}
    local r = gear.inv.container('backpack')
    for _, it in ipairs(r and r:items() or {}) do alle[#alle + 1] = it end
    for _, e in ipairs(h:equipment() or {}) do if e.item then alle[#alle + 1] = e.item end end
    local still = not bekannt or warte - handel < 45
    bekannt = bekannt or {}
    for _, it in ipairs(alle) do
        local typ = it.type
        if bekannt[it.id] ~= typ then
            bekannt[it.id] = typ
            if not still and not it.quest and not it.gold and not it.potion and (not k.fund or wert(it) > k.fund.wert) then
                k.fund = {typ = typ, wert = wert(it), art = it.set and 'set' or it.quality}
                S.datei:changed()
            end
        end
    end
end

function M.laeuft() local k = M.k(); return d().an and k and not k.fertig end
function M.tick(dt)
    local h = W.hero()
    if not h or not M.laeuft() or not S.aktiv() then return end
    local k = M.k()
    local tot = h:is_dead() or (h:hp() or 1) <= 0
    if tot and lebt then tode.data[k.lauf] = (tode.data[k.lauf] or 0) + 1; tode:save() end
    lebt = not tot
    if tot then return end
    k.zeit = k.zeit + (tonumber(dt) or 0.1)
    k.bis = h:level() or k.bis
    warte = warte + 1
    local laden = gear.shop.info()
    if laden and laden.open then handel = warte end
    if warte % 20 == 0 then sichten() end
    if warte % 100 == 0 then S.datei:changed() end
    if k.woche and k.zeit >= M.WOCHE_MIN * 60 then k.zeit = M.WOCHE_MIN * 60; k.fertig = true; S.datei:save(); return 'fertig' end
end
function M.sieg() if M.laeuft() and S.aktiv() then M.k().siege = M.k().siege + 1 end end

function M.zeichen() return X.zeichen(d().wort, d()) end
function M.zeit(s) return ('%d:%02d'):format(math.floor(s / 3600), math.floor(s / 60) % 60) end
return M
