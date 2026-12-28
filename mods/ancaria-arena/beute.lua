local W, S = gear.world, require 'setzen'
local B = {}

B.datei = gear.store.game('arena.json', {}, {every = 5})
function B.d()
    local d = B.datei.data
    if type(d.truhe) ~= 'table' then d.truhe = {gold = 0, dinge = {}} end
    d.truhe.gold = tonumber(d.truhe.gold) or 0
    if type(d.truhe.dinge) ~= 'table' then d.truhe.dinge = {} end
    return d
end

local wunsch, helfer
gear.on('drops.select', gear.guard('beute.wahl', function(e)
    if not wunsch then return end
    e.category, e.quality, e.level = wunsch.kategorie, wunsch.guete, wunsch.stufe
end))
function B.ist_helfer(id) return helfer ~= nil and helfer.id == id end

local NIE = {[5613] = true}
local function passt(it, klasse)
    if NIE[it.type] then return false end
    local k = it.classes
    if not k or #k == 0 then return true end
    for _, x in ipairs(k) do if x == klasse then return true end end
    return false
end

local FACH = 31
function B.weg(id)
    local fach = gear.inv.container(FACH)
    local b, h = gear.inv.size(id)
    local spalte, reihe
    if fach and b then spalte, reihe = fach:free_spot(b, h) end
    if not spalte or not fach:put(id, spalte, reihe) then return false end
    return (gear.inv.remove(fach, id)) ~= nil
end

function B.ziehe(karten, held, x, y, layer)
    helfer = W.spawn(38, x, y, {layer = layer, temporary = true})
    if not helfer then return end
    helfer:set_level(math.min(240, held:level()))
    helfer:set_allegiance{faction = held:allegiance(), aggressive = false}
    local vorher = {}
    for _, it in ipairs(W.items_near(x, y, 8 * W.TILE, {limit = 300})) do vorher[it.id] = true end
    local klasse, grenze = held:class(), held:level()
    for _, k in ipairs(karten) do
        local bestes, bester
        for versuch = 1, 3 do
            wunsch = {kategorie = versuch == 3 and 5 or k.kategorie, guete = k.guete, stufe = math.min(240, held:level())}
            gear.drops.simulate(helfer.id, 16, 700, 0)
            gear.wait_until(function() local fertig, von = gear.drops.simulation_progress(); return fertig >= von end, 3)
            gear.wait(0.05)
            wunsch = nil
            for _, it in ipairs(W.items_near(x, y, 8 * W.TILE, {limit = 300})) do
                if not vorher[it.id] and not it.quest then
                    if not it.gold and it.category ~= 'potion' and passt(it, klasse) then
                        local v = gear.inv.values(it.id)
                        local ab = v and v.requirements.level or 0
                        local wert = it.rarity * 100000 + math.min(99999, v and v.price or 0) - (ab > grenze and 5000000 or 0) - (v and v.level < grenze * 0.6 and 3000000 or 0)
                        if v and (not bester or wert > bester) then
                            local bytes = gear.inv.export(it.id)
                            if bytes then
                                bester = wert
                                bestes = {bytes = bytes, typ = it.type, rang = it.quality, zeilen = B.zeilen(it.id), ab = ab}
                            end
                        end
                    end
                    if not B.weg(it.id) then vorher[it.id] = true end
                end
            end
            if bestes then break end
        end
        if bestes then for n, v in pairs(bestes) do k[n] = v end end
    end
    S.weg(helfer); helfer = nil
end

function B.zeilen(ding)
    local roh = gear.ui.item_tooltip_text(ding)
    local z = {}
    for zeile in ((roh or '') .. '\n'):gmatch('([^\r\n]*)\r?\n') do
        local farbe
        zeile = zeile:gsub('\\g%x%x%x%x%x%x%x%x[%x ][%x ][%x ][%x ][%x ][%x ][%x ][%x ]', ' ')
        zeile = zeile:gsub('\\[cw]%x%x(%x%x%x%x%x%x)', function(f) farbe = farbe or f; return '' end)
        zeile = zeile:gsub('^%s+', ''):gsub('%s+$', ''):gsub('  +', ' ')
        if farbe then
            local r, g, b = tonumber(farbe:sub(1, 2), 16), tonumber(farbe:sub(3, 4), 16), tonumber(farbe:sub(5, 6), 16)
            local hell = 0.3 * r + 0.6 * g + 0.1 * b
            if hell < 120 then
                local d = 120 - hell
                farbe = ('%02x%02x%02x'):format(math.min(255, r + d), math.min(255, g + d), math.min(255, b + d))
            end
        end
        if zeile ~= '' then z[#z + 1] = {text = zeile, farbe = farbe} end
    end
    return z
end

function B.ausliefern()
    local d, held = B.d(), W.hero()
    if not held or not W.can_change() then return 0, #d.truhe.dinge, 0 end
    local gold = math.floor(d.truhe.gold)
    if gold > 0 then held:add_gold(gold); d.truhe.gold = 0 end
    local tasche = gear.inv.container('backpack')
    local rest, gelegt = {}, 0
    for _, hex in ipairs(d.truhe.dinge) do
        local bytes = gear.inv.unhex(hex)
        local id = bytes and tasche and gear.inv.add(tasche, bytes)
        if id then gelegt = gelegt + 1 elseif bytes then rest[#rest + 1] = hex end
    end
    d.truhe.dinge = rest
    B.datei:save()
    return gelegt, #rest, gold
end

return B
