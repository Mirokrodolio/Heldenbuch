local W, D = gear.world, gear.data
local H = require('spiel')
local rohr = gear.pipe.open('ancaria-handykarte')
local platz_alt, stand_alt, portale_alt, auftraege_alt
local platz_zeit, stand_zeit, langsam_zeit = 0, 0, 0
local bekannt
local HOECHSTE_NUMMER = 20000

local function schicke(t) return rohr:send(gear.json.encode(t)) end
local function von_vorn() platz_alt, stand_alt, portale_alt, auftraege_alt = nil, nil, nil, nil; platz_zeit, stand_zeit, langsam_zeit = 0, 0, 0 end
local function anderes_spiel() bekannt = nil; von_vorn() end
rohr.on_connect = von_vorn

local function auftraege()
    if not gear.settings.get('auftraege') then return {art = 'auftraege', aus = true, laeuft = {}, alle = {}, fertig = 0} end
    if not bekannt then
        local l = {}
        for id = 1, HOECHSTE_NUMMER do local s = gear.script.quest_state(id); if s and s.bits ~= 0 then l[#l + 1] = id end end
        bekannt = l
    end
    local laeuft, fertig = {}, 0
    for _, id in ipairs(bekannt) do
        local s = gear.script.quest_state(id)
        local b = s and s.bits or 0
        if bit.band(b, 4) ~= 0 then laeuft[#laeuft + 1] = id elseif bit.band(b, 2) ~= 0 then fertig = fertig + 1 end
    end
    return {art = 'auftraege', laeuft = laeuft, alle = bekannt, fertig = fertig}
end

local function melde(state)
    if not rohr:connected() then return end
    local t = gear.time()
    local held = state.mode == 'game' and W.hero() or nil
    if not held then
        if stand_alt ~= 'weg' and schicke({art = 'weg'}) then von_vorn(); stand_alt = 'weg' end
        return
    end
    if t - stand_zeit >= 1 then
        stand_zeit = t
        local _, h, m = W.clock()
        local s = {art = 'stand', held = held:name(), klasse = held:type_name(), stufe = held:level(), region = H.region(held), zeit = h and ('%02d:%02d'):format(h, m) or nil}
        local text = gear.json.encode(s)
        if text ~= stand_alt and rohr:send(text) then stand_alt = text end
    end
    if t - platz_zeit >= 0.25 then
        platz_zeit = t
        local x, y, ebene = held:position()
        if x then
            local s = gear.json.encode({art = 'platz', x = math.floor(x / W.TILE * 10 + 0.5) / 10, y = math.floor(y / W.TILE * 10 + 0.5) / 10, ebene = ebene or 0, leben = held:hp() or 0, max = held:max_hp() or 0})
            if s ~= platz_alt and rohr:send(s) then platz_alt = s end
        end
    end
    if t - langsam_zeit >= 3 then
        langsam_zeit = t
        local p = W.portals() or 0
        if p ~= portale_alt and schicke({art = 'portale', maske = p}) then portale_alt = p end
        local text = gear.json.encode(auftraege())
        if text ~= auftraege_alt and rohr:send(text) then auftraege_alt = text end
    end
end

gear.on('draw', gear.guard('melden', melde))
gear.on('savegame.changed', anderes_spiel)
gear.on('session.stop', function() if rohr:connected() then schicke({art = 'weg'}) end; anderes_spiel(); stand_alt = 'weg' end)
gear.on('unload', function() rohr:close() end)
