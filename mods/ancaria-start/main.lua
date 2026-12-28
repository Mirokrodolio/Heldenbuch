require 'schnellladen'
local spielart = require 'spielart'
local G, W = gear.game, gear.world
local PLATZ = 96
local ALT = 120
G.reserve_slots({PLATZ})

local function tafel(t) return type(t) == 'table' and t or nil end
local function im_netz() return G.is_network and G.is_network() or false end

local function nachladen(scope)
    local alle = gear.store.load('nachladen.json', {})
    local d = scope and tafel(alle[scope])
    if not d or im_netz() then return end
    if not gear.wait_until(function() return W.hero() ~= nil end, 60) then return end
    alle[scope] = nil
    gear.store.save('nachladen.json', alle)
    gear.wait(1)
    local o = tafel(d.ort)
    if o and type(o[1]) == 'number' and type(o[2]) == 'number' then
        local ok, warum = W.hero():teleport(o[1], o[2], 0)
        print(ok and ('Ort gesetzt: %d, %d'):format(o[1], o[2]) or ('Ort ging nicht: ' .. tostring(warum)))
    end
    for _, id in ipairs(tafel(d.quests) or {}) do
        local ok, warum = gear.script.start_quest(id, true)
        print('Quest ' .. tostring(id) .. (ok and ' gestartet' or ': ' .. tostring(warum)))
    end
end
gear.on('savegame.changed', function(kind, scope)
    if kind == 'load' then gear.task(function() nachladen(scope) end) end
end)

gear.task(function()
    local z = gear.store.load('start.json', nil)
    if type(z) ~= 'table' or type(z.zeit) ~= 'number' or math.abs(os.time() - z.zeit) > 600 or type(z.stand) ~= 'number' then return end
    if not gear.wait_until(function() return W.hero() ~= nil end, 600) then return end
    if im_netz() or gear.savegame.scope() ~= nil or gear.savegame.kind() ~= nil then return end
    local ok, warum = G.load(z.stand)
    print(ok and ('Spielstand ' .. z.stand .. ' geladen') or ('Laden ging nicht: ' .. tostring(warum)))
end)

local fertig
local ergebnis
gear.on('game.saved', function(slot) if slot == PLATZ then ergebnis = {ok = true} end end)
gear.on('game.save_failed', function(slot, warum) if slot == PLATZ then ergebnis = spielart.wirklich(slot) and {ok = true} or {warum = tostring(warum)} end end)

local TU = {}
function TU.wer()
    local h = W.hero()
    if not h then return {da = false} end
    local kann, warum = G.can_save()
    return {da = true, netz = im_netz(), kann = kann and true or false, warum = warum and tostring(warum) or nil, stand = gear.savegame.scope()}
end
function TU.sichern()
    if im_netz() then return {warum = 'netz'} end
    if not W.hero() then return {warum = 'keinheld'} end
    local grund
    if not gear.wait_until(function() local k, w = G.can_save() grund = w return k end, 25) then return {warum = 'gehtnicht', genau = tostring(grund)} end
    ergebnis = nil
    local ok, warum = G.save(PLATZ, 'Laufendes Spiel')
    if not ok then return {warum = 'gehtnicht', genau = tostring(warum)} end
    if not gear.wait_until(function() return ergebnis ~= nil end, 25) then return {warum = 'gehtnicht', genau = 'keine Antwort'} end
    return ergebnis.ok and {ok = true, stand = PLATZ} or {warum = 'gehtnicht', genau = ergebnis.warum}
end
function TU.laden()
    if im_netz() then return {warum = 'netz'} end
    local ok, warum = G.load(PLATZ)
    if not ok then return {warum = 'gehtnicht', genau = tostring(warum)} end
    gear.wait(1)
    local da = gear.wait_until(function() return W.hero() ~= nil and gear.savegame.scope() == gear.savegame.scope_of(PLATZ) and not G.save_pending() end, 60)
    return da and {ok = true} or {warum = 'gehtnicht', genau = 'nicht fertig geladen'}
end

gear.task(function()
    while true do
        gear.wait(0.5)
        local text = gear.mods.read('ancaria-start', 'auftrag.json')
        local a = text and gear.json.decode(text)
        if type(a) == 'table' and a.nr ~= nil and a.nr ~= fertig and type(a.zeit) == 'number' and math.abs(os.time() - a.zeit) < ALT and TU[a.tu] then
            fertig = a.nr
            local ok, w = pcall(TU[a.tu])
            if not ok then print('Auftrag ' .. a.tu .. ': ' .. tostring(w)) w = {warum = 'gehtnicht', genau = tostring(w)} end
            w.nr, w.tu, w.zeit = a.nr, a.tu, os.time()
            gear.store.save('antwort.json', w)
            if a.tu ~= 'wer' then print('Auftrag ' .. a.tu .. (w.ok and ' erledigt' or ': ' .. tostring(w.warum) .. ' ' .. tostring(w.genau or ''))) end
        end
    end
end)
